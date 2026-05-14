using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;


public class BuildingsCatalog : UIBehaviour
{
    [SerializeField] GameObject buildingCategoryPrefab;
    [SerializeField] GameObject buildingButtonPrefab;
    [SerializeField] BuildingCatalogData buildingCatalogData;
    [SerializeField] BuildingIconCatalogData buildingIconCatalogData;

    private Dictionary<string, List<Building>> buildingCategories = new Dictionary<string, List<Building>>();
    private int _catalogLayoutRefreshDepth;

    protected override void OnEnable()
    {
        base.OnEnable();
        // Start() may not have run yet on first enable; skip until categories exist.
        if (isActiveAndEnabled && transform.childCount > 0)
            StartCoroutine(DeferredCatalogLayoutRefresh());
    }

    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        if (isActiveAndEnabled && transform.childCount > 0 && _catalogLayoutRefreshDepth == 0)
            RefreshAllCategoryLayouts();
    }

    protected override void Start()
    {
        base.Start();
        //cycle through all building data to generate categories dictionary
        buildingCategories = buildingCatalogData.ToBuildingDictionary();
        //Cycle through all categories and instantiate a building category prefab for each
        foreach(var category in buildingCategories){
            
            GameObject categoryObject = Instantiate(buildingCategoryPrefab);
            //Get TextMeshProUGUI child and set text
            TextMeshProUGUI header = categoryObject.GetComponentInChildren<TextMeshProUGUI>();
            header.text = category.Key;
            //Get Panel child labeled 'Category'
            GameObject categoryPanel = categoryObject.transform.Find("Category").gameObject;
            categoryObject.transform.SetParent(transform, false);
            //Cycle through all buildings in the category and instantiate a building button prefab for each
            foreach(var building in category.Value){
                GameObject buttonObject = Instantiate(buildingButtonPrefab);
                TextMeshProUGUI buttonText = buttonObject.GetComponentInChildren<TextMeshProUGUI>();
                buttonText.text = building.buildingName;

                //Find button labeled 'Button' and add listener
                Button button = buttonObject.transform.Find("Button").GetComponent<Button>();
                button.GetComponent<BuildingButton>().buildingPrefab = building;

                buttonObject.transform.SetParent(categoryPanel.transform, false);
            }

            UpdateCategoryPreferredHeight(categoryObject, categoryPanel);
        }

        StartCoroutine(DeferredCatalogLayoutRefresh());
    }

    IEnumerator DeferredCatalogLayoutRefresh()
    {
        yield return null;
        RefreshAllCategoryLayouts();
        Canvas.ForceUpdateCanvases();
        yield return null;
        RefreshAllCategoryLayouts();
    }

    void RefreshAllCategoryLayouts()
    {
        _catalogLayoutRefreshDepth++;
        try
        {
            RectTransform catalogRt = transform as RectTransform;
            if (catalogRt != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(catalogRt);

            for (int i = 0; i < transform.childCount; i++)
            {
                Transform categoryRoot = transform.GetChild(i);
                Transform categoryPanelTf = categoryRoot.Find("Category");
                if (categoryPanelTf != null)
                    UpdateCategoryPreferredHeight(categoryRoot.gameObject, categoryPanelTf.gameObject);
            }

            if (catalogRt != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(catalogRt);
        }
        finally
        {
            _catalogLayoutRefreshDepth--;
        }
    }
    void OnBuildingButtonClick(Building building){
        GameObject buildModeSystem = GameObject.Find("Building Mode");
        buildModeSystem.GetComponent<BuildMode>().SetSelectedBuilding(building);
    }

    void UpdateCategoryPreferredHeight(GameObject categoryObject, GameObject categoryPanel)
    {
        RectTransform categoryRootRt = categoryObject.transform as RectTransform;
        if (categoryRootRt != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(categoryRootRt);

        LayoutElement layoutElement = categoryObject.GetComponent<LayoutElement>();
        if (layoutElement == null)
        {
            layoutElement = categoryObject.AddComponent<LayoutElement>();
        }

        float preferredHeight = 0f;
        int activeChildCount = 0;
        VerticalLayoutGroup rootLayoutGroup = categoryObject.GetComponent<VerticalLayoutGroup>();

        foreach (Transform child in categoryObject.transform)
        {
            if (!child.gameObject.activeSelf)
            {
                continue;
            }

            activeChildCount++;
            RectTransform childRect = child as RectTransform;
            if (childRect == null)
            {
                continue;
            }

            float childHeight;
            if (child.gameObject == categoryPanel)
            {
                childHeight = CalculateGridPreferredHeight(categoryPanel);
            }
            else
            {
                childHeight = LayoutUtility.GetPreferredHeight(childRect);
                if (childHeight <= 0f)
                {
                    childHeight = childRect.rect.height;
                }
            }

            preferredHeight += childHeight;
        }

        if (rootLayoutGroup != null)
        {
            preferredHeight += rootLayoutGroup.padding.top + rootLayoutGroup.padding.bottom;
            if (activeChildCount > 1)
            {
                preferredHeight += rootLayoutGroup.spacing * (activeChildCount - 1);
            }
        }

        layoutElement.preferredHeight = preferredHeight;
        layoutElement.flexibleHeight = 0f;

        RectTransform rootRect = categoryObject.transform as RectTransform;
        if (rootRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rootRect);
        }
    }

    float CalculateGridPreferredHeight(GameObject categoryPanel)
    {
        GridLayoutGroup grid = categoryPanel.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            RectTransform panelRect = categoryPanel.transform as RectTransform;
            return panelRect != null ? panelRect.rect.height : 0f;
        }

        int childCount = categoryPanel.transform.childCount;
        if (childCount == 0)
        {
            return grid.padding.top + grid.padding.bottom;
        }

        int columns = 1;
        int rows = 1;

        if (grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount)
        {
            columns = Mathf.Max(1, grid.constraintCount);
            rows = Mathf.CeilToInt(childCount / (float)columns);
        }
        else if (grid.constraint == GridLayoutGroup.Constraint.FixedRowCount)
        {
            rows = Mathf.Max(1, grid.constraintCount);
        }
        else
        {
            RectTransform panelRect = categoryPanel.transform as RectTransform;
            if (panelRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);
            float panelWidth = panelRect != null ? panelRect.rect.width : 0f;
            float fullCellWidth = grid.cellSize.x + grid.spacing.x;
            columns = fullCellWidth > 0f
                ? Mathf.Max(1, Mathf.FloorToInt((panelWidth - grid.padding.left - grid.padding.right + grid.spacing.x) / fullCellWidth))
                : 1;
            rows = Mathf.CeilToInt(childCount / (float)columns);
        }

        float contentHeight = rows * grid.cellSize.y;
        float spacingHeight = Mathf.Max(0, rows - 1) * grid.spacing.y;
        return grid.padding.top + grid.padding.bottom + contentHeight + spacingHeight;
    }
}
