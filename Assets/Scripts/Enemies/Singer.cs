using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Street
{
    /// The legend of karaoke. Everything he does falls on the beat of the track that is playing: the text at the top shows what comes and when.
    /// r = a ring over the ground, b = a blast along the marked lane, l = the floor lights up, x = the lit floor goes off, c = dancers.
    public partial class Zombie
    {
        class Verse
        {
            public string words;
            /// One row per phase, one letter per syllable.
            public string[] moves;
        }

        static readonly Verse[] song =
        {
            new Verse { words = "Я РА БО ТАЮ ДО НО ЧИ !", moves = new[] { "...r...r", "..r.r..r", ".rr..rrr" } },
            new Verse { words = "МОЙ НА ЧАЛЬ НИК НЕ МОЛ ЧИТ !", moves = new[] { ".l.x.l.x", "l.x.l.xb", "lx.lxblx" } },
            new Verse { words = "ДАЙ МНЕ ПРЕ МИ Ю МО Ю !", moves = new[] { "...b...b", "..b.b..b", ".bb.bb.b" } },
            new Verse { words = "ДО У ТРА Я ВАМ СПО Ю !", moves = new[] { "c...l.xr", "c..lx.rb", "c.lxrb.r" } },
            new Verse { words = "МЫ КО МАН ДА ! МЫ СЕМЬ Я !", moves = new[] { "..r..b.r", ".r.b.r.b", ".rbrb.lx" } },
            new Verse { words = "ОТ ПУСК БУ ДЕТ ! НО НЕ Я !", moves = new[] { "l.x.r.b.", "lxr.lxb.", "lxrblxrb" } }
        };
        // A pentatonic tune, one note per syllable.
        static readonly float[] tune = { 1, 1.122f, 1.26f, 1.498f, 1.26f, 1.682f, 1.498f, 2 };

        int verse = -1, step = 7, sung, heard = -1;
        Vector3 laneFrom, laneDir;
        bool aiming, raised;
        readonly List<Pad> pads = new List<Pad>();
        float nodded;
        public static int Rings, Blasts, Floors, Scores, OnBeats;

        char Letter(int i) => verse < 0 || i < 0 || i > 7 ? '.' : song[verse].moves[phase][i];

        void Concert(Player p, Vector3 to, float dist, float now, bool crawl)
        {
            nav.isStopped = dist < 5 && Sees(p);
            float lame = 1 - 0.45f * Mathf.Max(Lame(0), Lame(1));
            nav.speed = crawl ? (dist > 12 ? 4.2f : 2.2f) : (dist > 15 ? 5 : 2.3f) * lame * Pace;
            if (now > nextPath)
            {
                nextPath = now + 0.2f;
                nav.SetDestination(p.transform.position);
            }
            if (!aiming && dist > 0.1f) Turn(to, crawl ? 80 : 130);
            if (aiming) Lane(laneFrom, laneDir, 17, 1.15f);
            var m = Music.I;
            if (!m) return;
            int per = m.Bpm > 125 ? 2 : 1, s = m.Beats / per;
            if (s == heard) return;
            heard = s;
            if (Time.timeScale < 0.5f) return;
            step++;
            if (step > 7)
            {
                if (sung >= 2 + (phase == 1 ? 1 : 0))
                {
                    Score();
                    return;
                }
                sung++;
                step = 0;
                int next = Random.Range(0, song.Length - 1);
                verse = verse < 0 ? 0 : next >= verse ? next + 1 : next;
            }
            Lyrics.Sing(song[verse].words, song[verse].moves[phase], step);
            Sfx.Play(Sfx.Voice, headBone.position, 0.75f, tune[step] * (0.62f + 0.05f * phase));
            char c = Letter(step), n = Letter(step + 1);
            Vector3 feet = transform.position + transform.forward * 1.1f;
            aiming = false;
            raised = false;
            switch (c)
            {
                case 'r': Rings++; Shock(feet); Shout(feet + Vector3.up * 1.8f, "ドン！！", 1.8f); break;
                case 'b': Blare(p); break;
                case 'l': Light(p); break;
                case 'x':
                    Floors++;
                    foreach (var q in pads)
                        if (q) q.Blow(18);
                    pads.Clear();
                    break;
                case 'c':
                    if (Game.I.Alive.Count > 9) break;
                    Shout(Core + Vector3.up * 1.4f, "バックダンサー！！", 1.9f);
                    Manga.I?.Say(Manga.Who.Boss, phase == 0 ? Part.call : Part.moreCall, 1);
                    Game.I.Reinforce(3 + phase, transform.position);
                    break;
                default:
                    if (dist < 3.4f && Vector3.Angle(transform.forward, to) < 55 && !crawl && !gone[7] && n != 'b')
                    {
                        Begin(Move.Sweep, SweepWind + 1);
                        Act("Sweep");
                        attackAt = now + SweepWind / Pace;
                        reach = 4.4f;
                        Fx.I.Glitter(Core + Vector3.up, new Color(1, 0.6f, 0.9f), 22, 2.4f);
                        Sfx.Play(Sfx.Ting, transform.position, 0.9f, 0.8f);
                        return;
                    }
                    break;
            }
            if (n == 'b')
            {
                aiming = true;
                Vector3 aim = Vector3.ProjectOnPlane(p.transform.position + p.Velocity * 0.25f - transform.position, Vector3.up);
                laneDir = aim.sqrMagnitude > 0.1f ? aim.normalized : transform.forward;
                laneFrom = transform.position + laneDir * 0.8f;
                transform.rotation = Quaternion.LookRotation(laneDir);
            }
            if (n == 'r')
            {
                raised = true;
                Fx.I.Glitter(headBone.position + Vector3.up * 1.2f, new Color(1, 0.8f, 0.4f), 14, 2);
            }
        }

        static void Shout(Vector3 at, string s, float size)
        {
            if (Hud.I) Hud.I.Shout(s, at, size);
        }

        /// The floor of a discotheque: the cell she stands on, the one she runs to, and some more.
        void Light(Player p)
        {
            foreach (var q in pads)
                if (q) Destroy(q.gameObject);
            pads.Clear();
            var cells = new HashSet<Vector2Int>();
            Vector3 at = p.transform.position, to = at + p.Velocity * 0.9f;
            cells.Add(Pad.Cell(at));
            cells.Add(Pad.Cell(to));
            for (int i = 0; i < 60 && cells.Count < 9 + phase * 4; i++)
            {
                var o = Random.insideUnitCircle * (3.6f + phase);
                cells.Add(Pad.Cell(at + new Vector3(o.x, 0, o.y)));
            }
            int k = 0;
            foreach (var c in cells)
            {
                var q = Pad.Lay(c, at.y, k++);
                if (q) pads.Add(q);
            }
            Sfx.Play(Sfx.Chime, at, 0.6f, 1.2f);
        }

        /// The note that broke the window of room seven.
        void Blare(Player p)
        {
            Blasts++;
            Vector3 mouth = laneFrom + Vector3.up * 1.2f;
            for (int i = 0; i < 4; i++)
                Fx.I.Crescent(mouth + laneDir * (i * 1.3f), Quaternion.LookRotation(laneDir) * Quaternion.Euler(0, 0, 90 * (i % 2)),
                    0.7f, 2.3f, 0.55f, i % 2 == 0 ? new Color(1, 0.4f, 0.8f) : new Color(0.4f, 0.9f, 1), 22);
            Sfx.Play(Sfx.Horn, mouth, 0.8f, 1.4f);
            Shout(mouth + laneDir * 2 + Vector3.up, "ラァァァ♪", 2.1f);
            Vector3 d = Vector3.ProjectOnPlane(p.transform.position - laneFrom, Vector3.up);
            float far = Vector3.Dot(d, laneDir), side = (d - laneDir * far).magnitude;
            if (far > -0.5f && far < 17 && side < 1.25f && !Cover.Between(laneFrom, p.transform.position, 160) && Sees(p))
            {
                p.Hurt(22, laneFrom);
                p.Push(laneDir * 9);
            }
            for (int i = 3; i < 16; i += 3) Loose.Push(laneFrom + laneDir * i, 1.5f, Vector3.up * 3 + laneDir * 4, 1);
            foreach (var z in Game.I.Alive.ToArray())
            {
                Vector3 o = Vector3.ProjectOnPlane(z.Spot - laneFrom, Vector3.up);
                float f = Vector3.Dot(o, laneDir);
                if (z == this || z.Big || f < 0 || f > 17 || (o - laneDir * f).magnitude > 1.3f) continue;
                z.Fall(laneDir * 7 + Vector3.up * 3, 1);
            }
            p.rig.Shake(0.25f);
        }

        /// The machine is honest. That is the worst thing about it.
        void Score()
        {
            Scores++;
            sung = 0;
            step = 7;
            aiming = raised = false;
            Lyrics.Off();
            int points = Random.Range(11, 60);
            act = pose == Pose.Up ? Move.Stagger : Move.Rest;
            actAt = Time.time;
            actEnd = Time.time + 3.8f;
            attackAt = -1;
            if (mark) mark.enabled = false;
            if (pose == Pose.Up)
            {
                anim.speed = 1;
                anim.CrossFadeInFixedTime("Stagger", 0.18f);
            }
            Shout(Core + Vector3.up * 1.8f, $"採点： {points}点", 2.6f);
            Sfx.Play(Sfx.Bell, transform.position, 1, 0.5f);
            Sfx.Play(Sfx.Taiko, transform.position, 0.8f, 0.6f);
            Manga.I?.Say(Manga.Who.Boss, points > 45 ? points + " ИЗ СТА?! А ЧУВСТВА?! ЧУВСТВА КТО ОЦЕНИТ?!" : points > 28
                ? points + " БАЛЛОВ?! АВТОМАТ ПОДКУПЛЕН!" : points + "?! Я УЧИЛ ЭТУ ПЕСНЮ ДВАДЦАТЬ ЛЕТ!", 1);
            Hud.I?.Toast("HE IS OPEN     hit him now");
        }

        /// He dances, of course. One arm to the ceiling, hips to the beat.
        void Groove()
        {
            var m = Music.I;
            if (!m) return;
            int per = m.Bpm > 125 ? 2 : 1;
            float beat = (m.Beats + m.Phase) / per, u = Mathf.Repeat(beat, 1), bob = Mathf.Abs(Mathf.Sin(beat * Mathf.PI)),
                side = Mathf.Sin(beat * Mathf.PI);
            Vector3 f = transform.forward, up = Vector3.up;
            if (bone[Hip]) bone[Hip].position += up * (-0.055f * Size * (1 - bob)) + transform.right * (0.035f * Size * side);
            Twist(Spine, Quaternion.AngleAxis(-7 * side, f));
            Twist(Chest, Quaternion.AngleAxis(12 * side, up) * Quaternion.AngleAxis(-6 * side, f));
            Twist(Head, Quaternion.AngleAxis(10 * side, f) * Quaternion.AngleAxis(-6 + 14 * u, transform.right));
            if (gone[3]) return;
            bool high = (m.Beats / per / 2) % 2 == 0 || raised;
            nodded = Mathf.MoveTowards(nodded, high ? 1 : 0, Time.deltaTime * 6);
            Vector3 down = -transform.right * 0.8f - up * 0.5f + f * 0.5f, sky = -transform.right * 0.45f + up + f * 0.25f;
            Point(LArm, Vector3.Slerp(down, sky, Mathf.SmoothStep(0, 1, nodded)));
        }

        /// A hit on the beat counts for more.
        void Beat(ref Blow b)
        {
            if (!Star || b.echo || act == Move.Asleep || !Music.I || !Music.I.OnBeat) return;
            b.damage *= 1.5f;
            OnBeats++;
            if (Time.time < beatSaid) return;
            beatSaid = Time.time + 0.9f;
            Shout(b.point + Vector3.up * 0.4f, "ノッてる♪", 1.3f);
            Fx.I.Glitter(b.point, new Color(1, 0.6f, 0.95f), 14, 3);
        }

        float beatSaid;
    }

    /// One tile of the dance floor. Lit, it waits; blown, it is a very good reason not to stand there.
    public class Pad : MonoBehaviour
    {
        const float Side = 1.7f;
        static readonly Color[] hue =
        {
            new Color(1, 0.25f, 0.55f),
            new Color(0.2f, 0.8f, 1),
            new Color(1, 0.82f, 0.2f),
            new Color(0.55f, 0.4f, 1),
            new Color(0.3f, 1, 0.55f)
        };
        static readonly int Tint = Shader.PropertyToID("_BaseColor"), Glow = Shader.PropertyToID("_Glow");
        Color c;
        Renderer[] rs;
        MaterialPropertyBlock block;
        float born;

        public static Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x / Side), Mathf.RoundToInt(p.z / Side));

        public static Pad Lay(Vector2Int cell, float y, int k)
        {
            var at = new Vector3(cell.x * Side, y, cell.y * Side);
            if (Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out var h, 3, Layers.World, QueryTriggerInteraction.Ignore)
                && Mathf.Abs(h.point.y - y) < 0.35f)
                at.y = h.point.y;
            else return null;
            var g = Stock.Make("Tile", at + Vector3.up * 0.02f);
            if (!g) return null;
            var p = g.AddComponent<Pad>();
            p.c = hue[k % hue.Length];
            p.rs = g.GetComponentsInChildren<Renderer>();
            p.born = Time.time;
            return p;
        }

        void Update()
        {
            block ??= new MaterialPropertyBlock();
            float pulse = Music.I ? 1 - Music.I.Phase : 0.5f, t = Time.time - born;
            block.SetColor(Tint, Color.Lerp(c * 0.55f, c, pulse));
            block.SetFloat(Glow, 0.35f + 0.9f * pulse);
            foreach (var r in rs) r.SetPropertyBlock(block);
            transform.localScale = new Vector3(1, 1, 1) * Mathf.SmoothStep(0.2f, 1, t * 5);
            if (t > 9) Destroy(gameObject);
        }

        public void Blow(float damage)
        {
            Vector3 at = transform.position;
            var p = Player.I;
            Vector3 d = p.transform.position - at;
            Fx.I.Ring(at + Vector3.up * 0.1f, 0.4f, Side * 0.8f, 0.35f, c);
            Fx.I.Ring(at + Vector3.up * 0.9f, 0.7f, Side * 0.5f, 0.45f, c);
            Fx.I.Glitter(at + Vector3.up * 0.3f, c, 16, 4.5f);
            Sfx.Play(Sfx.Pistol, at, 0.35f, 0.7f);
            if (Mathf.Abs(d.x) < Side * 0.52f && Mathf.Abs(d.z) < Side * 0.52f && d.y < 1.1f && d.y > -0.6f)
                p.Hurt(damage, at + transform.forward);
            foreach (var z in Game.I.Alive.ToArray())
                if (!z.Big && !z.Fallen && Mathf.Abs(z.Spot.x - at.x) < Side * 0.5f && Mathf.Abs(z.Spot.z - at.z) < Side * 0.5f)
                    z.Fall(Vector3.up * 5 + Random.insideUnitSphere, 1);
            Destroy(gameObject);
        }
    }

    /// The ball hangs in the air over him: nobody has asked on what.
    public class Disco : MonoBehaviour
    {
        Zombie star;
        Light lamp;

        public static void Over(Zombie z)
        {
            var g = Stock.Make("Disco ball", z.headBone.position + Vector3.up * 2);
            if (!g) return;
            var d = g.AddComponent<Disco>();
            d.star = z;
            d.lamp = new GameObject("Light").AddComponent<Light>();
            d.lamp.transform.SetParent(g.transform, false);
            d.lamp.range = 13;
            d.lamp.shadows = LightShadows.None;
        }

        void LateUpdate()
        {
            if (!star || !star.Alive)
            {
                Fx.I.Glitter(transform.position, Color.white, 50, 5);
                Sfx.Play(Sfx.Can, transform.position, 1, 1.5f);
                Destroy(gameObject);
                return;
            }
            float beat = Music.I ? 1 - Music.I.Phase : 0;
            transform.position = Vector3.Lerp(transform.position, star.headBone.position + Vector3.up * 1.45f,
                Mathf.Clamp01(Time.deltaTime * 6));
            transform.Rotate(0, 70 * Time.deltaTime, 0);
            transform.localScale = Vector3.one * (1 + 0.08f * beat);
            lamp.color = Color.HSVToRGB(Mathf.Repeat((Music.I ? Music.I.Beats : 0) * 0.19f, 1), 0.65f, 1);
            lamp.intensity = star.Awake_ ? 4 + 14 * beat * beat : 3;
        }
    }
}
