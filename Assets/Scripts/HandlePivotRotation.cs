using UnityEngine;

/// <summary>
/// Moves a handle assembly clockwise around a pivot to an Inspector-selected Z angle.
/// </summary>
public class HandlePivotRotation : MonoBehaviour
{
    private const float MaximumRotationDegrees = 20f;
    private const float RotationDegreesPerSecond = 30f;
    private const float MaximumLinkedYDisplacement = -0.0041f;

    [SerializeField] private Transform rotationPivot;
    [SerializeField] private Transform linkedVerticalPart;
    [SerializeField, Range(0f, MaximumRotationDegrees)]
    private float rotationAngleZ = MaximumRotationDegrees;

    private Vector3 rotationPivotLocalCenter;
    private Vector3 initialPositionInPivotSpace;
    private Quaternion initialRotationInPivotSpace;
    private Vector3 initialLinkedPartLocalPosition;
    private float currentRotationAngleZ;

    private void Awake()
    {
        if (rotationPivot == null)
        {
            Debug.LogError("HandlePivotRotation requires a rotation pivot Transform.", this);
            enabled = false;
            return;
        }

        MeshFilter pivotMeshFilter = rotationPivot.GetComponent<MeshFilter>();
        if (pivotMeshFilter == null || pivotMeshFilter.sharedMesh == null)
        {
            Debug.LogError("HandlePivotRotation requires the pivot to have a MeshFilter with a mesh assigned.", this);
            enabled = false;
            return;
        }

        if (linkedVerticalPart == null)
        {
            Debug.LogError("HandlePivotRotation requires a linked vertical Transform.", this);
            enabled = false;
            return;
        }

        rotationPivotLocalCenter = pivotMeshFilter.sharedMesh.bounds.center;
        Vector3 pivotWorldCenter = rotationPivot.TransformPoint(rotationPivotLocalCenter);
        initialPositionInPivotSpace = Quaternion.Inverse(rotationPivot.rotation) * (transform.position - pivotWorldCenter);
        initialRotationInPivotSpace = Quaternion.Inverse(rotationPivot.rotation) * transform.rotation;
        initialLinkedPartLocalPosition = linkedVerticalPart.localPosition;
        currentRotationAngleZ = 0f;
    }

    private void LateUpdate()
    {
        if (rotationPivot == null || linkedVerticalPart == null)
        {
            return;
        }

        currentRotationAngleZ = Mathf.MoveTowards(
            currentRotationAngleZ,
            rotationAngleZ,
            RotationDegreesPerSecond * Time.deltaTime);

        Vector3 pivotWorldCenter = rotationPivot.TransformPoint(rotationPivotLocalCenter);
        Quaternion zAxisRotation = Quaternion.AngleAxis(-currentRotationAngleZ, Vector3.forward);
        transform.position = pivotWorldCenter + rotationPivot.rotation * zAxisRotation * initialPositionInPivotSpace;
        transform.rotation = rotationPivot.rotation * zAxisRotation * initialRotationInPivotSpace;

        float normalizedRotation = Mathf.Clamp01(currentRotationAngleZ / MaximumRotationDegrees);
        Vector3 linkedPartPosition = initialLinkedPartLocalPosition;
        linkedPartPosition.y += MaximumLinkedYDisplacement * normalizedRotation;
        linkedVerticalPart.localPosition = linkedPartPosition;
    }
}
