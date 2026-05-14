using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class MainCamera : MonoBehaviour
{

    public Transform parent;

    [Header("Camera")]
    public float distance = 10f;
    public float rotationSpeed = 3f;
    public float zoomSpeed = 2.5f;
    public float minDistance = 5f;
    public float maxDistance = 40f;
    public float minVerticalAngle = 15f;
    public float maxVerticalAngle = 80f;

    [Header("Movement")]
    public float moveSpeed = 10f;

    float yaw;
    float pitch;
    bool isRotating;

    Vector2 originalCursorPosition;

    // Start is called before the first frame update
    void Start()
    {
        //Get initial rotation offset
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x;
    }

    // Update is called once per frame
    void Update()
    {
        //Check that cursor is within game window
        if(!(Input.mousePosition.x < 0 || Input.mousePosition.x > Screen.width || Input.mousePosition.y < 0 || Input.mousePosition.y > Screen.height)){
            //Check that cursor is not over an UI elements
            if(!(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())){
                HandleRotation();
                HandleZoom();
            }
        }
        HandleMovement();
        UpdateCameraPosition();
    }

    void HandleRotation(){
        //Process input
        if (Input.GetMouseButtonDown(1)){ //Right mouse button down
            if(!isRotating)
                //Make sure pointer is not over an UI elements
                if(!(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())){
                    isRotating = true;
                    Cursor.lockState = CursorLockMode.Locked;
                }
            
        }else if(Input.GetMouseButtonUp(1)){ //Right mouse button up
            isRotating = false;
            Cursor.lockState = CursorLockMode.None;
        }

        //Process rotation
        if(isRotating && Input.GetMouseButton(1)){
            yaw += Input.GetAxis("Mouse X") * rotationSpeed * 100f * Time.deltaTime;
            pitch -= Input.GetAxis("Mouse Y") * rotationSpeed * 100f * Time.deltaTime;

            //Limit vertical angle
            pitch = Mathf.Clamp(pitch, minVerticalAngle, maxVerticalAngle);            
        }
    }

    void HandleZoom(){
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if(scroll != 0){
            distance -= scroll * zoomSpeed;
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
        }
    }

    void HandleMovement(){

        float horizontal = Input.GetAxis("Horizontal"); // A/D
        float vertical = Input.GetAxis("Vertical");   // W/S

        if (horizontal == 0 && vertical == 0) return; //No movement

        //Relative movement
        Vector3 forward = transform.forward;
        Vector3 right = transform.right;

        //Remove vertical component -- only move in horizontal plane
        forward.y = 0;
        right.y = 0;

        //Normalize the vectors -- for consistent speed
        forward.Normalize();
        right.Normalize();

        Vector3 move = (forward * vertical + right * horizontal) * moveSpeed * Time.deltaTime;

        parent.position += move;
    }

    void UpdateCameraPosition(){ //needed LLM assistance on this one
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 offset = rotation * new Vector3(0, 0, -distance);
        transform.position = parent.position + offset;
        transform.LookAt(parent);
    }
}
