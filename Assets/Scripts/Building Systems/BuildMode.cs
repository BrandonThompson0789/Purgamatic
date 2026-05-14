using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

public class BuildMode : MonoBehaviour
{
    private const string GhostPreviewShaderName = "Purgamatic/Build Ghost Transparent";

    public static BuildMode Instance;

    [Tooltip("Building to place.")]
    public GameObject selectedPrefab;
    Building prefabBuilding;

    ToolTip buildFailureToolTip;
    Coroutine hideBuildFailureTooltipCoroutine;

    GameObject ghostInstance;
    Renderer ghostRenderer;

    Plane buildPlane;
    Camera cam;

    List<GameObject> gridCells = new List<GameObject>();


    void Awake(){
        Instance = this;
        buildFailureToolTip = FindObjectOfType<ToolTip>();
    }
    // Start is called before the first frame update
    void Start()
    {
        cam = Camera.main;

        buildPlane = new Plane(Vector3.up, Vector3.zero);

        RefreshSelectedBuilding();
    }

    // Update is called once per frame
    void LateUpdate()
    {
        if((ghostInstance==null) || (selectedPrefab==null))
            return;
        UpdateGhost();

        //Building checks placement requirements for itself
        bool canPlace = ghostInstance.GetComponent<Building>().checkPlacementRequirements();
        if(!canPlace){
            SetBuildingColor(ghostInstance, new Color(1, 0, 0, 0.35f));
        }
        else{
            SetBuildingColor(ghostInstance, new Color(0, 1, 0, 0.35f));
        }

        //Grid cells check placement requirements for themselves individually
        for(int i=0; i< gridCells.Count; i++){
            var cell = gridCells[i];
            if(!canPlace){
                bool canPlaceCell = ghostInstance.GetComponent<Building>().checkCellPlacementRequirements(i);
                if(!canPlaceCell){
                    SetBuildingColor(cell, new Color(1, 0, 0, 0.35f));
                }
                else{
                    SetBuildingColor(cell, new Color(0, 1, 0, 0.35f));
                }
            }else{
                SetBuildingColor(cell, new Color(0, 0, 0, 0f));
            }
        }


        if(Input.GetMouseButtonDown(0) )
            if(!(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
                if(build())
                    RefreshSelectedBuilding();

        //If player presses escape, cancel the build
        if(Input.GetKeyDown(KeyCode.Escape) && selectedPrefab != null){
            selectedPrefab = null;
            RefreshSelectedBuilding();
        }
    }

    public void SetSelectedBuilding(Building buildingPrefab){
        DemolishMode.Instance.disableDemolishMode();
        selectedPrefab = buildingPrefab?.gameObject;
        RefreshSelectedBuilding();
    }

    public void RefreshSelectedBuilding()
    {
        prefabBuilding = null;

        if (selectedPrefab != null)
        {
            prefabBuilding = selectedPrefab.GetComponent<Building>();
        }

        if (ghostInstance != null)
        {
            Destroy(ghostInstance);
            ghostInstance = null;
        }

        if(gridCells.Count > 0){
            foreach(var cell in gridCells){
                Destroy(cell);
            }
            gridCells.Clear();
        }

        CreateGhost();
        //SetBuildingColor(ghostInstance, new Color(0, 1, 0, 0.35f));
    }

    void CreateGhost(){
        if(selectedPrefab == null)
            return;

        ghostInstance = Instantiate(selectedPrefab);
        ghostInstance.transform.localScale *= 1.05f; //Make bigger
        ghostRenderer = ghostInstance.GetComponentInChildren<Renderer>();
        SetMaterial(ghostInstance, true);

        removeBuildingLogic(ghostInstance);

        //Create griddcellsize cubes for each cell
        foreach(var cell in ghostInstance.GetComponent<Building>().occupiedCellOffsets){
            GameObject gridCell = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gridCells.Add(gridCell);
            gridCell.transform.localScale = new Vector3(
                    GridManager.Instance.griddCellSize, 
                    0.1f, 
                    GridManager.Instance.griddCellSize
                );
            SetGridCellMaterial(gridCell);
        }
    }

    void SetMaterial(GameObject ghostInstance, bool overrideTransparency = false){
        foreach(var r in ghostInstance.GetComponentsInChildren<Renderer>()){
            Material[] sourceMaterials = r.sharedMaterials;
            Material[] ghostMaterials = new Material[sourceMaterials.Length];

            for(int i = 0; i < sourceMaterials.Length; i++){
                if(sourceMaterials[i] == null)
                    continue;

                Material sourceMaterial = sourceMaterials[i];
                var ghostMat = overrideTransparency ? CreateGhostMaterial(sourceMaterial) : new Material(sourceMaterial);
                if(ghostMat == null)
                    continue;

                ghostMaterials[i] = ghostMat;
            }

            r.sharedMaterials = ghostMaterials;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    void SetBuildingColor(GameObject Instance,Color color){
        if(Instance == null)
            return;

        foreach(var r in Instance.GetComponentsInChildren<Renderer>()){
            Material[] materials = r.materials;
            for(int i = 0; i < materials.Length; i++){
                SetMaterialColor(materials[i], color);
            }
        }
    }

    void SetGridCellMaterial(GameObject gridCell)
    {
        Renderer cellRenderer = gridCell.GetComponent<Renderer>();
        if(cellRenderer == null)
            return;

        Material material = CreateGhostMaterial(null);
        if(material == null)
            return;
        SetMaterialColor(material, new Color(0, 1, 0, 0.35f));

        cellRenderer.sharedMaterial = material;
        cellRenderer.shadowCastingMode = ShadowCastingMode.Off;
        cellRenderer.receiveShadows = false;
    }

    static Material CreateGhostMaterial(Material sourceMaterial)
    {
        Shader shader = Shader.Find(GhostPreviewShaderName);
        Material material = null;

        if(shader != null)
            material = new Material(shader);
        else if(sourceMaterial != null)
            material = new Material(sourceMaterial);
        else
        {
            Shader fallbackShader = Shader.Find("Sprites/Default");
            if(fallbackShader != null)
                material = new Material(fallbackShader);
        }

        if(material == null)
            return null;

        if(sourceMaterial != null && sourceMaterial.HasProperty("_MainTex") && material.HasProperty("_MainTex"))
            material.SetTexture("_MainTex", sourceMaterial.GetTexture("_MainTex"));

        MakeMaterialTransparent(material);
        return material;
    }

    static void MakeMaterialTransparent(Material mat) //LLM generated code
    {
        if(mat == null)
            return;

        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        // Standard shader (Built-in RP)
        if (mat.HasProperty("_Mode"))
        {
            // 3 = Transparent
            mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        // URP Lit/Unlit commonly uses these properties
        if (mat.HasProperty("_Surface"))
        {
            // 1 = Transparent
            mat.SetFloat("_Surface", 1f);

            // Some URP shaders expose blend mode; keep default if not present
            if (mat.HasProperty("_Blend"))
                mat.SetFloat("_Blend", 0f); // Alpha

            if (mat.HasProperty("_ZWrite"))
                mat.SetFloat("_ZWrite", 0f);

            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
    }

    static void SetMaterialColor(Material mat, Color color)
    {
        if(mat == null)
            return;

        if(mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);

        if(mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
    }

    void removeBuildingLogic(GameObject Instance){

        //Remove all Scripts except Building.cs
        foreach(var m in Instance.GetComponentsInChildren<MonoBehaviour>()){
            // Keep Building and all concrete BuildingRequirements subclasses.
            if(m is Building || m is BuildingRequirements)
                continue;

            Destroy(m);
        }
            
        //Remove All Colliders
        foreach(var c in Instance.GetComponentsInChildren<Collider>())
            Destroy(c);

    }

    void UpdateGhost(){
        if(ghostInstance == null)
            return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition); //Get ray from mouse position
        if(buildPlane.Raycast(ray, out float enter))
        {
            Vector3 pos = ray.GetPoint(enter);
            
            Vector3 centerOffset = new Vector3(prefabBuilding.centerOffset.x, 0f, prefabBuilding.centerOffset.y);
            Vector2Int gridPos = GridManager.Instance.WorldToGrid(pos - centerOffset);
            Vector3 worldPos = GridManager.Instance.GridToWorld(gridPos);
            ghostInstance.transform.position = worldPos + centerOffset + prefabBuilding.liftOffset*Vector3.up;
            
            //update grid cell positions and colors, each cell is offset by building occupiedCellOffsets
            Vector3 gridCellOffset=new Vector3(GridManager.Instance.griddCellSize/2f, 0f, GridManager.Instance.griddCellSize/2f);
            for(int i=0; i< gridCells.Count; i++){
                var cell = gridCells[i];
                Vector2Int cellPos = gridPos + prefabBuilding.occupiedCellOffsets[i];
                cell.transform.position = GridManager.Instance.GridToWorld(cellPos)+
                    (gridCellOffset*GridManager.Instance.griddCellSize) + 
                    prefabBuilding.liftOffset*Vector3.up;
            }
        }
    }

    bool build(){
        if(ghostInstance == null)
            return false;
        Building ghostBuilding = ghostInstance.GetComponent<Building>();
        if(!ghostBuilding.checkPlacementRequirements()){
            ShowBuildFailureTooltip(ghostBuilding);
            return false;
        }
        GameObject buildingInstance = Instantiate(selectedPrefab) as GameObject;
        buildingInstance.transform.position = ghostInstance.transform.position;
        buildingInstance.transform.rotation = ghostInstance.transform.rotation;
        Destroy(ghostInstance);
        ghostInstance = null;


        GridManager.Instance.addBuilding(ref buildingInstance);

        Building newBuilding = buildingInstance.GetComponent<Building>();
        Vector3 centerOffset = new Vector3(newBuilding.centerOffset.x, 0f, newBuilding.centerOffset.y);
        Vector2Int gridPos = GridManager.Instance.WorldToGrid(buildingInstance.transform.position - centerOffset);
        newBuilding.setGridPosition(gridPos);

        foreach(Building existingBuilding in FindObjectsOfType<Building>()){
            if(existingBuilding == null){
                continue;
            }
            existingBuilding.onGridUpdate(newBuilding);
        }
        Network.RefreshAllNetworks();

        foreach(var requirement in newBuilding.GetComponents<BuildingRequirements>()){
            requirement.onBuildingPlaced(newBuilding);
        }

        newBuilding.RemoveReplacedBuildingsAfterUpgradePlace();

        ProgressObjectiveManager.NotifyTrigger(ProgressObjective.TriggerType.OnBuildingPlaced, newBuilding);

        //is player pressing shift
        if(!(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
            selectedPrefab = null;
        return true;
    }

    void ShowBuildFailureTooltip(Building building)
    {
        if(buildFailureToolTip == null)
            buildFailureToolTip = FindObjectOfType<ToolTip>();
        if(buildFailureToolTip == null)
            return;

        if(hideBuildFailureTooltipCoroutine != null){
            StopCoroutine(hideBuildFailureTooltipCoroutine);
            hideBuildFailureTooltipCoroutine = null;
        }

        buildFailureToolTip.SetText(building.GetPlacementFailureSummary());
        buildFailureToolTip.show(true);
        hideBuildFailureTooltipCoroutine = StartCoroutine(HideBuildFailureTooltipAfterDelay(buildFailureToolTip));
    }

    IEnumerator HideBuildFailureTooltipAfterDelay(ToolTip tip)
    {
        yield return new WaitForSeconds(2f);
        if(tip != null)
            tip.show(false);
        hideBuildFailureTooltipCoroutine = null;
    }

}
