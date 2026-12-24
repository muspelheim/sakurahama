using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Street.EditorTools
{
    /// In a fresh copy of the project Unity may read the characters before their shaders, and every such import fails.
    /// This reads the failed ones again once the shaders are there.
    [InitializeOnLoad] public static class FirstImport
    {
        static FirstImport()
        {
            if (!Application.isBatchMode) EditorApplication.delayCall += Mend;
        }

        public static void Mend()
        {
            var bad = Directory.GetFiles("Assets/Characters", "*.vrm").Select(p => p.Replace('\\', '/'))
                .Where(p => !AssetDatabase.LoadAssetAtPath<GameObject>(p)).ToArray();
            if (bad.Length == 0) return;
            foreach (var p in bad) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var still = bad.Where(p => !AssetDatabase.LoadAssetAtPath<GameObject>(p)).ToArray();
            Debug.Log($"[Street] characters read again: {bad.Length}, still broken: {still.Length}");
            if (still.Length == 0) return;
            Debug.LogError("[Street] these characters cannot be read: " + string.Join(", ", still));
            if (Application.isBatchMode) EditorApplication.Exit(4);
        }
    }
}
