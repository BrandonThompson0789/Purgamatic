using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class BaseNPC : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 1f; //units per second
    public float stopDistance = 0.1f;
    public float gravity = -20f;

    [Header("Grounding")]
    public LayerMask walkableMask = ~0;
    public float groundSnapDistance = 2f;

    [Header("Animation")]
    public Animator animator;

    private CharacterController controller;
    private Vector3 velocity;
    private Vector3 currentTarget;
    private bool hasTarget;
    public bool isCarrying;
    private float horizontalSpeed;
    public bool HasTarget => hasTarget;

    private static readonly int AnimSpeed = Animator.StringToHash("Speed");
    // Must match the Animator Controller parameter name exactly.
    private static readonly int AnimIsCarrying = Animator.StringToHash("isCarrying");

    void Start(){
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
    }

    void Update(){
        TickMovement();
        UpdateAnimator();
    }

    public void MoveTo(Vector3 targetPosition){
        currentTarget = targetPosition;
        hasTarget = true;
    }

    public void SetCarrying(bool carrying){
        isCarrying = carrying;
    }

    private void TickMovement(){
        if (controller == null || !controller.enabled || !controller.gameObject.activeInHierarchy)
            return;

        Vector3 horizontalMove = Vector3.zero;

        if (hasTarget){
            Vector3 toTarget = currentTarget - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude <= stopDistance){
                hasTarget = false;
            }else{
                Vector3 moveDir = toTarget.normalized;
                horizontalMove = moveDir * moveSpeed;
                transform.forward = moveDir;
            }
        }

        // Move in XZ first.
        controller.Move(horizontalMove * Time.deltaTime);
        horizontalSpeed = horizontalMove.magnitude;

        // Grounding + gravity for platform/void worlds.
        if (TryGetGroundPoint(out RaycastHit hit) && velocity.y <= 0f){
            float feetToCenter = controller.height * 0.5f - controller.center.y;
            float targetY = hit.point.y + feetToCenter;
            Vector3 snapPos = transform.position;
            snapPos.y = targetY;
            transform.position = snapPos;

            // Keep a small downward bias so controller stays grounded.
            velocity.y = -2f;
        }else{
            velocity.y += gravity * Time.deltaTime;
        }

        controller.Move(Vector3.up * velocity.y * Time.deltaTime);
    }

    private bool TryGetGroundPoint(out RaycastHit hit){
        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
        return Physics.Raycast(rayOrigin, Vector3.down, out hit, groundSnapDistance, walkableMask);
    }

    private void UpdateAnimator(){
        if (animator == null)
            return;

        animator.SetFloat(AnimSpeed, horizontalSpeed);
        animator.SetBool(AnimIsCarrying, isCarrying);
    }
}
