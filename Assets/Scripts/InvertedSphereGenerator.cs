using UnityEngine;

/// <summary>
/// Utility script that generates an inverted sphere mesh at runtime.
/// Attach this to an empty GameObject, and it will create a sphere
/// with normals pointing INWARD, suitable for rendering a 360° video
/// on the inside surface.
///
/// Alternatively, you can use a standard Unity Sphere with Cull Front
/// in the shader (which the InsideSphere shader already does).
/// This script is provided as an OPTION for cases where you want an
/// explicitly inverted mesh.
///
/// USAGE:
///   1. Create an Empty GameObject named "ArenaSphere"
///   2. Attach this script
///   3. Assign a material using the Custom/InsideSphere shader
///   4. Set radius to something large (e.g., 50)
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class InvertedSphereGenerator : MonoBehaviour
{
    [Header("Sphere Settings")]
    [Tooltip("Radius of the inverted sphere in meters")]
    [SerializeField] private float radius = 50f;

    [Tooltip("Number of horizontal segments (higher = smoother)")]
    [SerializeField] private int longitudeSegments = 64;

    [Tooltip("Number of vertical segments (higher = smoother)")]
    [SerializeField] private int latitudeSegments = 32;

    [Header("Material")]
    [Tooltip("Material to apply (should use Custom/InsideSphere shader)")]
    [SerializeField] private Material sphereMaterial;

    private void Awake()
    {
        GenerateInvertedSphere();
    }

    public void GenerateInvertedSphere()
    {
        MeshFilter meshFilter = GetComponent<MeshFilter>();
        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();

        Mesh mesh = new Mesh();
        mesh.name = "InvertedSphere";

        int vertCount = (longitudeSegments + 1) * (latitudeSegments + 1);
        Vector3[] vertices = new Vector3[vertCount];
        Vector3[] normals = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];

        int index = 0;
        for (int lat = 0; lat <= latitudeSegments; lat++)
        {
            float theta = lat * Mathf.PI / latitudeSegments;
            float sinTheta = Mathf.Sin(theta);
            float cosTheta = Mathf.Cos(theta);

            for (int lon = 0; lon <= longitudeSegments; lon++)
            {
                float phi = lon * 2f * Mathf.PI / longitudeSegments;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                float x = cosPhi * sinTheta;
                float y = cosTheta;
                float z = sinPhi * sinTheta;

                vertices[index] = new Vector3(x, y, z) * radius;

                // INVERT the normals — point them inward
                normals[index] = -new Vector3(x, y, z);

                // UVs — standard equirectangular mapping
                uvs[index] = new Vector2((float)lon / longitudeSegments,
                                          (float)lat / latitudeSegments);

                index++;
            }
        }

        // Generate triangles (reversed winding for inside-out rendering)
        int triCount = longitudeSegments * latitudeSegments * 6;
        int[] triangles = new int[triCount];
        int triIndex = 0;

        for (int lat = 0; lat < latitudeSegments; lat++)
        {
            for (int lon = 0; lon < longitudeSegments; lon++)
            {
                int current = lat * (longitudeSegments + 1) + lon;
                int next = current + longitudeSegments + 1;

                // Reversed winding order for inside-out
                triangles[triIndex++] = current;
                triangles[triIndex++] = current + 1;
                triangles[triIndex++] = next;

                triangles[triIndex++] = next;
                triangles[triIndex++] = current + 1;
                triangles[triIndex++] = next + 1;
            }
        }

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;

        meshFilter.mesh = mesh;

        if (sphereMaterial != null)
        {
            meshRenderer.material = sphereMaterial;
        }

        Debug.Log($"[InvertedSphereGenerator] Created inverted sphere: " +
                  $"radius={radius}, segments={longitudeSegments}x{latitudeSegments}, " +
                  $"verts={vertCount}, tris={triCount / 3}");
    }
}
