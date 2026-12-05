using UnityEngine;
[ExecuteAlways]
public class DrillTableHeightHandle : MonoBehaviour
{
    private const float MaximumHandleAngleDegrees = 1800f;
    private const float MaximumDrillSurfaceLocalZ = 11f;
    [SerializeField, Range(0f, MaximumHandleAngleDegrees)]
    private float handleAngleDegrees;
    [SerializeField]
    private Transform drillSurface;
    [SerializeField, HideInInspector]
    private Vector3 drillSurfaceRestLocalPosition;
    [SerializeField, HideInInspector]
    private bool hasDrillSurfaceRestPosition;
    private void OnEnable()
    {
    CacheDrillSurfaceRestPosition();
    ApplyHandleAngle();
    }
    private void Update()
    {
    ApplyHandleAngle();
    }
    private void OnValidate()
    {
        handleAngleDegrees = Mathf.Clamp(handleAngleDegrees, 0f, MaximumHandleAngleDegrees);
        CacheDrillSurfaceRestPosition();
        ApplyHandleAngle();
    }
    private void CacheDrillSurfaceRestPosition()
    {
    if (drillSurface == null || hasDrillSurfaceRestPosition)
    {
        return;
    }

    drillSurfaceRestLocalPosition = drillSurface.localPosition;
    hasDrillSurfaceRestPosition = true;
   }
   private void ApplyHandleAngle()
{
    if (drillSurface == null)
    {
        return;
    }

    CacheDrillSurfaceRestPosition();
    if (!hasDrillSurfaceRestPosition)
    {
        return;
    }

    transform.localRotation = Quaternion.AngleAxis(-handleAngleDegrees, Vector3.forward);

    float normalizedHandleAngle = handleAngleDegrees / MaximumHandleAngleDegrees;
    Vector3 surfacePosition = drillSurfaceRestLocalPosition;
    surfacePosition.z = Mathf.Lerp(
        drillSurfaceRestLocalPosition.z,
        MaximumDrillSurfaceLocalZ,
        normalizedHandleAngle);
    drillSurface.localPosition = surfacePosition;
}
}