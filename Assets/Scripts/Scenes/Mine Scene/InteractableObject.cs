using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Physics-based drag via a picture-in-picture viewport ray. Multiple instances can live in the same source scene.
/// </summary>
public class InteractableObject : MonoBehaviour
{
    [Tooltip("If set, input rays come from this PiP only; otherwise uses PictureInPictureUI.Instance.")]
    [SerializeField] private PictureInPictureUI pipSource;

    [SerializeField, FormerlySerializedAs("pickaxeCollider")]
    private Collider interactionCollider;

    [SerializeField, FormerlySerializedAs("pickaxeRigidbody")]
    private Rigidbody targetRigidbody;

    [SerializeField] private LayerMask raycastLayers = ~0;
    [Header("Drag Plane")]
    [Tooltip("Transform used as the plane anchor. Dragging will stay on this plane.")]
    [SerializeField] private Transform dragPlaneTransform;
    [Tooltip("Plane normal in dragPlaneTransform local space.")]
    [SerializeField] private Vector3 dragPlaneNormalLocal = Vector3.up;
    [Header("Mouse Joint Feel")]
    [SerializeField] private float positionSpring = 120f;
    [SerializeField] private float positionDamping = 25f;
    [SerializeField] private float maxPullForce = 500f;
    [Header("Upright Behavior")]
    [SerializeField] private Vector3 localUpAxis = Vector3.up;
    [SerializeField] private float uprightSpring = 40f;
    [SerializeField] private float uprightDamping = 6f;
    [SerializeField] private float maxUprightTorque = 150f;

    private PictureInPictureUI Pip => pipSource != null ? pipSource : PictureInPictureUI.Instance;

    private bool isDragging;
    private Plane dragPlane;
    /// <summary>Desired world-space center of mass so the grabbed surface point follows the cursor on the drag plane.</summary>
    private Vector3 targetPosition;
    /// <summary>From COM to the clicked point, in rigidbody local space (rotates correctly with the body).</summary>
    private Vector3 grabOffsetLocalFromCom;
    private float grabbedDistanceFromCamera;
    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private bool hasWarnedMissingDragPlane;

    private void Awake()
    {
        initialPosition = transform.position;
        initialRotation = transform.rotation;

        if (interactionCollider == null)
            interactionCollider = GetComponentInChildren<Collider>();
        if (targetRigidbody == null)
            targetRigidbody = GetComponent<Rigidbody>();
    }

    public void ResetToInitialTransform()
    {
        transform.SetPositionAndRotation(initialPosition, initialRotation);
        if (targetRigidbody != null)
        {
            targetRigidbody.velocity = Vector3.zero;
            targetRigidbody.angularVelocity = Vector3.zero;
        }
    }

    /// <summary>Obsolete name for UnityEvents / legacy callers.</summary>
    public void resetPickaxePosition() => ResetToInitialTransform();

    public void SetDragPlaneTransform(Transform planeTransform)
    {
        dragPlaneTransform = planeTransform;
        hasWarnedMissingDragPlane = false;
    }

    /// <summary>Sets upright joint strength. Use zeros to disable upright torque (e.g. shop choice pickups).</summary>
    public void ConfigureUprightStabilization(float spring, float damping, float maxTorque)
    {
        uprightSpring = spring;
        uprightDamping = damping;
        maxUprightTorque = maxTorque;
    }

    private void Update()
    {
        PictureInPictureUI pip = Pip;
        if (pip == null)
            return;

        Vector2 mousePosition = Input.mousePosition;

        if (Input.GetMouseButtonDown(0))
            TryStartDrag(pip, mousePosition);

        if (isDragging)
        {
            if (Input.GetMouseButton(0))
                ContinueDrag(pip, mousePosition);
            else
                isDragging = false;
        }
    }

    private void FixedUpdate()
    {
        if (!isDragging || targetRigidbody == null)
            return;

        ApplyDragForces();
        ApplyUprightTorque();
    }

    private void TryStartDrag(PictureInPictureUI pip, Vector2 mousePosition)
    {
        if (!pip.TryGetWorldRay(mousePosition, out Ray ray))
            return;

        if (interactionCollider == null)
            return;

        int effectiveRaycastMask = raycastLayers.value & pip.GetSourceCameraCullingMask();
        if (!Physics.Raycast(ray, out RaycastHit hit, 200f, effectiveRaycastMask, QueryTriggerInteraction.Ignore))
            return;
        if (!hit.collider.transform.IsChildOf(transform))
            return;

        if (targetRigidbody == null)
            return;

        if (!TryBuildConfiguredDragPlane(out dragPlane))
            return;

        isDragging = true;
        grabbedDistanceFromCamera = hit.distance;

        Vector3 com = targetRigidbody.worldCenterOfMass;
        grabOffsetLocalFromCom = targetRigidbody.transform.InverseTransformVector(hit.point - com);

        SetTargetComFromPlaneHit(ray);
    }

    private void ContinueDrag(PictureInPictureUI pip, Vector2 mousePosition)
    {
        if (!pip.TryGetWorldRay(mousePosition, out Ray ray))
            return;

        SetTargetComFromPlaneHit(ray);
    }

    private void SetTargetComFromPlaneHit(Ray ray)
    {
        if (!dragPlane.Raycast(ray, out float enter))
            enter = grabbedDistanceFromCamera;

        Vector3 pointOnPlane = ray.GetPoint(enter);
        Vector3 grabPointOffsetWorld = targetRigidbody.transform.TransformVector(grabOffsetLocalFromCom);
        targetPosition = pointOnPlane - grabPointOffsetWorld;
    }

    private bool TryBuildConfiguredDragPlane(out Plane plane)
    {
        plane = default;
        if (dragPlaneTransform == null)
        {
            if (!hasWarnedMissingDragPlane)
            {
                Debug.LogWarning("InteractableObject requires Drag Plane Transform to be assigned.", this);
                hasWarnedMissingDragPlane = true;
            }
            return false;
        }

        Vector3 normal = dragPlaneTransform.TransformDirection(dragPlaneNormalLocal);
        if (normal.sqrMagnitude < 0.0001f)
            normal = dragPlaneTransform.up;

        plane = new Plane(normal.normalized, dragPlaneTransform.position);
        return true;
    }

    private void ApplyDragForces()
    {
        Vector3 toTarget = targetPosition - targetRigidbody.worldCenterOfMass;
        Vector3 force = (toTarget * positionSpring) - (targetRigidbody.velocity * positionDamping);

        if (force.sqrMagnitude > maxPullForce * maxPullForce)
            force = force.normalized * maxPullForce;

        targetRigidbody.AddForce(force, ForceMode.Force);
    }

    private void ApplyUprightTorque()
    {
        Vector3 currentUp = transform.TransformDirection(localUpAxis.normalized);
        Vector3 desiredUp = Vector3.up;

        Vector3 axis = Vector3.Cross(currentUp, desiredUp);
        float sinAngle = axis.magnitude;
        if (sinAngle < 0.0001f)
            return;

        axis /= sinAngle;
        float angle = Mathf.Asin(Mathf.Clamp(sinAngle, -1f, 1f));

        Vector3 springTorque = axis * (angle * uprightSpring);
        Vector3 dampingTorque = -targetRigidbody.angularVelocity * uprightDamping;
        Vector3 totalTorque = springTorque + dampingTorque;

        if (totalTorque.sqrMagnitude > maxUprightTorque * maxUprightTorque)
            totalTorque = totalTorque.normalized * maxUprightTorque;

        targetRigidbody.AddTorque(totalTorque, ForceMode.Force);
    }
}
