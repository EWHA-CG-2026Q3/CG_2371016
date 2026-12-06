using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public sealed class S25_ShieldRipple : MonoBehaviour
{
    [SerializeField] Material rippleMaterial;
    [SerializeField, Min(16)] int segments = 96;
    [SerializeField, Min(0.1f)] float duration = 1.45f;
    [SerializeField, Range(0.3f, 1.5f)] float maximumAngle = 1.22f;
    [SerializeField, Range(0.008f, 0.06f)] float bandWidth = 0.028f;

    public Material RippleMaterial { get => rippleMaterial; set => rippleMaterial = value; }
    public int Segments => segments;
    public float Duration => duration;
    public float MaximumAngle => maximumAngle;
    public float BandWidth => bandWidth;
    public float SurfaceRadius => GetComponent<SphereCollider>().radius;

    public void AddRipple(Vector3 worldPoint)
    {
        Vector3 direction = transform.InverseTransformPoint(worldPoint).normalized;
        var ring = new GameObject("Impact Ripple");
        ring.transform.SetParent(transform, false);
        ring.AddComponent<S25_SphericalRippleBand>().Initialize(direction, this);
    }
}

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class S25_SphericalRippleBand : MonoBehaviour
{
    S25_ShieldRipple owner;
    Vector3 centerDirection;
    Vector3 tangent;
    Vector3 bitangent;
    Mesh mesh;
    MaterialPropertyBlock block;
    float age;
    int segments;
    float duration;
    float maximumAngle;
    float bandWidth;
    float surfaceRadius;

    public void Initialize(Vector3 direction, S25_ShieldRipple source)
    {
        owner = source;
        centerDirection = direction.normalized;
        segments = source.Segments;
        duration = source.Duration;
        maximumAngle = source.MaximumAngle;
        bandWidth = source.BandWidth;
        surfaceRadius = source.SurfaceRadius * 1.006f;

        Vector3 reference = Mathf.Abs(Vector3.Dot(centerDirection, Vector3.up)) > 0.92f
            ? Vector3.forward : Vector3.up;
        tangent = Vector3.Cross(reference, centerDirection).normalized;
        bitangent = Vector3.Cross(centerDirection, tangent).normalized;

        mesh = new Mesh { name = "S25 spherical impact ring" };
        mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = GetComponent<MeshRenderer>();
        renderer.sharedMaterial = source.RippleMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        block = new MaterialPropertyBlock();
        RebuildMesh(0.02f);
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / duration);
        float eased = 1f - Mathf.Pow(1f - t, 1.8f);
        RebuildMesh(Mathf.Lerp(0.03f, maximumAngle, eased));
        float alpha = Mathf.Pow(1f - t, 1.15f);
        block.SetFloat("_TintAlpha", alpha);
        GetComponent<MeshRenderer>().SetPropertyBlock(block);
        if (age >= duration) Destroy(gameObject);
    }

    void RebuildMesh(float centerAngle)
    {
        int count = segments;
        var vertices = new Vector3[count * 2];
        var normals = new Vector3[count * 2];
        var colors = new Color[count * 2];
        var triangles = new int[count * 6];
        float inner = Mathf.Max(0.005f, centerAngle - bandWidth * 0.5f);
        float outer = centerAngle + bandWidth * 0.5f;

        for (int i = 0; i < count; i++)
        {
            float a = (i / (float)count) * Mathf.PI * 2f;
            Vector3 around = tangent * Mathf.Cos(a) + bitangent * Mathf.Sin(a);
            Vector3 inDirection = (centerDirection * Mathf.Cos(inner) + around * Mathf.Sin(inner)).normalized;
            Vector3 outDirection = (centerDirection * Mathf.Cos(outer) + around * Mathf.Sin(outer)).normalized;
            int k = i * 2;
            vertices[k] = inDirection * surfaceRadius;
            vertices[k + 1] = outDirection * surfaceRadius;
            normals[k] = inDirection;
            normals[k + 1] = outDirection;
            colors[k] = Color.white;
            colors[k + 1] = Color.white;

            int next = ((i + 1) % count) * 2;
            int ti = i * 6;
            triangles[ti] = k;
            triangles[ti + 1] = next;
            triangles[ti + 2] = k + 1;
            triangles[ti + 3] = k + 1;
            triangles[ti + 4] = next;
            triangles[ti + 5] = next + 1;
        }

        mesh.Clear();
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
    }

    void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }
}
