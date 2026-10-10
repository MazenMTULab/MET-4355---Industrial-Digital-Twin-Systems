using UnityEngine;

/// <summary>
/// Deforms a mesh into a traveling sine wave while preserving its original shape as the rest pose.
/// Attach this component to a GameObject that has a MeshFilter.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
public class MeshWaveDeformer : MonoBehaviour
{
    [SerializeField] private float amplitude = 0.5f;
    [SerializeField] private float frequency = 1.5f;
    [SerializeField] private float speed = 2f;

    private Mesh deformedMesh;
    private Vector3[] baseVertices;
    private Vector3[] deformedVertices;

    private void Start()
    {
        MeshFilter meshFilter = GetComponent<MeshFilter>();

        if (meshFilter.sharedMesh == null)
        {
            Debug.LogError("MeshWaveDeformer requires a MeshFilter with a mesh assigned.", this);
            enabled = false;
            return;
        }

        // Create a runtime copy so this deformation does not modify the source mesh asset.
        deformedMesh = Instantiate(meshFilter.sharedMesh);
        deformedMesh.name = meshFilter.sharedMesh.name + " (Deformed)";
        meshFilter.sharedMesh = deformedMesh;

        // Keep an unchanged rest pose; every frame is calculated from these vertices.
        baseVertices = deformedMesh.vertices;
        deformedVertices = new Vector3[baseVertices.Length];
    }

    private void Update()
    {
        if (deformedMesh == null)
        {
            return;
        }

        for (int i = 0; i < baseVertices.Length; i++)
        {
            Vector3 vertex = baseVertices[i];
            float wave = Mathf.Sin(Time.time * speed + vertex.x * frequency);
            vertex.y += wave * amplitude;
            deformedVertices[i] = vertex;
        }

        // Apply the changed vertices and refresh geometry data used by lighting and culling.
        deformedMesh.vertices = deformedVertices;
        deformedMesh.RecalculateNormals();
        deformedMesh.RecalculateBounds();
    }

    private void OnDestroy()
    {
        if (deformedMesh != null)
        {
            Destroy(deformedMesh);
        }
    }
}
