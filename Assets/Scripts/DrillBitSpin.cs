using UnityEngine;

/// <summary>
/// Spins the drill bit around its visible center and exposes its tip for contact detection.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
public class DrillBitSpin : MonoBehaviour
{
    private const float DefaultRotationSpeedDegreesPerSecond = 720f;

    [SerializeField] private Vector3 localSpinAxis = Vector3.up;
    [SerializeField] private Vector3 localDrillDirection = Vector3.down;
    [SerializeField, Min(0f)] private float rotationSpeedDegreesPerSecond = DefaultRotationSpeedDegreesPerSecond;

    private MeshFilter meshFilter;
    private Vector3 meshLocalCenter;
    private Vector3 normalizedLocalSpinAxis;
    private Vector3 normalizedLocalDrillDirection;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        if (meshFilter.sharedMesh == null)
        {
            Debug.LogError("DrillBitSpin requires a MeshFilter with a mesh assigned.", this);
            enabled = false;
            return;
        }

        if (localSpinAxis.sqrMagnitude <= Mathf.Epsilon || localDrillDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            Debug.LogError("DrillBitSpin requires non-zero local spin and drill directions.", this);
            enabled = false;
            return;
        }

        meshLocalCenter = meshFilter.sharedMesh.bounds.center;
        normalizedLocalSpinAxis = localSpinAxis.normalized;
        normalizedLocalDrillDirection = localDrillDirection.normalized;
    }

    private void Update()
    {
        Vector3 visibleMeshCenter = transform.TransformPoint(meshLocalCenter);
        Vector3 worldSpinAxis = transform.TransformDirection(normalizedLocalSpinAxis);
        transform.RotateAround(visibleMeshCenter, worldSpinAxis, rotationSpeedDegreesPerSecond * Time.deltaTime);
    }

    /// <summary>
    /// Returns the pointed end of the bit in world space, based on the imported mesh bounds.
    /// </summary>
    public Vector3 GetTipWorldPosition()
    {
        Bounds meshBounds = meshFilter.sharedMesh.bounds;
        Vector3 tipLocalPosition = meshBounds.center + normalizedLocalDrillDirection * GetBoundsExtentAlongDirection(meshBounds.extents, normalizedLocalDrillDirection);
        return transform.TransformPoint(tipLocalPosition);
    }

    /// <summary>
    /// Returns the current drill direction in world space.
    /// </summary>
    public Vector3 GetDrillDirectionWorld()
    {
        return transform.TransformDirection(normalizedLocalDrillDirection).normalized;
    }

    /// <summary>
    /// Returns an approximate world-space radius of the drill bit from its mesh bounds.
    /// </summary>
    public float GetDrillRadiusWorld()
    {
        Bounds meshBounds = meshFilter.sharedMesh.bounds;
        Vector3 axis = normalizedLocalDrillDirection;
        float radiusX = meshBounds.extents.x * Mathf.Sqrt(1f - axis.x * axis.x);
        float radiusY = meshBounds.extents.y * Mathf.Sqrt(1f - axis.y * axis.y);
        float radiusZ = meshBounds.extents.z * Mathf.Sqrt(1f - axis.z * axis.z);
        Vector3 scale = transform.lossyScale;
        float maximumScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        return Mathf.Max(radiusX, Mathf.Max(radiusY, radiusZ)) * maximumScale;
    }

    /// <summary>
    /// Returns the local center and radius used by the bit's contact trigger.
    /// </summary>
    public void GetLocalTipAndRadius(out Vector3 localTip, out float localRadius)
    {
        Bounds meshBounds = meshFilter.sharedMesh.bounds;
        localTip = meshBounds.center + normalizedLocalDrillDirection * GetBoundsExtentAlongDirection(meshBounds.extents, normalizedLocalDrillDirection);
        Vector3 axis = normalizedLocalDrillDirection;
        float radiusX = meshBounds.extents.x * Mathf.Sqrt(1f - axis.x * axis.x);
        float radiusY = meshBounds.extents.y * Mathf.Sqrt(1f - axis.y * axis.y);
        float radiusZ = meshBounds.extents.z * Mathf.Sqrt(1f - axis.z * axis.z);
        localRadius = Mathf.Max(radiusX, Mathf.Max(radiusY, radiusZ));
    }

    private static float GetBoundsExtentAlongDirection(Vector3 extents, Vector3 direction)
    {
        return Mathf.Abs(direction.x) * extents.x + Mathf.Abs(direction.y) * extents.y + Mathf.Abs(direction.z) * extents.z;
    }
}
