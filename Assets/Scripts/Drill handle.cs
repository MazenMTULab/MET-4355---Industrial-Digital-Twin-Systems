using UnityEngine;
[ExecuteAlways]
public class DrillHandle : MonoBehaviour
{
    [SerializeField, Range(0f, 360f)] 
    private float rotationAngle;
    [SerializeField]
    private Vector3 starttingLocalEulerAngles= new Vector3(90f,0f,0f);
    private void Update()
    {
        ApplyRotation();
    }
    private void OnValidate(){
        rotationAngle = Mathf.Clamp(rotationAngle, 0f, 360f);
        ApplyRotation();
    }
    private void ApplyRotation()
    {
        Quaternion startRotation = Quaternion.Euler(starttingLocalEulerAngles);
        Quaternion zAxisRotation = Quaternion.AngleAxis(rotationAngle, Vector3.forward);
        transform.localRotation = startRotation * zAxisRotation;
    }
}
