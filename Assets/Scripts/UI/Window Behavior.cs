using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class WindowBehavior : MonoBehaviour
{
    public bool isMoveable = true;
    public bool isResizable = true;
    public bool isClosable = true;

    private bool isDragging = false;
    private Vector2 originalMousePosition;
    private Vector2 originalWindowPosition;

    [SerializeField] GameObject draggableArea;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        //Check if the mouse has clicked on the window
        if (Input.GetMouseButtonDown(0) && isMoveable)
        {
            RectTransform dragRect = draggableArea.GetComponent<RectTransform>();
            Camera eventCamera = null;
            Canvas canvas = dragRect.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                eventCamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;

            if (RectTransformUtility.RectangleContainsScreenPoint(dragRect, Input.mousePosition, eventCamera) && IsTopMostWindowUnderPointer()){
                isDragging = true;
                //transform.position = new Vector2 (0,0+transform.GetComponent<RectTransform>().sizeDelta.y);
                originalMousePosition = Input.mousePosition;
                originalWindowPosition = transform.position;
            }
        }
        if(Input.GetMouseButtonUp(0) && isDragging)
            isDragging = false;

        if(isDragging){
            Vector2 mousePosition = Input.mousePosition;
            Vector2 windowPosition = originalWindowPosition;
            windowPosition += mousePosition - originalMousePosition;
            transform.position = windowPosition;
            Vector2 windowSize = transform.GetComponent<RectTransform>().sizeDelta;

            //Check if the window is out of bounds and normalize it
            windowPosition.x = Mathf.Clamp(windowPosition.x, 0, Screen.width-windowSize.x);
            windowPosition.y = Mathf.Clamp(windowPosition.y, windowSize.y, Screen.height);
            transform.position = windowPosition;
        }
    }

    private bool IsTopMostWindowUnderPointer()
    {
        if (EventSystem.current == null)
            return true;

        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };

        List<RaycastResult> raycastResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, raycastResults);

        for (int i = 0; i < raycastResults.Count; i++)
        {
            WindowBehavior topWindow = raycastResults[i].gameObject.GetComponentInParent<WindowBehavior>();
            if (topWindow != null)
                return topWindow == this;
        }

        return true;
    }
}
