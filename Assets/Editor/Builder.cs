using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Street.EditorTools
{
    /// Menu "Street" and batch entry points: Setup -> Make -> Build.
    public static class Builder
    {
        const string ScenePath = "Assets/Scenes/Street.unity", NightPath = "Assets/Scenes/Festival.unity";

        [MenuItem("Street/1 Project settings")] public static void Setup()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.companyName = "Sakurahama";
            PlayerSettings.productName = "Sakurahama";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.show = false;
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            ps.FindProperty("activeInputHandler").intValue = 1;
            ps.ApplyModifiedPropertiesWithoutUndo();
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var ly = tm.FindProperty("layers");
            foreach (var (i, n) in new[] { (8, "Player"), (9, "Enemy"), (10, "Ragdoll"), (11, "Debris"), (12, "Thin"), (13, "Fallen") })
                ly.GetArrayElementAtIndex(i).stringValue = n;
            tm.ApplyModifiedPropertiesWithoutUndo();
            Pipeline();
            AssetDatabase.SaveAssets();
            Debug.Log("[Street] setup done");
        }

        static void Pipeline()
        {
            Directory.CreateDirectory("Assets/Settings");
            AssetDatabase.Refresh();
            const string rp = "Assets/Settings/Renderer.asset", ap = "Assets/Settings/URP.asset";
            AssetDatabase.DeleteAsset(ap);
            AssetDatabase.DeleteAsset(rp);
            var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
            rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            AssetDatabase.CreateAsset(rd, rp);
            var ao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            ao.name = "SSAO";
            AssetDatabase.AddObjectToAsset(ao, rd);
            var so = new SerializedObject(ao);
            so.FindProperty("m_Settings.Intensity").floatValue = 1.6f;
            so.FindProperty("m_Settings.Radius").floatValue = 0.28f;
            so.FindProperty("m_Settings.Falloff").floatValue = 60;
            so.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            rd.rendererFeatures.Add(ao);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ao, out _, out long id);
            var ro = new SerializedObject(rd);
            var map = ro.FindProperty("m_RendererFeatureMap");
            map.arraySize = 1;
            map.GetArrayElementAtIndex(0).longValue = id;
            ro.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rd);
            var a = UniversalRenderPipelineAsset.Create(rd);
            AssetDatabase.CreateAsset(a, ap);
            a.msaaSampleCount = 4;
            a.supportsHDR = true;
            a.shadowDistance = 75;
            a.shadowCascadeCount = 4;
            a.cascade4Split = new Vector3(0.09f, 0.24f, 0.52f);
            a.shadowDepthBias = 0.6f;
            a.shadowNormalBias = 0.5f;
            var s = new SerializedObject(a);
            s.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
            s.FindProperty("m_SoftShadowsSupported").boolValue = true;
            s.FindProperty("m_SoftShadowQuality").intValue = 3;
            s.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(a);
            GraphicsSettings.defaultRenderPipeline = a;
            int q = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = a;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                QualitySettings.vSyncCount = 1;
                QualitySettings.skinWeights = SkinWeights.FourBones;
            }
            QualitySettings.SetQualityLevel(q, false);
        }

        static void Textures()
        {
            string[] tile = { "asphalt", "paving", "tile", "wood", "plaster", "roof", "goods", "awning" },
                cut = { "sakura", "leaves", "bush", "flowers", "blood" };
            foreach (var p in Directory.GetFiles("Assets/Art/Textures", "*.png").Select(x => x.Replace('\\', '/')))
            {
                var i = (TextureImporter)AssetImporter.GetAtPath(p);
                string n = Path.GetFileNameWithoutExtension(p);
                bool c = cut.Contains(n);
                i.sRGBTexture = true;
                i.mipmapEnabled = true;
                i.anisoLevel = 8;
                i.alphaIsTransparency = c;
                i.mipMapsPreserveCoverage = c && n != "blood";
                i.alphaTestReferenceValue = 0.45f;
                i.wrapMode = tile.Any(n.StartsWith) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                i.maxTextureSize = 2048;
                i.textureCompression = TextureImporterCompression.CompressedHQ;
                i.filterMode = FilterMode.Trilinear;
                i.SaveAndReimport();
            }
        }

        [MenuItem("Street/2 Build the street scene")] public static void Make()
        {
            // On a fresh checkout the models can be imported before their shaders exist, so import them again here.
            foreach (var v in Directory.GetFiles("Assets/Characters", "*.vrm"))
                AssetDatabase.ImportAsset(v.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
            Textures();
            Cast.ImportClips();
            var hero = Cast.Heroine();
            var zs = Cast.Zombies();
            Scene(hero, zs);
        }

        /// For Tools/build.ps1 -Only Cut.
        public static void Cut() => Trailer.Run();

        [MenuItem("Street/2b Rebuild the street only")] public static void Remake() =>
            Scene(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Mio.prefab"),
            Directory.GetFiles("Assets/Prefabs", "Zombie *.prefab").OrderBy(x => x).Select(x =>
            AssetDatabase.LoadAssetAtPath<GameObject>(x.Replace('\\', '/')).GetComponent<Zombie>()).ToArray());

        static void Scene(GameObject hero, Zombie[] zombies)
        {
            Handmade.Collect(ScenePath);
            Handmade.Collect(NightPath);
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Prefabs");
            var world = new GameObject("Street").transform;
            var mk = new StreetMaker(world);
            mk.Build();
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(47, 148, 0);
            sun.color = new Color(1, 0.955f, 0.89f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1;
            RenderSettings.sun = sun;
            RenderSettings.skybox = Mats.Get("Sky", "Street/Sky");
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.55f, 0.7f);
            RenderSettings.fog = false;
            Handmade.Apply("Street");
            var ns = world.gameObject.AddComponent<NavMeshSurface>();
            ns.collectObjects = CollectObjects.Children;
            ns.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            ns.layerMask = Layers.World;
            ns.overrideVoxelSize = true;
            ns.voxelSize = 0.1f;
            ns.BuildNavMesh();
            mk.Link();
            AssetDatabase.DeleteAsset("Assets/Scenes/NavMesh.asset");
            AssetDatabase.CreateAsset(ns.navMeshData, "Assets/Scenes/NavMesh.asset");
            var junk = Barricades.Make();
            Barricades.Place(false);

            var pl = new GameObject("Player") { layer = Layers.Player };
            pl.transform.position = new Vector3(0.6f, 0.05f, -14);
            var cc = pl.AddComponent<CharacterController>();
            cc.height = 1.42f;
            cc.radius = 0.24f;
            cc.center = new Vector3(0, 0.75f, 0);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.03f;
            var p = pl.AddComponent<Player>();
            var body = (GameObject)PrefabUtility.InstantiatePrefab(hero);
            body.transform.SetParent(pl.transform, false);
            p.model = body.transform;
            p.anim = body.GetComponentInChildren<Animator>();
            p.weapons = Props.Weapons(pl.transform);
            p.skins = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Icons(p.weapons);
            var mel = pl.AddComponent<Melee>();
            p.melee = mel;
            mel.slashMat = Mats.Get("Slash", "Street/Decal", null, new Color(2.1f, 2.1f, 2.1f, 1), m => m.SetFloat("_Lit", 0));
            var hips = p.anim.GetBoneTransform(HumanBodyBones.Hips);
            float back = Cast.BackSurface(body, hips.position.y - 0.005f) - pl.transform.position.z;
            Props.Tanto(mel, hips, new Vector3(hips.position.x - 0.10f, hips.position.y + 0.02f,
                pl.transform.position.z + Mathf.Min(back, -0.07f) - 0.035f));
            Props.Holsters(p.weapons, body.GetComponentsInChildren<Transform>().First(t => t.name == "Backpack"), hips,
                Cast.SideSurface(body, hips.position.y - pl.transform.position.y - 0.05f));
            var rig = new GameObject("Camera").AddComponent<CameraRig>();
            var cam = rig.gameObject.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.nearClipPlane = 0.06f;
            cam.farClipPlane = 1500;
            cam.fieldOfView = 58;
            cam.allowHDR = true;
            rig.gameObject.AddComponent<AudioListener>();
            var cd = rig.gameObject.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = true;
            cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            rig.cam = cam;
            rig.target = pl.transform;
            p.rig = rig;
            rig.transform.position = pl.transform.position + new Vector3(0.4f, 1.3f, -2.3f);
            var post = Post("Post", 0.35f, 9, new Color(0.04f, 0.08f, 0.2f));

            var game = new GameObject("Game");
            var gm = game.AddComponent<Game>();
            gm.prefabs = zombies;
            gm.junk = junk;
            gm.spawns = mk.spawns.ToArray();
            gm.exit = new GameObject("Exit").transform;
            gm.exit.position = new Vector3(0, 0, -58.4f);
            gm.exitRing = Props.DashedRing("ExitRing", 2, 0.13f, new Color(0.45f, 1, 0.85f, 1), gm.exit);
            gm.kit = Props.MedKit(world);
            gm.parts = new[] { PartKind.Power, PartKind.Speed, PartKind.Size,
                PartKind.Control }.Select(k => Prefab(Props.Part(k).gameObject, "Part " + k).GetComponent<Loot>()).ToArray();
            var red = Mats.Toon("BloodDrop", null, Kit.C(0xB5101E), 0, 0, 0.5f);
            var gore = game.AddComponent<Gore>();
            var bm = new Kit();
            bm.Ball(red, Vector3.zero, Vector3.one * 0.5f, null, 8, 6);
            gore.dropMesh = bm.ToMesh("Drop", out _);
            gore.dropMat = red;
            gore.splatMat = Mats.Get("Splat", "Street/Decal", "blood", Kit.C(0xC21628));
            gore.chunkMat = Mats.Toon("Meat", null, null, 0, 0, 0.7f);
            gore.gutMat = Mats.Toon("Guts", null, Kit.C(0xE0697A), 0, 0.05f, 0.9f);
            gore.chunkMeshes = Props.Chunks(gore.chunkMat);
            gore.stump = Prefab(Props.Stump(gore.chunkMat), "Stump");
            game.AddComponent<Stock>().goods = Models.All().Select(g => Prefab(g, g.name)).ToArray();
            var fx = game.AddComponent<Fx>();
            fx.tracerMat = Mats.Get("Tracer", "Street/Decal", null, new Color(1.8f, 1.5f, 0.9f, 1), m => m.SetFloat("_Lit", 0));
            fx.puffMat = Mats.Get("Puff", "Street/Decal", null, new Color(1, 1, 1, 0.7f), m => m.SetTexture("_BaseMap", Dot()));
            fx.shellPrefab = Prefab(Props.Shell(null), "Shell");
            fx.casePrefab = Prefab(Props.Case(null), "Case");
            fx.ghostMat = Mats.Get("Ghost", "Street/Ghost");
            fx.flameMat = Mats.Get("Flame", "Street/Ghost", null, null, m => m.SetFloat("_Flame", 0.05f));
            fx.rainbowMat = Mats.Get("Rainbow", "Street/Rainbow");
            fx.invertMat = Mats.Get("Invert", "Street/Invert");
            Songs(game.AddComponent<Music>());
            var amb = game.AddComponent<Ambience>();
            amb.petalMat = Mats.Toon("Petal", null, Kit.C(0xFFD3E4), 0, 0.3f, 0, true);
            var pk = new Kit();
            pk.Vert4(amb.petalMat, new Vector3(0, 0, -0.5f), new Vector3(-0.36f, 0.12f, 0.1f), new Vector3(0, 0, 0.42f),
                new Vector3(0.36f, 0.12f, 0.1f), Color.white, Vector2.zero, Vector2.one);
            amb.petalMesh = pk.ToMesh("PetalMesh", out _);
            var birds = new GameObject("Birds").AddComponent<Birds>();
            birds.prefab = Prefab(Props.Sparrow(null), "Sparrow");
            new GameObject("HUD").AddComponent<Hud>().blood = Mats.Tex("blood");
            EditorSceneManager.SaveScene(sc, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Street] scene saved");

            // The same street after sunset. Whatever is added or baked from here on needs a new asset name: the first scene is already on disk.
            Object.DestroyImmediate(GameObject.Find("Covers"));
            mk.Festival();
            gm.festival = true;
            sun.name = "Moon";
            sun.transform.rotation = Quaternion.LookRotation(-new Vector3(0.30f, 0.80f, 0.72f));
            sun.color = new Color(0.33f, 0.40f, 0.78f);
            RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.34f);
            post.sharedProfile = Profile("PostNight", 0.62f, 12, new Color(0.03f, 0.02f, 0.10f));
            var fw = new GameObject("Fireworks").AddComponent<Fireworks>();
            fw.spark = Mats.Get("Spark", "Street/Decal", null, new Color(1.7f, 1.65f, 1.6f, 1), m =>
            {
                m.SetFloat("_Lit", 0);
                m.SetFloat("_Fog", 0);
                m.SetTexture("_BaseMap", Dot());
            });
            Handmade.Apply("Festival");
            ns.RemoveData();
            ns.navMeshData = null;
            ns.BuildNavMesh();
            mk.Link();
            AssetDatabase.DeleteAsset("Assets/Scenes/NavMesh Festival.asset");
            AssetDatabase.CreateAsset(ns.navMeshData, "Assets/Scenes/NavMesh Festival.asset");
            Barricades.Place(true);
            EditorSceneManager.SaveScene(sc, NightPath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(NightPath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Street] festival saved");
        }

        /// Side views of the weapons for the cards.
        static void Icons(Weapon[] ws)
        {
            const int W = 720, H = 270;
            Directory.CreateDirectory("Assets/Resources");
            var root = new GameObject("Icon camera");
            var cam = root.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 6;
            root.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            var sun = new GameObject("Icon sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(40, 60, 0);
            sun.intensity = 1.1f;
            for (int i = 0; i < ws.Length; i++)
            {
                var g = Object.Instantiate(ws[i].gameObject, new Vector3(0, 500, 0), Quaternion.identity);
                g.SetActive(true);
                var w = g.GetComponent<Weapon>();
                if (w.Blade)
                {
                    w.bladeR.SetPositionAndRotation(new Vector3(0, 500.05f, -0.28f), Quaternion.Euler(-13, 0, 0));
                    w.bladeL.SetPositionAndRotation(new Vector3(0.03f, 499.95f, 0.36f), Quaternion.Euler(-13, 180, 0));
                }
                var rs = g.GetComponentsInChildren<Renderer>().Where(r => r != w.flashMesh && r.enabled).ToArray();
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                cam.transform.SetPositionAndRotation(b.center + new Vector3(3, 0, 0), Quaternion.Euler(0, -90, 0));
                cam.orthographicSize = Mathf.Max(b.extents.y, b.extents.z * H / W) * 1.08f;
                cam.aspect = W / (float)H;
                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
                cam.targetTexture = rt;
                for (int k = 0; k < 2; k++) cam.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                RenderTexture.active = null;
                cam.targetTexture = null;
                t.Apply();
                string f = $"Assets/Resources/Weapon {i}.png";
                File.WriteAllBytes(f, t.EncodeToPNG());
                AssetDatabase.ImportAsset(f);
                var im = (TextureImporter)AssetImporter.GetAtPath(f);
                im.alphaIsTransparency = true;
                im.mipmapEnabled = false;
                im.wrapMode = TextureWrapMode.Clamp;
                im.textureCompression = TextureImporterCompression.CompressedHQ;
                im.npotScale = TextureImporterNPOTScale.None;
                im.SaveAndReimport();
                Object.DestroyImmediate(g);
            }
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(sun.gameObject);
        }

        /// Title track first, then one per wave. Loudness is measured, so that no track jumps out.
        static void Songs(Music m)
        {
            Music.Track T(string file, string title, string author, bool seamless)
            {
                string p = $"Assets/Music/{file}";
                var i = (AudioImporter)AssetImporter.GetAtPath(p);
                if (!i)
                {
                    Debug.LogError("[Street] missing music " + p);
                    return new Music.Track();
                }
                var s = i.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                i.defaultSampleSettings = s;
                i.SaveAndReimport();
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                c.LoadAudioData();
                var d = new float[c.samples * c.channels];
                double sum = 0;
                if (c.GetData(d, 0))
                    foreach (var x in d) sum += x * x;
                float rms = Mathf.Sqrt((float)(sum / Mathf.Max(1, d.Length))),
                    gain = rms > 0.001f ? Mathf.Clamp(0.13f / rms, 0.35f, 1.6f) : 1;
                Debug.Log($"[Music] {file}: {c.length:F0} s, rms {rms:F3}, gain {gain:F2}, {Key(d, c.channels, c.frequency)}");
                var (bpm, first) = Tempo(d, c.channels, c.frequency);
                Debug.Log($"[Music] {file}: {bpm:F2} beats per minute, the first at {first:F3} s");
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                i.defaultSampleSettings = s;
                i.SaveAndReimport();
                return new Music.Track { clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p), title = title, author = author,
                    gain = gain, seamless = seamless, bpm = bpm, first = first };
            }
            var yuki = T("yuki.mp3", "Adventures of Yuki", "playgb.com (CC BY 4.0)", false);
            var ninja = T("ninja.mp3", "Ninja Anthem", "ISAo, airyluvs.com (OGA-BY 3.0)", false);
            var det = T("determination.mp3", "Determination", "HydroGene (CC0)", false);
            var shmup = T("shmup.mp3", "Japanese-Style Shoot 'em up", "ISAo, airyluvs.com (OGA-BY 3.0)", false);
            m.title = T("market.wav", "Busy Day At The Market", "David McKee (ViRiX), soundcloud.com/virix (CC BY 3.0)", true);
            m.waves = new[] { yuki, ninja, shmup, yuki, ninja };
            m.boss = det;
        }

        /// Tempo of a track and where its beats fall: jumps of loudness in the bass and in the hats, then the comb that catches most of them.
        static (float bpm, float first) Tempo(float[] d, int ch, int rate)
        {
            int hop = rate / 200, n = d.Length / ch / hop;
            float fps = rate / (float)hop;
            var on = new float[n];
            float low = 0, was = 0, l0 = 0, h0 = 0;
            for (int i = 0; i < n; i++)
            {
                double el = 0, eh = 0;
                for (int j = 0; j < hop; j++)
                {
                    float x = 0;
                    for (int c = 0; c < ch; c++) x += d[(i * hop + j) * ch + c];
                    low += (x - low) * 0.022f;   // about 160 Hz
                    el += low * low;
                    eh += (x - was) * (x - was);
                    was = x;
                }
                float l = Mathf.Log((float)el / hop + 1e-5f), h = Mathf.Log((float)eh / hop + 1e-5f);
                on[i] = 1.5f * Mathf.Max(0, l - l0) + Mathf.Max(0, h - h0);
                l0 = Mathf.Lerp(l0, l, 0.35f);
                h0 = Mathf.Lerp(h0, h, 0.35f);
            }
            float mean = on.Average();
            for (int i = 0; i < n; i++) on[i] = Mathf.Min(on[i] - mean, mean * 8);
            float At(float t)
            {
                int i = (int)t;
                return i + 1 < n ? Mathf.Lerp(on[i], on[i + 1], t - i) : 0;
            }
            (float score, float phase) Comb(float period)
            {
                int bins = Mathf.CeilToInt(period);
                float best = -1e9f, ph = 0;
                for (int p = 0; p < bins; p++)
                {
                    float s = 0;
                    int k = 0;
                    for (float t = p; t < n - 1; t += period, k++) s += At(t);
                    s /= Mathf.Max(1, k);
                    if (s > best)
                    {
                        best = s;
                        ph = p;
                    }
                }
                return (best, ph);
            }
            float top = -1e9f, bpm = 120, first = 0;
            for (float b = 84; b < 176; b += 0.05f)
            {
                var (s, p) = Comb(fps * 60f / b);
                s *= Mathf.Exp(-0.5f * Mathf.Pow(Mathf.Log(b / 125, 2) / 0.7f, 2));   // people like it around here
                if (s <= top) continue;
                top = s;
                bpm = b;
                first = p / fps;
            }
            return (bpm, first);
        }

        /// Rough key and mood of a track: note energies against the major and minor profiles.
        static string Key(float[] d, int ch, int rate)
        {
            var bins = new double[12];
            const int N = 8192;
            int step = Mathf.Max(N * ch, d.Length / 160);
            for (int o = 0; o + N * ch < d.Length; o += step)
                for (int n = 0; n < 48; n++)
                {
                    double f = 130.81 * System.Math.Pow(2, n / 12.0), w = 2 * System.Math.PI * f / rate, c = 2 * System.Math.Cos(w), a = 0,
                        b = 0;
                    for (int i = 0; i < N; i++)
                    {
                        double x = d[o + i * ch] * (0.5 - 0.5 * System.Math.Cos(2 * System.Math.PI * i / N)), t = x + c * a - b;
                        b = a;
                        a = t;
                    }
                    bins[n % 12] += System.Math.Sqrt(System.Math.Max(0, a * a + b * b - c * a * b));
                }
            double[] maj = { 6.35, 2.23, 3.48, 2.33, 4.38, 4.09, 2.52, 5.19, 2.39, 3.66, 2.29, 2.88 },
                min = { 6.33, 2.68, 3.52, 5.38, 2.60, 3.53, 2.54, 4.75, 3.98, 2.69, 3.34, 3.17 };
            string best = "";
            double top = -9;
            double Corr(double[] p, int k)
            {
                double mp = p.Average(), mb = bins.Average(), x = 0, y = 0, z = 0;
                for (int i = 0; i < 12; i++)
                {
                    double u = p[i] - mp, v = bins[(i + k) % 12] - mb;
                    x += u * v;
                    y += u * u;
                    z += v * v;
                }
                return x / System.Math.Sqrt(y * z + 1e-12);
            }
            string[] names = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
            for (int k = 0; k < 12; k++)
            {
                double a = Corr(maj, k), b = Corr(min, k);
                if (a > top)
                {
                    top = a;
                    best = names[k] + " major";
                }
                if (b > top)
                {
                    top = b;
                    best = names[k] + " minor";
                }
            }
            return $"{best} ({top:F2})";
        }

        static GameObject Prefab(GameObject g, string n)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(g, $"Assets/Prefabs/{n}.prefab");
            Object.DestroyImmediate(g);
            return p;
        }

        static Texture2D Dot()
        {
            const string p = "Assets/Art/Textures/dot.asset";
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (t) return t;
            t = new Texture2D(64, 64, TextureFormat.RGBA32, true);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((30
                        - Vector2.Distance(new Vector2(x, y), Vector2.one * 31.5f)) / 5)));
            t.Apply();
            AssetDatabase.CreateAsset(t, p);
            return t;
        }

        static Volume Post(string name, float bloom, float color, Color rim)
        {
            var g = new GameObject("Post").AddComponent<Volume>();
            g.isGlobal = true;
            g.sharedProfile = Profile(name, bloom, color, rim);
            return g;
        }

        static VolumeProfile Profile(string name, float bloom, float color, Color rim)
        {
            string p = $"Assets/Settings/{name}.asset";
            AssetDatabase.DeleteAsset(p);
            var pr = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(pr, p);
            T Add<T>() where T : VolumeComponent
            {
                var c = pr.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, pr);
                return c;
            }
            var b = Add<Bloom>();
            b.threshold.Override(1.0f);
            b.intensity.Override(bloom);
            b.scatter.Override(0.6f);
            b.highQualityFiltering.Override(true);
            var c = Add<ColorAdjustments>();
            c.contrast.Override(8);
            c.saturation.Override(color);
            c.postExposure.Override(0.03f);
            var v = Add<Vignette>();
            v.intensity.Override(0.16f);
            v.smoothness.Override(0.5f);
            v.color.Override(rim);
            var tm = Add<Tonemapping>();
            tm.mode.Override(TonemappingMode.None);
            EditorUtility.SetDirty(pr);
            return pr;
        }

        public static void Clips() => Preview.Run();

        [MenuItem("Street/3 Build Windows player")] public static void Build()
        {
            FirstImport.Mend();
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath, NightPath },
                locationPathName = "Build/Sakurahama.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            Debug.Log($"[Street] build {r.summary.result}, {r.summary.totalSize / 1048576} MB, errors {r.summary.totalErrors}");
            if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded && Application.isBatchMode)
                EditorApplication.Exit(3);
        }

        /// Stills from fixed viewpoints, to judge the look without starting the game.
        public static void Stills()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var cam = Camera.main;
            Directory.CreateDirectory("Stills");
            int n = 0;
            foreach (var (pos, rot) in new[]
            {
                (new Vector3(0.9f, 1.4f, -20), new Vector3(3, 0, 0)),
                (new Vector3(-1.5f, 1.4f, 14), new Vector3(2, 8, 0)),
                (new Vector3(1, 1.4f, 18), new Vector3(2, 183, 0)),
                (new Vector3(0, 1.5f, 44), new Vector3(1, 0, 0)),
                (new Vector3(0, 1.5f, -44), new Vector3(-6, 180, 0)),
                (new Vector3(-1, 1.5f, -6), new Vector3(3, 62, 0)),
                (new Vector3(1.6f, 1.05f, -12.2f), new Vector3(5, 210, 0)),
                (new Vector3(0, 32, -30), new Vector3(45, 0, 0))
            })
            {
                cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(rot));
                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                cam.targetTexture = rt;
                for (int i = 0; i < 2; i++) cam.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                t.Apply();
                File.WriteAllBytes($"Stills/view{n++}.png", t.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
            }
            Debug.Log("[Street] stills " + n);
        }
    }
}
