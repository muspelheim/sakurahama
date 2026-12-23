using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Street.EditorTools
{
    /// Changes made by hand in a scene survive a rebuild. Two kinds: new things, put under the object "Handmade", are kept as a prefab;
    /// generated things that were moved, turned, scaled or switched off are remembered by name and put there again.
    public static class Handmade
    {
        const string Dir = "Assets/Handmade", Root = "Handmade";

        [Serializable] class Row { public string path; public Vector3 pos, turn, scale; public bool on; }

        [Serializable] class Sheet { public List<Row> rows = new List<Row>(); }

        static string Moves(string s) => $"{Dir}/{s} moved.json";
        static string Made(string s) => $"{Dir}/{s} generated.json";
        static string Prefab(string s) => $"{Dir}/{s}.prefab";

        static Sheet Read(string p) => File.Exists(p) ? JsonUtility.FromJson<Sheet>(File.ReadAllText(p)) : new Sheet();

        static void Write(string p, Sheet s)
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(p, JsonUtility.ToJson(s, true));
        }

        static string Path(Transform t)
        {
            string n = t.name;
            if (t.parent)
            {
                int same = 0;
                for (int i = 0; i < t.GetSiblingIndex(); i++)
                    if (t.parent.GetChild(i).name == t.name) same++;
                if (same > 0) n += "#" + same;
                return Path(t.parent) + "/" + n;
            }
            return n;
        }

        /// Scenery only: people, camera and rules belong to the code.
        static IEnumerable<Transform> Scenery()
        {
            foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (g.name != "Street" && g.name != "Covers") continue;
                foreach (var t in g.GetComponentsInChildren<Transform>(true)) yield return t;
            }
        }

        static Row Of(Transform t) => new Row { path = Path(t), pos = t.localPosition, turn = t.localEulerAngles, scale = t.localScale,
            on = t.gameObject.activeSelf };

        static bool Same(Row a, Row b) => (a.pos - b.pos).sqrMagnitude < 1e-6f
            && Quaternion.Angle(Quaternion.Euler(a.turn), Quaternion.Euler(b.turn)) < 0.05f && (a.scale - b.scale).sqrMagnitude < 1e-6f
            && a.on == b.on;

        /// Before a rebuild: what did somebody change in the saved scene?
        public static void Collect(string scenePath)
        {
            string s = System.IO.Path.GetFileNameWithoutExtension(scenePath);
            if (!File.Exists(scenePath) || !File.Exists(Made(s))) return;
            EditorSceneManager.OpenScene(scenePath);
            var made = new Dictionary<string, Row>();
            foreach (var r in Read(Made(s)).rows) made[r.path] = r;
            var moved = new Dictionary<string, Row>();
            foreach (var r in Read(Moves(s)).rows) moved[r.path] = r;
            int n = 0;
            foreach (var t in Scenery())
            {
                var now = Of(t);
                if (!made.TryGetValue(now.path, out var was)) continue;
                if (Same(now, was))
                    moved.Remove(now.path);
                else
                {
                    moved[now.path] = now;
                    n++;
                }
            }
            var all = new Sheet();
            all.rows.AddRange(moved.Values);
            Write(Moves(s), all);
            var hand = GameObject.Find(Root);
            if (hand && hand.transform.childCount > 0)
            {
                Directory.CreateDirectory(Dir);
                PrefabUtility.SaveAsPrefabAsset(hand, Prefab(s));
            }
            Debug.Log($"[Handmade] {s}: {n} changed objects, {(hand ? hand.transform.childCount : 0)} added");
        }

        /// After generation, before the walkable ground is computed.
        public static void Apply(string s)
        {
            var made = new Sheet();
            var by = new Dictionary<string, Transform>();
            foreach (var t in Scenery())
            {
                made.rows.Add(Of(t));
                by[Path(t)] = t;
            }
            Write(Made(s), made);
            int n = 0;
            foreach (var r in Read(Moves(s)).rows)
            {
                if (!by.TryGetValue(r.path, out var t)) continue;
                t.localPosition = r.pos;
                t.localEulerAngles = r.turn;
                t.localScale = r.scale;
                t.gameObject.SetActive(r.on);
                n++;
            }
            var old = GameObject.Find(Root);
            if (old) UnityEngine.Object.DestroyImmediate(old);
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab(s));
            var hand = p ? (GameObject)PrefabUtility.InstantiatePrefab(p) : new GameObject(Root);
            hand.name = Root;
            Physics.SyncTransforms();
            if (n > 0 || p) Debug.Log($"[Handmade] {s}: put back {n} changes and {hand.transform.childCount} added objects");
        }

        /// To see right away that a change will be kept.
        [MenuItem("Street/Keep my changes to this scene")] public static void Keep()
        {
            var sc = SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(sc);
            Collect(sc.path);
        }
    }
}
