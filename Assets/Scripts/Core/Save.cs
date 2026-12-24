using System;
using System.IO;
using UnityEngine;

namespace Street
{
    /// Her work record book: the only thing that survives a shift. Plain JSON next to the player's log.
    [Serializable] public class Save
    {
        public int shifts, kills, waves, bosses, wins, bestWave, bestKills, evolved, errands;
        public long yen;

        static Save now;
        static string Path => System.IO.Path.Combine(Application.persistentDataPath, "work.json");
        /// The test bot plays with an empty book and never writes into it.
        static bool Dry => Controls.Auto || AutoTest.Gallery;

        public static Save I
        {
            get
            {
                if (now != null) return now;
                now = new Save();
                if (Dry) return now;
                try
                {
                    if (File.Exists(Path))
                        JsonUtility.FromJsonOverwrite(File.ReadAllText(Path), now);
                    else
                    {
                        now.bestWave = PlayerPrefs.GetInt("festival.wave", 0);
                        now.bestKills = PlayerPrefs.GetInt("festival.kills", 0);
                    }
                }
                catch (Exception e) { Debug.LogWarning("Work record book is unreadable, starting a new one: " + e.Message); }
                return now;
            }
        }

        public static void Write()
        {
            if (Dry || now == null) return;
            try
            {
                File.WriteAllText(Path + ".new", JsonUtility.ToJson(now, true));
                if (File.Exists(Path)) File.Delete(Path);
                File.Move(Path + ".new", Path);
            }
            catch (Exception e) { Debug.LogWarning("Work record book was not saved: " + e.Message); }
        }

        // Experience: a zombie is a point, a wave ten, an errand twenty-five, a boss fifty.
        static readonly (int from, string name)[] ranks =
        {
            (0, "СТАЖЁР"),
            (60, "КАССИР"),
            (180, "СТАРШИЙ КАССИР"),
            (400, "ЗАВСЕКЦИЕЙ ПОКОЙНИКОВ"),
            (800, "ЗАМЕСТИТЕЛЬ УПРАВЛЯЮЩЕГО"),
            (1500, "УПРАВЛЯЮЩАЯ"),
            (3000, "ЛЕГЕНДА РАЙОНА"),
        };
        public int Points => kills + 10 * waves + 50 * bosses + 25 * errands;
        public int Rank
        {
            get
            {
                int r = 0;
                while (r + 1 < ranks.Length && Points >= ranks[r + 1].from) r++;
                return r;
            }
        }
        public string Title => ranks[Rank].name;
        public string Line
        {
            get
            {
                string next = Rank + 1 < ranks.Length ? $"до повышения {ranks[Rank + 1].from - Points}" : "выше только бабушка";
                return $"ТРУДОВАЯ КНИЖКА    {Title}    смен {shifts}, уволено зомби {kills}, {next}";
            }
        }
        /// What seniority gives at the start of a shift.
        public string Bonus => Rank == 0 ? "" : $"стаж даёт: ¥ {StartYen}, онигири +{Rank}{(Rank >= 3 ? ", деталь" : "")}{(Rank >= 5 ? ", карта" : "")}";
        public int StartYen => Rank * 200;
    }
}
