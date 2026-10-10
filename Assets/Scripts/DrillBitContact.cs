using UnityEngine;

/// <summary>
/// Sends drill-bit contact to wood objects carrying the Wood tag.
/// </summary>
[RequireComponent(typeof(DrillBitSpin), typeof(SphereCollider), typeof(Rigidbody))]
public class DrillBitContact : MonoBehaviour
{
    private const string WoodTag = "Wood";
    private const float ContactRadiusPadding = 1.15f;

    private DrillBitSpin drillBit;
    private SphereCollider contactTrigger;
    private Rigidbody contactBody;

    private void Awake()
    {
        drillBit = GetComponent<DrillBitSpin>();
        contactTrigger = GetComponent<SphereCollider>();
        contactBody = GetComponent<Rigidbody>();

        contactTrigger.isTrigger = true;
        contactBody.isKinematic = true;
        contactBody.useGravity = false;
    }

    private void Start()
    {
        drillBit.GetLocalTipAndRadius(out Vector3 localTip, out float localRadius);
        contactTrigger.center = localTip;
        contactTrigger.radius = Mathf.Max(localRadius * ContactRadiusPadding, 0.00001f);
    }

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag(WoodTag))
        {
            return;
        }

        DrillableWood wood = other.GetComponent<DrillableWood>();
        if (wood == null)
        {
            return;
        }

        wood.ApplyDrill(
            drillBit.GetTipWorldPosition(),
            drillBit.GetDrillDirectionWorld(),
            drillBit.GetDrillRadiusWorld());
    }
}
