using System;
using UnityEditor;
using UnityEngine;

public static class ArenaContentBuilder
{
    [MenuItem("Aetheria/Generate Arena Spells")]
    public static void Generate()
    {
        EnsureFolder("Assets", "Resources");
        EnsureFolder("Assets/Resources", "Spells");
        for (int i = 0; i < SpellDefinition.DefaultKeys.Length; i++)
        {
            string key = SpellDefinition.DefaultKeys[i];
            string path = "Assets/Resources/Spells/" + i.ToString("00") + "_" + key + ".asset";
            var existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing != null)
            {
                if (!(existing is SpellDefinition))
                    throw new InvalidOperationException("Arena spell path contains another asset type: " + path);
                continue;
            }
            var spell = SpellDefinition.CreateDefault(key);
            AssetDatabase.CreateAsset(spell, path);
            EditorUtility.SetDirty(spell);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Aetheria arena: five reusable spell definitions available in Resources/Spells.");
    }

    private static void EnsureFolder(string parent, string name)
    {
        string path = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(path))
        {
            string guid = AssetDatabase.CreateFolder(parent, name);
            if (string.IsNullOrEmpty(guid))
                throw new InvalidOperationException("Cannot create arena content folder: " + path);
        }
    }
}
