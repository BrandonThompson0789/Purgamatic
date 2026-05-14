using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class ObjectiveUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{

    [SerializeField] private ProgressObjective objective;
    [SerializeField] private Image objectiveIconImage;
    [SerializeField] private Color incompleteColor = Color.gray;
    [SerializeField] private Color completedColor = Color.white;

    private ToolTip toolTip;
    private Image image;
    private RectTransform rectTransform;
    private RectTransform progressScreenRect;
    private Canvas rootCanvas;
    private Camera uiCamera;

    private readonly List<GameObject> dependencyLineObjects = new List<GameObject>();
    private static readonly Dictionary<string, ObjectiveUI> objectiveUiById = new Dictionary<string, ObjectiveUI>();

    private void Awake()
    {
        toolTip = FindObjectOfType<ToolTip>();
        image = GetComponent<Image>();
        rectTransform = GetComponent<RectTransform>();
        RegisterObjectiveUi();
        ResolveProgressScreen();
        ApplyObjectiveVisuals();
    }

    private void OnEnable()
    {
        RegisterObjectiveUi();
    }

    private void OnDisable()
    {
        UnregisterObjectiveUi();
        ClearDependencyLines();
    }

    private void OnDestroy()
    {
        UnregisterObjectiveUi();
        ClearDependencyLines();
    }

    private void OnValidate()
    {
        if(objectiveIconImage == null)
            objectiveIconImage = GetComponent<Image>();
        ApplyObjectiveVisuals();
    }

    private void ApplyObjectiveVisuals()
    {
        if(objective == null)
            return;

        gameObject.name = $"{objective.DisplayName}";

        if(objectiveIconImage != null)
            objectiveIconImage.sprite = objective.Icon;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if(objective == null)
            return;

        if(toolTip == null)
            toolTip = FindObjectOfType<ToolTip>();
        if(toolTip == null)
            return;

        int progress = ProgressObjectiveManager.GetObjectiveProgress(objective.ObjectiveId);
        bool completed = ProgressObjectiveManager.IsObjectiveCompleted(objective.ObjectiveId);
        //string status = ProgressObjectiveManager.IsObjectiveCompleted(objective.ObjectiveId) ? "Completed" : "In Progress";
        toolTip.show(true);
        if(completed)
            toolTip.SetText($"{objective.DisplayName}\nCompleted\n{objective.Description}");
        else
            toolTip.SetText($"{objective.DisplayName}\nIn Progress ({progress}/{objective.RequiredCount})\n{objective.Description}");

        DrawDependencyLines();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ClearDependencyLines();

        if(toolTip == null)
            return;
        toolTip.show(false);
    }

    private void Update()
    {
        if(image == null || objective == null)
            return;

        image.color = ProgressObjectiveManager.IsObjectiveCompleted(objective.ObjectiveId)
            ? completedColor
            : incompleteColor;
    }

    private void RegisterObjectiveUi()
    {
        if(objective == null || string.IsNullOrEmpty(objective.ObjectiveId))
            return;
        objectiveUiById[objective.ObjectiveId] = this;
    }

    private void UnregisterObjectiveUi()
    {
        if(objective == null || string.IsNullOrEmpty(objective.ObjectiveId))
            return;

        if(objectiveUiById.TryGetValue(objective.ObjectiveId, out ObjectiveUI registeredUi) && registeredUi == this)
            objectiveUiById.Remove(objective.ObjectiveId);
    }

    private void ResolveProgressScreen()
    {
        if(progressScreenRect != null)
            return;

        GameObject progressScreenObject = GameObject.FindGameObjectWithTag("ProgressScreen");
        if(progressScreenObject == null)
            return;

        progressScreenRect = progressScreenObject.GetComponent<RectTransform>();
        if(progressScreenRect == null)
            return;

        rootCanvas = progressScreenRect.GetComponentInParent<Canvas>();
        uiCamera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? rootCanvas.worldCamera
            : null;
    }

    private void DrawDependencyLines()
    {
        ClearDependencyLines();

        if(objective == null || objective.Dependencies == null || objective.Dependencies.Count == 0)
            return;

        if(rectTransform == null)
            rectTransform = GetComponent<RectTransform>();

        ResolveProgressScreen();
        if(progressScreenRect == null || rectTransform == null)
            return;

        foreach(ProgressObjective dependency in objective.Dependencies){
            if(dependency == null || string.IsNullOrEmpty(dependency.ObjectiveId))
                continue;

            if(!objectiveUiById.TryGetValue(dependency.ObjectiveId, out ObjectiveUI dependencyUi))
                continue;
            if(dependencyUi == null || dependencyUi.rectTransform == null)
                continue;

            Vector2 fromPoint = GetCenterPointInProgressScreen(rectTransform);
            Vector2 toPoint = GetCenterPointInProgressScreen(dependencyUi.rectTransform);
            Color dependencyColor = dependencyUi.GetCurrentDisplayColor();

            CreateUiLine(fromPoint, toPoint, dependencyColor);
        }
    }

    private Vector2 GetCenterPointInProgressScreen(RectTransform targetRect)
    {
        Vector3 worldCenter = targetRect.TransformPoint(targetRect.rect.center);
        Vector2 screenCenter = RectTransformUtility.WorldToScreenPoint(uiCamera, worldCenter);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(progressScreenRect, screenCenter, uiCamera, out Vector2 localPoint);
        return localPoint;
    }

    private void CreateUiLine(Vector2 fromPoint, Vector2 toPoint, Color lineColor)
    {
        GameObject lineObject = new GameObject("DependencyLine", typeof(RectTransform), typeof(Image));
        lineObject.transform.SetParent(progressScreenRect, false);

        Image lineImage = lineObject.GetComponent<Image>();
        lineImage.color = lineColor;
        lineImage.raycastTarget = false;

        RectTransform lineRect = lineObject.GetComponent<RectTransform>();
        Vector2 delta = toPoint - fromPoint;
        float length = delta.magnitude;
        if(length <= 0.01f){
            Destroy(lineObject);
            return;
        }

        lineRect.anchorMin = new Vector2(0.5f, 0.5f);
        lineRect.anchorMax = new Vector2(0.5f, 0.5f);
        lineRect.pivot = new Vector2(0.5f, 0.5f);
        lineRect.anchoredPosition = (fromPoint + toPoint) * 0.5f;
        lineRect.sizeDelta = new Vector2(length, 3f);
        lineRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

        dependencyLineObjects.Add(lineObject);
    }

    private void ClearDependencyLines()
    {
        for(int i = 0; i < dependencyLineObjects.Count; i++){
            if(dependencyLineObjects[i] != null)
                Destroy(dependencyLineObjects[i]);
        }

        dependencyLineObjects.Clear();
    }

    private Color GetCurrentDisplayColor()
    {
        if(image == null || objective == null)
            return incompleteColor;

        return ProgressObjectiveManager.IsObjectiveCompleted(objective.ObjectiveId)
            ? completedColor
            : incompleteColor;
    }
}
