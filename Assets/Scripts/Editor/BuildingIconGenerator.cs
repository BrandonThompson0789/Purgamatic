using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Renders building prefabs to PNG sprites under Assets/Prefabs/Buildings/Icons using layer
/// <c>Icon Generator</c> (camera + lights cull only that layer). Updates
/// <see cref="BuildingIconCatalogData"/>.
/// </summary>
public static class BuildingIconGenerator
{
    public const string ScanFolder = "Assets/Prefabs/Buildings";
    public const string IconsSubfolder = "Icons";
    public const string DefaultCatalogAssetPath = "Assets/Prefabs/Buildings/BuildingIconCatalogData.asset";

    public const string IconLayerName = "Icon Generator";
    const int RenderSize = 512;
    const float CameraPadding = 1.22f;

    [MenuItem("Tools/Purgamatic/Generate Building Icons")]
    public static void Generate()
    {
        if (!AssetDatabase.IsValidFolder(ScanFolder))
        {
            Debug.LogError($"[BuildingIcons] Scan folder missing: {ScanFolder}");
            return;
        }

        var iconLayer = LayerMask.NameToLayer(IconLayerName);
        if (iconLayer < 0)
        {
            Debug.LogError(
                $"[BuildingIcons] Layer \"{IconLayerName}\" not found. Add it in Edit → Project Settings → Tags and Layers.");
            return;
        }

        var iconsFolder = $"{ScanFolder}/{IconsSubfolder}";
        if (!AssetDatabase.IsValidFolder(iconsFolder))
            AssetDatabase.CreateFolder(ScanFolder, IconsSubfolder);

        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { ScanFolder });
        var paths = guids.Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => !p.StartsWith(iconsFolder + "/") && !p.Contains("/" + IconsSubfolder + "/"))
            .OrderBy(p => p, System.StringComparer.OrdinalIgnoreCase)
            .ToList();

        var rows = new List<BuildingIconCatalogData.PrefabIconRow>();
        var usedFileNames = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

        var oldAmbientMode = RenderSettings.ambientMode;
        var oldAmbientLight = RenderSettings.ambientLight;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.52f, 0.52f, 0.55f);

        try
        {
            foreach (var path in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    continue;

                if (prefab.GetComponentInChildren<Renderer>(true) == null)
                {
                    Debug.LogWarning($"[BuildingIcons] Skipping (no Renderer): {path}");
                    continue;
                }

                var baseName = $"{prefab.name}_icon";
                var fileName = MakeUniqueSafeFileName(baseName, usedFileNames);
                var pngPath = $"{iconsFolder}/{fileName}.png";

                if (!TryRenderToPng(prefab, iconLayer, pngPath))
                    continue;

                AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
                ConfigureSpriteImporter(pngPath);

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
                if (sprite == null)
                {
                    Debug.LogWarning($"[BuildingIcons] Could not load Sprite after import: {pngPath}");
                    continue;
                }

                usedFileNames.Add(fileName);
                rows.Add(new BuildingIconCatalogData.PrefabIconRow { prefab = prefab, icon = sprite });
            }
        }
        finally
        {
            RenderSettings.ambientMode = oldAmbientMode;
            RenderSettings.ambientLight = oldAmbientLight;
        }

        WriteCatalogAsset(rows);
        AssetDatabase.SaveAssets();
        Debug.Log($"[BuildingIcons] Wrote {rows.Count} icons → {iconsFolder} and catalog {DefaultCatalogAssetPath}");
    }

    static string MakeUniqueSafeFileName(string baseName, HashSet<string> used)
    {
        var safe = SanitizeFileName(baseName);
        if (!used.Contains(safe))
            return safe;
        for (var i = 2; i < 10000; i++)
        {
            var candidate = $"{safe}_{i}";
            if (!used.Contains(candidate))
                return candidate;
        }
        return $"{safe}_{System.Guid.NewGuid():N}".Substring(0, 32);
    }

    static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(name.Length);
        foreach (var c in name)
        {
            if (c < 32 || System.Array.IndexOf(invalid, c) >= 0)
                sb.Append('_');
            else
                sb.Append(c);
        }
        if (sb.Length == 0)
            sb.Append("icon");
        return sb.ToString();
    }

    static bool TryRenderToPng(GameObject prefabAsset, int iconLayer, string pngAssetPath)
    {
        GameObject instance = null;
        Camera cam = null;
        Light key = null;
        Light fill = null;
        RenderTexture rt = null;

        try
        {
            instance = PrefabUtility.InstantiatePrefab(prefabAsset) as GameObject;
            if (instance == null)
                return false;
            instance.SetActive(true);
            SetLayerRecursive(instance.transform, iconLayer);

            var bounds = CalculateWorldBounds(instance);
            if (bounds.size.sqrMagnitude < 1e-8f)
                bounds = new Bounds(instance.transform.position, Vector3.one * 0.5f);

            var camGo = new GameObject("TempIconCamera");
            camGo.hideFlags = HideFlags.HideAndDontSave;
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.cullingMask = 1 << iconLayer;
            cam.orthographic = false;
            cam.fieldOfView = 28f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 10000f;
            cam.enabled = false;
            cam.allowMSAA = true;

            rt = new RenderTexture(RenderSize, RenderSize, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 2;
            cam.targetTexture = rt;
            cam.aspect = 1f;

            PlaceCamera(cam.transform, bounds);

            var keyGo = new GameObject("TempIconKeyLight");
            keyGo.hideFlags = HideFlags.HideAndDontSave;
            key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.05f;
            key.cullingMask = 1 << iconLayer;
            key.transform.rotation = Quaternion.Euler(42f, -148f, 6f);

            var fillGo = new GameObject("TempIconFillLight");
            fillGo.hideFlags = HideFlags.HideAndDontSave;
            fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.35f;
            fill.cullingMask = 1 << iconLayer;
            fill.transform.rotation = Quaternion.Euler(8f, 118f, 0f);

            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(RenderSize, RenderSize, TextureFormat.ARGB32, false);
            tex.ReadPixels(new Rect(0, 0, RenderSize, RenderSize), 0, 0);
            tex.Apply();

            var bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            var fullPath =
                Path.Combine(
                    Path.GetDirectoryName(Application.dataPath) ?? "",
                    pngAssetPath.Replace('/', Path.DirectorySeparatorChar));
            File.WriteAllBytes(fullPath, bytes);
            return true;
        }
        finally
        {
            if (cam != null)
                cam.targetTexture = null;
            if (rt != null)
            {
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            if (fill != null)
                Object.DestroyImmediate(fill.gameObject);
            if (key != null)
                Object.DestroyImmediate(key.gameObject);
            if (cam != null)
                Object.DestroyImmediate(cam.gameObject);
            if (instance != null)
                Object.DestroyImmediate(instance);
            RenderTexture.active = null;
        }
    }

    static Bounds CalculateWorldBounds(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return new Bounds(root.transform.position, Vector3.zero);
        var b = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }

    static void PlaceCamera(Transform camTransform, Bounds bounds)
    {
        var center = bounds.center;
        var radius = bounds.extents.magnitude;
        if (radius < 1e-4f)
            radius = 0.25f;

        var worldDir = new Vector3(1f, 0.55f, -1f).normalized;
        var fovRad = 28f * Mathf.Deg2Rad;
        var dist = radius / Mathf.Sin(fovRad * 0.5f) * CameraPadding;

        camTransform.position = center + worldDir * dist;
        camTransform.LookAt(center, Vector3.up);
    }

    static void SetLayerRecursive(Transform t, int layer)
    {
        t.gameObject.layer = layer;
        for (var i = 0; i < t.childCount; i++)
            SetLayerRecursive(t.GetChild(i), layer);
    }

    static void ConfigureSpriteImporter(string assetPath)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
            return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = RenderSize;
        importer.SaveAndReimport();
    }

    static void WriteCatalogAsset(List<BuildingIconCatalogData.PrefabIconRow> rows)
    {
        var data = AssetDatabase.LoadAssetAtPath<BuildingIconCatalogData>(DefaultCatalogAssetPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<BuildingIconCatalogData>();
            AssetDatabase.CreateAsset(data, DefaultCatalogAssetPath);
        }

        var so = new SerializedObject(data);
        var list = so.FindProperty("_icons");
        list.ClearArray();
        foreach (var row in rows)
        {
            list.arraySize++;
            var el = list.GetArrayElementAtIndex(list.arraySize - 1);
            el.FindPropertyRelative("prefab").objectReferenceValue = row.prefab;
            el.FindPropertyRelative("icon").objectReferenceValue = row.icon;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
    }
}
