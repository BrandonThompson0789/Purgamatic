using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// UI bridge: maps pointer positions on a RawImage to world-space rays from a render-texture camera.
/// Pair with one or more <see cref="InteractableObject"/> instances in the source scene.
/// </summary>
public class PictureInPictureUI : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("miningSceneName")]
    private string sourceSceneName = "Mining Scene";

    [SerializeField, FormerlySerializedAs("mineViewImage")]
    private RawImage viewImage;

    [SerializeField, FormerlySerializedAs("mineCamera")]
    private Camera sourceCamera;

    [Tooltip("Optional: only these interactables are reset when ResetInteractables runs. If empty, every InteractableObject in the source scene is reset.")]
    [SerializeField] private InteractableObject[] resetTargets;

    /// <summary>Convenience when a single PiP is active; assign <see cref="InteractableObject.pipSource"/> when using multiple.</summary>
    public static PictureInPictureUI Instance { get; private set; }

    private void Awake()
    {
        Instance = this;

        if (viewImage == null)
            viewImage = GetComponent<RawImage>();

        AutoGatherSourceCamera();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public bool IsPointerInsideView(Vector2 screenPosition)
    {
        if (viewImage == null)
            return false;

        RectTransform rectTransform = viewImage.rectTransform;
        Camera eventCamera = null;
        Canvas canvas = viewImage.canvas;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            eventCamera = canvas.worldCamera;

        return RectTransformUtility.RectangleContainsScreenPoint(rectTransform, screenPosition, eventCamera);
    }

    public bool TryGetWorldRay(Vector2 screenPosition, out Ray ray)
    {
        ray = default;

        if (sourceCamera == null)
            AutoGatherSourceCamera();

        if (viewImage == null || sourceCamera == null)
            return false;
        if (!IsPointerInsideView(screenPosition))
            return false;

        RectTransform rectTransform = viewImage.rectTransform;
        Camera eventCamera = null;
        Canvas canvas = viewImage.canvas;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            eventCamera = canvas.worldCamera;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPosition, eventCamera, out Vector2 localPoint))
            return false;

        Rect rect = rectTransform.rect;
        float normalizedX = Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x);
        float normalizedY = Mathf.InverseLerp(rect.yMin, rect.yMax, localPoint.y);

        Vector3 viewportPoint = new Vector3(normalizedX, normalizedY, 0f);
        ray = sourceCamera.ViewportPointToRay(viewportPoint);
        return true;
    }

    public int GetSourceCameraCullingMask()
    {
        if (sourceCamera == null)
            AutoGatherSourceCamera();

        return sourceCamera != null ? sourceCamera.cullingMask : ~0;
    }

    /// <summary>Obsolete name kept for existing UnityEvents / prefabs.</summary>
    public void resetPickaxePosition() => ResetInteractables();

    public void ResetInteractables()
    {
        Scene scene = SceneManager.GetSceneByName(sourceSceneName);
        if (!scene.IsValid() || !scene.isLoaded)
            return;

        if (resetTargets != null && resetTargets.Length > 0)
        {
            for (int i = 0; i < resetTargets.Length; i++)
            {
                if (resetTargets[i] != null)
                    resetTargets[i].ResetToInitialTransform();
            }
            return;
        }

        InteractableObject[] inScene = FindComponentsInScene<InteractableObject>(scene);
        for (int i = 0; i < inScene.Length; i++)
        {
            if (inScene[i] != null)
                inScene[i].ResetToInitialTransform();
        }
    }

    private void AutoGatherSourceCamera()
    {
        Scene scene = SceneManager.GetSceneByName(sourceSceneName);
        if (!scene.IsValid() || !scene.isLoaded)
            return;

        if (sourceCamera == null)
            sourceCamera = FindSourceCamera(scene);
    }

    private Camera FindSourceCamera(Scene scene)
    {
        Camera[] cameras = FindComponentsInScene<Camera>(scene);
        if (viewImage != null && viewImage.texture != null)
        {
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i].targetTexture == viewImage.texture)
                    return cameras[i];
            }
        }

        if (cameras.Length > 0)
            return cameras[0];

        return null;
    }

    private static T[] FindComponentsInScene<T>(Scene scene) where T : Component
    {
        List<T> found = new List<T>();
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
            found.AddRange(roots[i].GetComponentsInChildren<T>(true));

        return found.ToArray();
    }
}
