using System.IO;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;

public static class BuildS23Assignment
{
    const string Root = "Assets/S23";
    const string ScenePath = Root + "/Scenes/S23_PavilionCanopy.unity";
    static Material wood, stone, ground, vine, leaf, canopy, toonRef, outlineRef, vertexRef;

    [MenuItem("S23/Build Assignment Scene")]
    public static void Build()
    {
        EnsureFolders();
        WriteTexture(Root + "/Textures/T_S23_Leaf.png", false);
        WriteTexture(Root + "/Textures/T_S23_Canopy.png", true);
        AssetDatabase.Refresh();
        ImportTexture(Root + "/Textures/T_S23_Leaf.png", true);
        ImportTexture(Root + "/Textures/T_S23_Canopy.png", false);

        var leafTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/T_S23_Leaf.png");
        var canopyTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/T_S23_Canopy.png");
        wood = Lit("M_S23_Wood", new Color(.40f, .22f, .105f), .05f, .48f);
        stone = Lit("M_S23_Stone", new Color(.30f, .38f, .37f), .12f, .32f);
        ground = Lit("M_S23_Ground", new Color(.18f, .29f, .22f), 0f, .2f);
        vine = Combined("M_S23_Vine", null, new Color(.17f, .31f, .13f), .014f, 0f);
        leaf = Combined("M_S23_Leaf", leafTexture, Color.white, .016f, .14f);
        canopy = Combined("M_S23_Canopy", canopyTexture, new Color(.74f, .88f, .76f), .02f, 0f);
        toonRef = Simple("M_S23_Toon_Reference", "CG/S23 Reference/Toon", new Color(.75f, .57f, .29f));
        outlineRef = Simple("M_S23_Outline_Reference", "CG/S23 Reference/Outline", Color.white);
        vertexRef = Simple("M_S23_VertexColor_Reference", "CG/S23 Reference/Vertex Color", Color.white);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.55f, .67f, .68f);
        RenderSettings.ambientEquatorColor = new Color(.39f, .45f, .37f);
        RenderSettings.ambientGroundColor = new Color(.20f, .24f, .19f);
        CreateEnvironment();
        var pavilion = new GameObject("Pavilion");
        CreatePavilion(pavilion.transform);
        CreateVines(pavilion.transform);
        CreateShaderExperiment();
        CreateLightingAndCamera();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddBuildScene(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("S23 scene built: spline-extruded vines, textured bilinear leaves, two-sided bilinear canopy, and a two-pass combined shader.");
    }

    [MenuItem("S23/Capture Pavilion Screenshot")]
    public static void CaptureScreenshot()
    {
        var camera = Object.FindFirstObjectByType<Camera>();
        if (!camera) { Debug.LogError("Open S23_PavilionCanopy before capturing."); return; }
        const int width = 1600, height = 1000;
        var oldTarget = camera.targetTexture;
        var oldActive = RenderTexture.active;
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        File.WriteAllBytes(Root + "/S23_Pavilion_Screenshot.png", image.EncodeToPNG());
        camera.targetTexture = oldTarget;
        RenderTexture.active = oldActive;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(image);
        AssetDatabase.ImportAsset(Root + "/S23_Pavilion_Screenshot.png");
        Debug.Log("Screenshot saved to Assets/S23/S23_Pavilion_Screenshot.png");
    }

    static void CreateEnvironment()
    {
        Cube("Garden ground", new Vector3(0, -.16f, 0), new Vector3(32, .25f, 32), ground, null);
        for (int i = 0; i < 6; i++)
            Cube("Approach stone " + (i + 1), new Vector3(0, .015f, -7.8f + i * .92f), new Vector3(1.45f, .09f, .70f), stone, null);
        for (int i = 0; i < 10; i++)
        {
            float a = i * Mathf.PI * 2f / 10f;
            var bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bush.name = "Garden shrub " + (i + 1);
            bush.transform.position = new Vector3(Mathf.Cos(a) * 7.4f, .45f, Mathf.Sin(a) * 7.4f);
            bush.transform.localScale = new Vector3(1.1f, .8f, 1.0f);
            bush.GetComponent<Renderer>().sharedMaterial = leaf;
            Object.DestroyImmediate(bush.GetComponent<Collider>());
        }
    }

    static void CreatePavilion(Transform root)
    {
        Cube("Raised timber deck", new Vector3(0, .36f, 0), new Vector3(7.2f, .42f, 7.2f), wood, root);
        Cube("Deck inset", new Vector3(0, .59f, 0), new Vector3(6.75f, .08f, 6.75f), stone, root);
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * 3.1f;
            float z = (i < 2 ? -1 : 1) * 3.1f;
            Cube("Timber column " + (i + 1), new Vector3(x, 2.25f, z), new Vector3(.34f, 3.32f, .34f), wood, root);
            Cube("Column foot " + (i + 1), new Vector3(x, .88f, z), new Vector3(.50f, .20f, .50f), stone, root);
            Cube("Column cap " + (i + 1), new Vector3(x, 3.91f, z), new Vector3(.54f, .22f, .54f), wood, root);
        }
        Cube("Front lintel", new Vector3(0, 3.87f, -3.1f), new Vector3(6.55f, .28f, .30f), wood, root);
        Cube("Back lintel", new Vector3(0, 3.87f, 3.1f), new Vector3(6.55f, .28f, .30f), wood, root);
        Cube("Left lintel", new Vector3(-3.1f, 3.87f, 0), new Vector3(.30f, .28f, 6.55f), wood, root);
        Cube("Right lintel", new Vector3(3.1f, 3.87f, 0), new Vector3(.30f, .28f, 6.55f), wood, root);
        Cube("Front fascia", new Vector3(0, 4.04f, -3.48f), new Vector3(7.25f, .18f, .20f), stone, root);
        Cube("Back fascia", new Vector3(0, 4.04f, 3.48f), new Vector3(7.25f, .18f, .20f), stone, root);
        Cube("Left fascia", new Vector3(-3.48f, 4.04f, 0), new Vector3(.20f, .18f, 7.0f), stone, root);
        Cube("Right fascia", new Vector3(3.48f, 4.04f, 0), new Vector3(.20f, .18f, 7.0f), stone, root);
        for (int i = -2; i <= 2; i++)
            Cube("Bench slat " + i, new Vector3(i * .72f, 1.02f, 1.85f), new Vector3(.62f, .12f, .58f), wood, root);

        Vector3 fl = new Vector3(-3.42f, 4.18f, -3.42f), fm = new Vector3(0, 4.38f, -3.42f), fr = new Vector3(3.42f, 4.18f, -3.42f);
        Vector3 lm = new Vector3(-3.42f, 4.38f, 0), peak = new Vector3(0, 5.18f, 0), rm = new Vector3(3.42f, 4.38f, 0);
        Vector3 bl = new Vector3(-3.42f, 4.18f, 3.42f), bm = new Vector3(0, 4.38f, 3.42f), br = new Vector3(3.42f, 4.18f, 3.42f);
        Patch("Canopy front left", fl, fm, lm, peak, canopy, root, 16, 12);
        Patch("Canopy front right", fm, fr, peak, rm, canopy, root, 16, 12);
        Patch("Canopy rear left", lm, peak, bl, bm, canopy, root, 16, 12);
        Patch("Canopy rear right", peak, rm, bm, br, canopy, root, 16, 12);
    }

    static void CreateVines(Transform root)
    {
        var vineA = MakeSpline("Vine A Spline", new Vector3[] {
            new Vector3(-3.02f,.72f,-3.08f), new Vector3(-3.23f,1.34f,-2.94f), new Vector3(-2.82f,2.02f,-3.08f),
            new Vector3(-3.24f,2.72f,-2.98f), new Vector3(-2.95f,3.46f,-3.08f), new Vector3(-2.60f,3.94f,-2.48f),
            new Vector3(-1.86f,4.17f,-1.78f), new Vector3(-1.02f,4.31f,-1.06f) }, root);
        var vineB = MakeSpline("Vine B Spline", new Vector3[] {
            new Vector3(3.06f,.72f,-3.02f), new Vector3(2.83f,1.38f,-3.18f), new Vector3(3.24f,2.06f,-2.96f),
            new Vector3(2.84f,2.78f,-3.12f), new Vector3(3.12f,3.48f,-2.98f), new Vector3(2.72f,4.02f,-2.34f),
            new Vector3(1.96f,4.37f,-1.64f), new Vector3(.92f,4.52f,-.92f) }, root);
        AddLeaves(vineA, 8, 0);
        AddLeaves(vineB, 8, 8);
        AddForegroundLeaves();
    }

    static void AddForegroundLeaves()
    {
        Vector3 camera = new Vector3(10.5f, 8.7f, -14.2f);
        for (int sideIndex = 0; sideIndex < 2; sideIndex++)
        {
            float x = sideIndex == 0 ? -3.15f : 3.15f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 center = new Vector3(x, 1.0f + i * .76f, -3.55f);
                Vector3 tangent = new Vector3((i % 2 == 0 ? -.20f : .20f), 1f, 0f).normalized;
                Vector3 viewDirection = (camera - center).normalized;
                Vector3 leafSide = Vector3.Cross(tangent, viewDirection).normalized;
                if ((i + sideIndex) % 2 == 1) leafSide = -leafSide;
                Vector3 longAxis = tangent * .88f;
                Vector3 shortAxis = leafSide * .34f;
                center += leafSide * .28f + viewDirection * .24f;
                int id = sideIndex * 4 + i + 1;
                Patch("Foreground Leaf " + id.ToString("00"), center - shortAxis - longAxis * .5f,
                    center + shortAxis - longAxis * .5f, center - shortAxis + longAxis * .5f,
                    center + shortAxis + longAxis * .5f, leaf, null, 8, 12);
            }
        }
    }

    static SplineContainer MakeSpline(string name, Vector3[] points, Transform parent)
    {
        var containerObject = new GameObject(name);
        containerObject.transform.SetParent(parent, true);
        var container = containerObject.AddComponent<SplineContainer>();
        var knots = new float3[points.Length];
        for (int i = 0; i < points.Length; i++) knots[i] = new float3(points[i].x, points[i].y, points[i].z);
        container.Spline = new Spline(knots, TangentMode.AutoSmooth);
        var extrudeObject = new GameObject("Spline Extrude");
        extrudeObject.transform.SetParent(containerObject.transform, false);
        var extrusion = extrudeObject.AddComponent<SplineExtrude>();
        extrusion.Container = container;
        extrusion.Radius = .075f;
        extrusion.Sides = 8;
        extrusion.SegmentsPerUnit = 7f;
        extrusion.Capped = true;
        extrusion.Rebuild();
        extrudeObject.GetComponent<MeshRenderer>().sharedMaterial = vine;
        return container;
    }

    static void AddLeaves(SplineContainer spline, int count, int indexOffset)
    {
        for (int i = 0; i < count; i++)
        {
            float t = .13f + i * (.73f / Mathf.Max(1, count - 1));
            spline.Evaluate(t, out float3 p, out float3 tangentValue, out float3 upValue);
            Vector3 center = new Vector3(p.x, p.y, p.z);
            Vector3 tangent = new Vector3(tangentValue.x, tangentValue.y, tangentValue.z).normalized;
            Vector3 up = new Vector3(upValue.x, upValue.y, upValue.z).normalized;
            Vector3 viewDirection = (new Vector3(10.5f, 8.7f, -14.2f) - center).normalized;
            Vector3 side = Vector3.Cross(tangent, viewDirection).normalized;
            if (side.sqrMagnitude < .01f) side = Vector3.right;
            if ((i + indexOffset) % 2 == 1) side = -side;
            Vector3 longAxis = (tangent * .72f + up * .18f).normalized * 1.05f;
            Vector3 shortAxis = side * .70f;
            center += side * .14f + up * .06f + viewDirection * .38f;
            Patch("Leaf " + (indexOffset + i + 1).ToString("00"), center - shortAxis - longAxis * .5f,
                center + shortAxis - longAxis * .5f, center - shortAxis + longAxis * .5f,
                center + shortAxis + longAxis * .5f, leaf, null, 8, 12);
        }
    }

    static S23_BilinearPatch Patch(string name, Vector3 p00, Vector3 p10, Vector3 p01, Vector3 p11, Material material, Transform parent, int u, int v)
    {
        var go = new GameObject(name);
        if (parent) go.transform.SetParent(parent, true);
        Transform points = new GameObject("Corners").transform;
        points.SetParent(go.transform, true);
        var c00 = Corner("Corner00", p00, points); var c10 = Corner("Corner10", p10, points);
        var c01 = Corner("Corner01", p01, points); var c11 = Corner("Corner11", p11, points);
        var patch = go.AddComponent<S23_BilinearPatch>();
        patch.corner00 = c00; patch.corner10 = c10; patch.corner01 = c01; patch.corner11 = c11;
        patch.uSegments = u; patch.vSegments = v;
        string meshPath = Root + "/GeneratedMeshes/" + name.Replace(' ', '_') + ".asset";
        patch.generatedMesh = MeshAsset(meshPath, name + " Bilinear Mesh");
        patch.Rebuild();
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        EditorUtility.SetDirty(patch);
        EditorUtility.SetDirty(patch.generatedMesh);
        return patch;
    }

    static Transform Corner(string name, Vector3 position, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.position = position;
        return go.transform;
    }

    static void CreateShaderExperiment()
    {
        var stand = Cube("Shader test pedestal", new Vector3(4.7f, .30f, -3.65f), new Vector3(2.75f, .42f, 1.15f), stone, null);
        var stacked = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        stacked.name = "Stacked material slots - toon, outline, vertex color";
        stacked.transform.position = new Vector3(4.15f, 1.05f, -3.65f);
        stacked.transform.localScale = Vector3.one * .82f;
        var filter = stacked.GetComponent<MeshFilter>();
        var mesh = Object.Instantiate(filter.sharedMesh);
        var indices = mesh.GetIndices(0);
        mesh.subMeshCount = 3;
        for (int i = 0; i < 3; i++) mesh.SetIndices(indices, MeshTopology.Triangles, i, false);
        var colors = new Color[mesh.vertexCount];
        for (int i = 0; i < colors.Length; i++) colors[i] = Color.Lerp(new Color(.92f,.45f,.20f), new Color(.30f,.72f,.40f), Mathf.InverseLerp(-.5f,.5f,mesh.vertices[i].y));
        mesh.colors = colors;
        filter.sharedMesh = MeshAssetFrom(mesh, Root + "/GeneratedMeshes/ShaderStackExperiment.asset");
        stacked.GetComponent<MeshRenderer>().sharedMaterials = new[] { toonRef, outlineRef, vertexRef };
        Object.DestroyImmediate(stacked.GetComponent<Collider>());

        var combined = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        combined.name = "Combined shader - 2 passes, 1 material";
        combined.transform.position = new Vector3(5.25f, 1.05f, -3.65f);
        combined.transform.localScale = Vector3.one * .82f;
        combined.GetComponent<Renderer>().sharedMaterial = Combined("M_S23_Combined_Demo", null, Color.white, .025f, 0f);
        Object.DestroyImmediate(combined.GetComponent<Collider>());
        stand.name = "Three-material vs. two-pass shader test";
    }

    static void CreateLightingAndCamera()
    {
        var lightObject = new GameObject("S23 Warm daylight");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional; light.color = new Color(1f,.83f,.63f); light.intensity = 1.3f;
        light.shadows = LightShadows.Soft; lightObject.transform.rotation = Quaternion.Euler(48f,-35f,0f);
        var cameraObject = new GameObject("S23 Pavilion Camera");
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.60f,.75f,.73f);
        camera.fieldOfView = 38f; camera.nearClipPlane = .1f; camera.farClipPlane = 100f;
        cameraObject.transform.position = new Vector3(10.5f, 8.7f, -14.2f);
        cameraObject.transform.LookAt(new Vector3(.15f, 2.35f, 0f));
    }

    static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (parent) go.transform.SetParent(parent, true);
        go.transform.position = position; go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Material Lit(string name, Color color, float metallic, float smoothness)
    {
        var mat = MaterialAsset(name, "Universal Render Pipeline/Lit");
        SetColor(mat, "_BaseColor", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat); return mat;
    }

    static Material Simple(string name, string shader, Color color)
    {
        var mat = MaterialAsset(name, shader);
        SetColor(mat, "_BaseColor", color); SetColor(mat, "_OutlineColor", new Color(.025f,.045f,.03f));
        if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", .025f);
        if (mat.HasProperty("_ToonSteps")) mat.SetFloat("_ToonSteps", 4f);
        EditorUtility.SetDirty(mat); return mat;
    }

    static Material Combined(string name, Texture texture, Color color, float outlineWidth, float cutoff)
    {
        var mat = MaterialAsset(name, "CG/S23/Combined Toon Outline Vertex Color");
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
        SetColor(mat, "_BaseColor", color); SetColor(mat, "_OutlineColor", new Color(.025f,.065f,.04f));
        if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);
        if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", cutoff);
        if (mat.HasProperty("_ToonSteps")) mat.SetFloat("_ToonSteps", 4f);
        EditorUtility.SetDirty(mat); return mat;
    }

    static void SetColor(Material mat, string property, Color value)
    {
        if (mat.HasProperty(property)) mat.SetColor(property, value); else mat.color = value;
    }

    static Material MaterialAsset(string name, string shaderName)
    {
        string path = Root + "/Materials/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        var shader = Shader.Find(shaderName);
        if (!shader) throw new System.Exception("Shader not found: " + shaderName);
        mat = new Material(shader) { name = name };
        AssetDatabase.CreateAsset(mat, path); return mat;
    }

    static Mesh MeshAsset(string path, string name)
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh) return mesh;
        mesh = new Mesh { name = name };
        AssetDatabase.CreateAsset(mesh, path); return mesh;
    }

    static Mesh MeshAssetFrom(Mesh mesh, string path)
    {
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old) { EditorUtility.CopySerialized(mesh, old); Object.DestroyImmediate(mesh); return old; }
        AssetDatabase.CreateAsset(mesh, path); return mesh;
    }

    static void AddBuildScene(string path)
    {
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var item in list) if (item.path == path) return;
        list.Add(new EditorBuildSettingsScene(path, true)); EditorBuildSettings.scenes = list.ToArray();
    }

    static void EnsureFolders()
    {
        string[] dirs = { Root, Root+"/Editor", Root+"/Scripts", Root+"/Shaders", Root+"/Materials", Root+"/Textures", Root+"/Scenes", Root+"/GeneratedMeshes" };
        foreach (var dir in dirs) if (!AssetDatabase.IsValidFolder(dir))
        {
            int slash = dir.LastIndexOf('/');
            AssetDatabase.CreateFolder(dir.Substring(0, slash), dir.Substring(slash + 1));
        }
    }

    static void ImportTexture(string path, bool alpha)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) return;
        importer.alphaIsTransparency = alpha; importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear; importer.SaveAndReimport();
    }

    static void WriteTexture(string path, bool fabric)
    {
        const int size = 512;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float u = (float)x / (size - 1), v = (float)y / (size - 1);
            Color c; float a = 1f;
            if (fabric)
            {
                float weave = .94f + .06f * Mathf.Sin(u * 420f) * Mathf.Sin(v * 420f);
                float seam = Mathf.Abs(Mathf.Repeat(u * 4f, 1f) - .5f) < .012f ? .78f : 1f;
                c = Color.Lerp(new Color(.15f,.34f,.28f), new Color(.34f,.57f,.42f), .5f + .5f*Mathf.Sin(u*18f + Mathf.Sin(v*9f)));
                c *= weave * seam;
            }
            else
            {
                float px = (u - .5f) * 2f;
                float halfWidth = .84f * Mathf.Sin(Mathf.PI * v);
                float edge = halfWidth - Mathf.Abs(px);
                a = Mathf.SmoothStep(0f, .035f, edge);
                float mottling = .94f + .06f * Mathf.Sin(41f*u + 17f*v) * Mathf.Sin(23f*v);
                c = Color.Lerp(new Color(.16f,.34f,.10f), new Color(.39f,.61f,.20f), Mathf.Clamp01(.32f + .62f*v)) * mottling;
                float vein = Mathf.Abs(u - .5f);
                for (int k = 1; k <= 6; k++)
                {
                    float sy = k / 7f, ey = Mathf.Min(.96f, sy + .12f);
                    float w = .84f * Mathf.Sin(Mathf.PI * ey);
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        float ex = .5f + sign * .48f * w;
                        vein = Mathf.Min(vein, DistanceToSegment(new Vector2(u,v), new Vector2(.5f,sy), new Vector2(ex,ey)) * .52f);
                    }
                }
                if (vein < .008f) c = Color.Lerp(new Color(.74f,.66f,.34f), c, Mathf.Clamp01(vein / .008f));
            }
            pixels[y * size + x] = new Color(c.r, c.g, c.b, a);
        }
        tex.SetPixels32(pixels); tex.Apply(false, false);
        File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
    }

    static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 d = b - a; float denom = Mathf.Max(.000001f, Vector2.Dot(d,d));
        float t = Mathf.Clamp01(Vector2.Dot(p-a,d)/denom); return Vector2.Distance(p,a+d*t);
    }
}
