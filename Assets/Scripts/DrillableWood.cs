using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Creates a subdivided runtime wood mesh and cuts a persistent bore as a drill bit penetrates it.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(BoxCollider))]
public class DrillableWood : MonoBehaviour
{
    private const int TriangleSubdivisionSegments = 16;
    private const float MaximumBlockDepthFraction = 0.9f;
    private const float BoreWallTransitionFraction = 0.15f;

    private MeshFilter woodMeshFilter;
    private BoxCollider woodCollider;
    private Mesh runtimeMesh;
    private Vector3[] restVertices;
    private Vector3[] deformedVertices;
    private Bounds originalBounds;
    private bool hasBore;
    private int boreAxis;
    private float boreFaceCoordinate;
    private float boreDirectionSign;
    private Vector3 boreSurfacePointLocal;
    private Vector3 boreDirectionWorld;
    private float boreRadiusWorld;
    private float boreDepthLocal;

    private void Awake()
    {
        woodMeshFilter = GetComponent<MeshFilter>();
        woodCollider = GetComponent<BoxCollider>();

        Mesh sourceMesh = woodMeshFilter.sharedMesh;
        if (sourceMesh == null || !sourceMesh.isReadable)
        {
            Debug.LogError("DrillableWood requires a readable MeshFilter mesh. Enable Read/Write in the model import settings.", this);
            enabled = false;
            return;
        }

        originalBounds = sourceMesh.bounds;
        runtimeMesh = CreateSubdividedMesh(sourceMesh, TriangleSubdivisionSegments);
        woodMeshFilter.sharedMesh = runtimeMesh;
        woodCollider.center = originalBounds.center;
        woodCollider.size = originalBounds.size;
        restVertices = runtimeMesh.vertices;
        deformedVertices = new Vector3[restVertices.Length];
    }

    /// <summary>
    /// Applies persistent drilling deformation at the penetrated point on the wood surface.
    /// </summary>
    public void ApplyDrill(Vector3 tipWorldPosition, Vector3 drillDirectionWorld, float drillRadiusWorld)
    {
        if (runtimeMesh == null || drillDirectionWorld.sqrMagnitude <= Mathf.Epsilon || drillRadiusWorld <= 0f)
        {
            return;
        }

        Vector3 localDirection = transform.InverseTransformDirection(drillDirectionWorld).normalized;
        int entryAxis = GetDominantAxis(localDirection);
        float directionSign = Mathf.Sign(localDirection[entryAxis]);
        float faceCoordinate = directionSign < 0f ? GetAxisValue(originalBounds.max, entryAxis) : GetAxisValue(originalBounds.min, entryAxis);
        Vector3 tipLocalPosition = transform.InverseTransformPoint(tipWorldPosition);
        float penetrationDepth = (GetAxisValue(tipLocalPosition, entryAxis) - faceCoordinate) * directionSign;
        if (penetrationDepth <= 0f)
        {
            return;
        }

        float maximumDepth = GetAxisValue(originalBounds.size, entryAxis) * MaximumBlockDepthFraction;
        float clampedDepth = Mathf.Min(penetrationDepth, maximumDepth);
        if (!hasBore)
        {
            hasBore = true;
            boreAxis = entryAxis;
            boreFaceCoordinate = faceCoordinate;
            boreDirectionSign = directionSign;
            boreSurfacePointLocal = tipLocalPosition;
            SetAxisValue(ref boreSurfacePointLocal, boreAxis, boreFaceCoordinate);
            boreDirectionWorld = drillDirectionWorld.normalized;
            boreRadiusWorld = drillRadiusWorld;
            boreDepthLocal = clampedDepth;
        }
        else
        {
            boreDepthLocal = Mathf.Max(boreDepthLocal, clampedDepth);
        }

        UpdateBoreMesh();
    }

    private void UpdateBoreMesh()
    {
        Vector3 surfaceWorldPosition = transform.TransformPoint(boreSurfacePointLocal);
        float edgeTransitionWidth = boreRadiusWorld * BoreWallTransitionFraction;
        float surfaceTolerance = Mathf.Max(GetAxisValue(originalBounds.size, boreAxis) * 0.00001f, 0.0000001f);

        for (int i = 0; i < restVertices.Length; i++)
        {
            Vector3 vertex = restVertices[i];
            deformedVertices[i] = vertex;
            if (Mathf.Abs(GetAxisValue(vertex, boreAxis) - boreFaceCoordinate) > surfaceTolerance)
            {
                continue;
            }

            Vector3 vertexWorldPosition = transform.TransformPoint(vertex);
            Vector3 surfaceOffset = vertexWorldPosition - surfaceWorldPosition;
            surfaceOffset -= Vector3.Dot(surfaceOffset, boreDirectionWorld) * boreDirectionWorld;
            float distanceFromBoreCenter = surfaceOffset.magnitude;
            if (distanceFromBoreCenter >= boreRadiusWorld)
            {
                continue;
            }

            float wallWeight = edgeTransitionWidth <= 0f
                ? 1f
                : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((boreRadiusWorld - distanceFromBoreCenter) / edgeTransitionWidth));
            float targetAxisPosition = boreFaceCoordinate + boreDirectionSign * boreDepthLocal * wallWeight;
            SetAxisValue(ref deformedVertices[i], boreAxis, targetAxisPosition);
        }

        runtimeMesh.vertices = deformedVertices;
        runtimeMesh.RecalculateNormals();
        runtimeMesh.RecalculateBounds();
    }

    private void OnDestroy()
    {
        if (runtimeMesh != null)
        {
            Destroy(runtimeMesh);
        }
    }

    private static Mesh CreateSubdividedMesh(Mesh sourceMesh, int segments)
    {
        Vector3[] sourceVertices = sourceMesh.vertices;
        Vector2[] sourceUVs = sourceMesh.uv;
        int[] sourceTriangles = sourceMesh.triangles;
        List<Vector3> vertices = new List<Vector3>(sourceTriangles.Length * (segments + 1));
        List<Vector2> uvs = new List<Vector2>(sourceTriangles.Length * (segments + 1));
        List<int> triangles = new List<int>(sourceTriangles.Length * segments * segments);

        for (int triangleIndex = 0; triangleIndex < sourceTriangles.Length; triangleIndex += 3)
        {
            Vector3 first = sourceVertices[sourceTriangles[triangleIndex]];
            Vector3 second = sourceVertices[sourceTriangles[triangleIndex + 1]];
            Vector3 third = sourceVertices[sourceTriangles[triangleIndex + 2]];
            Vector2 firstUV = sourceUVs.Length > sourceTriangles[triangleIndex] ? sourceUVs[sourceTriangles[triangleIndex]] : Vector2.zero;
            Vector2 secondUV = sourceUVs.Length > sourceTriangles[triangleIndex + 1] ? sourceUVs[sourceTriangles[triangleIndex + 1]] : Vector2.zero;
            Vector2 thirdUV = sourceUVs.Length > sourceTriangles[triangleIndex + 2] ? sourceUVs[sourceTriangles[triangleIndex + 2]] : Vector2.zero;
            int[,] indexGrid = new int[segments + 1, segments + 1];

            for (int firstWeight = 0; firstWeight <= segments; firstWeight++)
            {
                for (int secondWeight = 0; secondWeight <= segments - firstWeight; secondWeight++)
                {
                    float firstRatio = (float)firstWeight / segments;
                    float secondRatio = (float)secondWeight / segments;
                    float thirdRatio = 1f - firstRatio - secondRatio;
                    indexGrid[firstWeight, secondWeight] = vertices.Count;
                    vertices.Add(first * thirdRatio + second * firstRatio + third * secondRatio);
                    uvs.Add(firstUV * thirdRatio + secondUV * firstRatio + thirdUV * secondRatio);
                }
            }

            for (int firstWeight = 0; firstWeight < segments; firstWeight++)
            {
                for (int secondWeight = 0; secondWeight < segments - firstWeight; secondWeight++)
                {
                    int firstIndex = indexGrid[firstWeight, secondWeight];
                    int secondIndex = indexGrid[firstWeight + 1, secondWeight];
                    int thirdIndex = indexGrid[firstWeight, secondWeight + 1];
                    triangles.Add(firstIndex);
                    triangles.Add(secondIndex);
                    triangles.Add(thirdIndex);

                    if (firstWeight + secondWeight >= segments - 1)
                    {
                        continue;
                    }

                    int fourthIndex = indexGrid[firstWeight + 1, secondWeight + 1];
                    triangles.Add(secondIndex);
                    triangles.Add(fourthIndex);
                    triangles.Add(thirdIndex);
                }
            }
        }

        Mesh subdividedMesh = new Mesh
        {
            name = sourceMesh.name + " (Drillable Runtime Mesh)"
        };
        subdividedMesh.SetVertices(vertices);
        subdividedMesh.SetUVs(0, uvs);
        subdividedMesh.SetTriangles(triangles, 0);
        subdividedMesh.RecalculateNormals();
        subdividedMesh.RecalculateBounds();
        return subdividedMesh;
    }

    private static int GetDominantAxis(Vector3 direction)
    {
        Vector3 absoluteDirection = new Vector3(Mathf.Abs(direction.x), Mathf.Abs(direction.y), Mathf.Abs(direction.z));
        if (absoluteDirection.x >= absoluteDirection.y && absoluteDirection.x >= absoluteDirection.z)
        {
            return 0;
        }

        return absoluteDirection.y >= absoluteDirection.z ? 1 : 2;
    }

    private static float GetAxisValue(Vector3 vector, int axis)
    {
        return axis == 0 ? vector.x : axis == 1 ? vector.y : vector.z;
    }

    private static void SetAxisValue(ref Vector3 vector, int axis, float value)
    {
        if (axis == 0)
        {
            vector.x = value;
        }
        else if (axis == 1)
        {
            vector.y = value;
        }
        else
        {
            vector.z = value;
        }
    }
}
