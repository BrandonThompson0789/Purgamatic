using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Maps building prefabs to generated sprites (see Tools/Purgamatic/Generate Building Icons).
/// </summary>
[CreateAssetMenu(fileName = "BuildingIconCatalogData", menuName = "Purgamatic/Building Icon Catalog Data")]
public class BuildingIconCatalogData : ScriptableObject
{
    [Serializable]
    public class PrefabIconRow
    {
        public GameObject prefab;
        public Sprite icon;
    }

    [SerializeField] List<PrefabIconRow> _icons = new List<PrefabIconRow>();

    public IReadOnlyList<PrefabIconRow> Icons => _icons;

    public Sprite GetIconForPrefab(GameObject prefab)
    {
        if (prefab == null)
            return null;
        foreach (var row in _icons)
        {
            if (row.prefab == prefab)
                return row.icon;
        }
        return null;
    }

    public bool TryGetIconForPrefab(GameObject prefab, out Sprite icon)
    {
        icon = GetIconForPrefab(prefab);
        return icon != null;
    }
}
