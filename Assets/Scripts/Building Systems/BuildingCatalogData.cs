using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generated list of building prefabs under Assets/Prefabs/Buildings, grouped by
/// <see cref="Building.buildingCategory"/>. Populate via Tools/Purgamatic/Generate Building Catalog.
/// </summary>
[CreateAssetMenu(fileName = "BuildingCatalogData", menuName = "Purgamatic/Building Catalog Data")]
public class BuildingCatalogData : ScriptableObject
{
    [Serializable]
    public class CategoryPrefabs
    {
        public string category;
        public List<GameObject> prefabs = new List<GameObject>();
    }

    [SerializeField] List<CategoryPrefabs> _categories = new List<CategoryPrefabs>();

    public IReadOnlyList<CategoryPrefabs> Categories => _categories;

    /// <summary>
    /// <see cref="Building"/> references from prefab assets (metadata reads only; do not rely on instance state).
    /// </summary>
    public Dictionary<string, List<Building>> ToBuildingDictionary()
    {
        var dict = new Dictionary<string, List<Building>>(StringComparer.Ordinal);
        foreach (var row in _categories)
        {
            if (string.IsNullOrEmpty(row.category))
                continue;
            if (!dict.TryGetValue(row.category, out var list))
            {
                list = new List<Building>();
                dict[row.category] = list;
            }
            foreach (var prefabRoot in row.prefabs)
            {
                if (prefabRoot == null)
                    continue;
                var b = prefabRoot.GetComponentInChildren<Building>(true);
                if (b != null)
                    list.Add(b);
            }
        }
        return dict;
    }
}
