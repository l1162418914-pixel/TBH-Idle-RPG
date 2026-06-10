using System.IO;
using UnityEditor;
using UnityEngine;

namespace TBH.CQ.Editor
{
    public static class CqShellProjectSetup
    {
        static readonly string[] Folders =
        {
            "Assets/Scenes",
            "Assets/Prefabs",
            "Assets/Art/Sprites",
            "Assets/Shaders",
            "Assets/Settings",
            "Build"
        };

        public static void EnsureFolders()
        {
            foreach (var folder in Folders)
            {
                if (AssetDatabase.IsValidFolder(folder))
                    continue;
                var parts = folder.Split('/');
                var current = parts[0];
                for (var i = 1; i < parts.Length; i++)
                {
                    var next = current + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                        AssetDatabase.CreateFolder(current, parts[i]);
                    current = next;
                }
            }
        }

        public static void OpenReadme()
        {
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../README.md"));
            if (File.Exists(path))
                EditorUtility.OpenWithDefaultApp(path);
            else
                Debug.LogWarning($"README not found: {path}");
        }
    }
}
