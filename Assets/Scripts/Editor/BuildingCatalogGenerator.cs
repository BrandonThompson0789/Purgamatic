using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Scans prefabs under Assets/Prefabs/Buildings (recursive), finds <see cref="Building"/>,
/// and writes a <see cref="BuildingCatalogData"/> asset.
/// </summary>
public static class BuildingCatalogGenerator
{
    public const string ScanFolder = "Assets/Prefabs/Buildings";
    public const string DefaultOutputAssetPath = "Assets/Prefabs/Buildings/BuildingCatalogData.asset";

    [MenuItem("Tools/Purgamatic/Generate Building Catalog")]
    public static void Generate()
    {
        if (!AssetDatabase.IsValidFolder(ScanFolder))
        {
            Debug.LogError($"[BuildingCatalog] Scan folder missing: {ScanFolder}");
            return;
        }

        var byCategory = new Dictionary<string, List<GameObject>>(System.StringComparer.Ordinal);

        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { ScanFolder });
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (root == null)
                continue;

            var building = root.GetComponentInChildren<Building>(true);
            if (building == null)
            {
                Debug.LogWarning($"[BuildingCatalog] Skipping prefab (no Building): {path}");
                continue;
            }

            var cat = string.IsNullOrWhiteSpace(building.buildingCategory)
                ? "Uncategorized"
                : building.buildingCategory.Trim();
            if(cat.Contains("Uncategorized")){
                Debug.LogWarning($"[BuildingCatalog] Skipping prefab (category contains 'Uncategorized'): {path}");
                continue;
            }
            if (!byCategory.TryGetValue(cat, out var list))
            {
                list = new List<GameObject>();
                byCategory[cat] = list;
            }
            
            list.Add(root);
        }

        foreach (var kv in byCategory)
            kv.Value.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));

        var orderedCategories = byCategory.Keys.OrderBy(k => k, System.StringComparer.OrdinalIgnoreCase).ToList();
        var rows = new List<BuildingCatalogData.CategoryPrefabs>();
        foreach (var cat in orderedCategories)
        {
            rows.Add(new BuildingCatalogData.CategoryPrefabs
            {
                category = cat,
                prefabs = new List<GameObject>(byCategory[cat])
            });
        }

        var data = AssetDatabase.LoadAssetAtPath<BuildingCatalogData>(DefaultOutputAssetPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<BuildingCatalogData>();
            AssetDatabase.CreateAsset(data, DefaultOutputAssetPath);
        }

        var so = new SerializedObject(data);
        var catsProp = so.FindProperty("_categories");
        catsProp.ClearArray();
        for (var i = 0; i < rows.Count; i++)
        {
            catsProp.arraySize++;
            var rowProp = catsProp.GetArrayElementAtIndex(catsProp.arraySize - 1);
            rowProp.FindPropertyRelative("category").stringValue = rows[i].category;
            var prefabsProp = rowProp.FindPropertyRelative("prefabs");
            prefabsProp.ClearArray();
            foreach (var prefab in rows[i].prefabs)
            {
                prefabsProp.arraySize++;
                prefabsProp.GetArrayElementAtIndex(prefabsProp.arraySize - 1).objectReferenceValue = prefab;
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();

        var totalPrefabs = rows.Sum(r => r.prefabs.Count);
        Debug.Log($"[BuildingCatalog] Wrote {rows.Count} categories, {totalPrefabs} prefabs → {DefaultOutputAssetPath}");
    }
}
