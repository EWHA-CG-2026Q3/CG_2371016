using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class S23_BilinearPatch : MonoBehaviour
{
    public Transform corner00;
    public Transform corner10;
    public Transform corner01;
    public Transform corner11;
    [Range(1, 40)] public int uSegments = 12;
    [Range(1, 40)] public int vSegments = 12;
    public Mesh generatedMesh;

    void OnEnable()
    {
        if (HasCorners()) Rebuild();
    }

    void OnValidate()
    {
        if (HasCorners()) Rebuild();
    }

    bool HasCorners() => corner00 && corner10 && corner01 && corner11;

    public void Rebuild()
    {
        if (!HasCorners()) return;

        var filter = GetComponent<MeshFilter>();
        if (!generatedMesh)
        {
            generatedMesh = new Mesh { name = name + " Bilinear Mesh" };
        }

        int uCount = Mathf.Max(1, uSegments) + 1;
        int vCount = Mathf.Max(1, vSegments) + 1;
        var vertices = new Vector3[uCount * vCount];
        var uv = new Vector2[vertices.Length];
        var colors = new Color[vertices.Length];

        Vector3 p00 = corner00.position;
        Vector3 p10 = corner10.position;
        Vector3 p01 = corner01.position;
        Vector3 p11 = corner11.position;
        for (int j = 0; j < vCount; j++)
        {
            float v = (float)j / Mathf.Max(1, vSegments);
            for (int i = 0; i < uCount; i++)
            {
                float u = (float)i / Mathf.Max(1, uSegments);
                int index = j * uCount + i;
                Vector3 worldPos =
                    (1f - u) * (1f - v) * p00 +
                    u * (1f - v) * p10 +
                    (1f - u) * v * p01 +
                    u * v * p11;
                vertices[index] = transform.InverseTransformPoint(worldPos);
                uv[index] = new Vector2(u, v);
                colors[index] = Color.white;
            }
        }

        var triangles = new int[Mathf.Max(1, uSegments) * Mathf.Max(1, vSegments) * 6];
        int t = 0;
        for (int j = 0; j < vSegments; j++)
        {
            for (int i = 0; i < uSegments; i++)
            {
                int a = j * uCount + i;
                int b = a + 1;
                int c = a + uCount;
                int d = c + 1;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
            }
        }

        generatedMesh.Clear();
        generatedMesh.indexFormat = vertices.Length > 65535
            ? UnityEngine.Rendering.IndexFormat.UInt32
            : UnityEngine.Rendering.IndexFormat.UInt16;
        generatedMesh.vertices = vertices;
        generatedMesh.uv = uv;
        generatedMesh.colors = colors;
        generatedMesh.triangles = triangles;
        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateBounds();
        filter.sharedMesh = generatedMesh;
    }
}
