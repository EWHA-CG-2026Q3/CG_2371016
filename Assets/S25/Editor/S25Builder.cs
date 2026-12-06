using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class S25Builder
{
    const string Root = "Assets/S25";
    const string ScenePath = Root + "/Scenes/S25_ReflectiveCourtyard.unity";
    const string PuddleTexturePath = Root + "/Textures/T_S25_Puddle.png";

    [MenuItem("S25/Build Assignment Scene")]
    public static void Build()
    {
        EnsureFolders();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        CreatePuddleTexture();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureDecalRenderer();
        Material ground = Lit("M_S25_Stone", new Color(0.105f, 0.145f, 0.17f), 0.12f, 0.38f);
        Material stone = Lit("M_S25_Pillar", new Color(0.32f, 0.36f, 0.37f), 0.18f, 0.32f);
        Material bronze = Lit("M_S25_Bronze", new Color(0.40f, 0.22f, 0.09f), 0.72f, 0.72f);
        Material gold = Lit("M_S25_WarmMetal", new Color(0.72f, 0.40f, 0.13f), 0.75f, 0.78f);
        Material cyan = Lit("M_S25_CyanGlass", new Color(0.06f, 0.28f, 0.35f), 0.68f, 0.9f);
        Material water = Lit("M_S25_ReflectiveWater", new Color(0.035f, 0.15f, 0.20f), 0.82f, 0.98f);
        SetFloatIfPresent(water, "_EnvironmentReflections", 1f);
        Material shieldMat = ShaderMaterial("M_S25_Shield", "CG/S25/Shield");
        SetColorIfPresent(shieldMat, "_BodyColor", new Color(0.08f, 0.52f, 0.78f, 1f));
        SetColorIfPresent(shieldMat, "_RimColor", new Color(0.36f, 0.91f, 1f, 1f));
        SetFloatIfPresent(shieldMat, "_Opacity", 0.34f);
        SetFloatIfPresent(shieldMat, "_RimPower", 2.7f);
        SetFloatIfPresent(shieldMat, "_RimStrength", 1.25f);
        Material puddleTint = ShaderMaterial("M_S25_PuddleTint", "CG/S25/PuddleTint");
        SetColorIfPresent(puddleTint, "_Color", new Color(0.10f, 0.42f, 0.52f, 0.34f));
        Material ringMat = ShaderMaterial("M_S25_Ripple", "CG/S25/Ripple");
        SetColorIfPresent(ringMat, "_Color", new Color(0.38f, 0.93f, 1f, 1f));
        Material decalMat = DecalMaterial();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.26f, 0.38f, 0.48f);
        RenderSettings.ambientEquatorColor = new Color(0.16f, 0.22f, 0.23f);
        RenderSettings.ambientGroundColor = new Color(0.055f, 0.073f, 0.08f);
        CreateCourtyard(ground, stone, bronze, gold, cyan, water, decalMat, puddleTint, shieldMat, ringMat);
        CreateLights();
        CreateReflectionProbe();
        CreateCamera();
        CreateInteraction(decalMat);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();

        try
        {
            BakeProbe();
        }
        catch (Exception e)
        {
            Debug.LogWarning("S25 scene was built, but the Reflection Probe bake did not finish. Use S25 > Bake Reflection Probe. " + e.Message);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
        Debug.Log("S25 courtyard, shield, ripples, puddle decals, and reflection probe are ready.");
    }

    [MenuItem("S25/Bake Reflection Probe")]
    public static void BakeProbe()
    {
        var probe = UnityEngine.Object.FindFirstObjectByType<ReflectionProbe>();
        if (probe == null)
        {
            Debug.LogError("Open S25_ReflectiveCourtyard.unity before baking its Reflection Probe.");
            return;
        }
        probe.mode = ReflectionProbeMode.Baked;
        probe.resolution = 256;
        string output = Root + "/ReflectionData/C_S25_CourtyardReflection.exr";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        bool success = Lightmapping.BakeReflectionProbe(probe, output);
        if (!success) throw new InvalidOperationException("Unity could not bake the S25 Reflection Probe.");
        AssetDatabase.ImportAsset(output, ImportAssetOptions.ForceSynchronousImport);
        EditorUtility.SetDirty(probe);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Baked S25 Reflection Probe: " + output);
    }

    static void EnsureFolders()
    {
        foreach (string folder in new[] { Root, Root + "/Editor", Root + "/Shaders", Root + "/Scripts",
                     Root + "/Materials", Root + "/Scenes", Root + "/Textures", Root + "/ReflectionData", Root + "/Screenshots" })
            Directory.CreateDirectory(folder);
    }

    static void ConfigureDecalRenderer()
    {
        const string rendererPath = "Assets/Settings/PC_Renderer.asset";
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
        if (renderer == null || renderer.rendererFeatures.Any(f => f is DecalRendererFeature)) return;
        var feature = ScriptableObject.CreateInstance<DecalRendererFeature>();
        feature.name = "S25_DecalRendererFeature";
        AssetDatabase.AddObjectToAsset(feature, renderer);
        renderer.rendererFeatures.Add(feature);
        long localId;
        string guid;
        if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out guid, out localId))
        {
            var serialized = new SerializedObject(renderer);
            SerializedProperty map = serialized.FindProperty("m_RendererFeatureMap");
            if (map != null)
            {
                int index = map.arraySize;
                map.arraySize = index + 1;
                map.GetArrayElementAtIndex(index).longValue = localId;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        renderer.SetDirty();
        EditorUtility.SetDirty(renderer);
        AssetDatabase.SaveAssets();
    }

    static void CreatePuddleTexture()
    {
        Directory.CreateDirectory(Root + "/Textures");
        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
        texture.name = "T_S25_Puddle";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + 0.5f) / size * 2f - 1f;
            float v = (y + 0.5f) / size * 2f - 1f;
            float a = Mathf.Atan2(v, u);
            float edge = 0.78f + 0.065f * Mathf.Sin(a * 3f + 0.4f) + 0.045f * Mathf.Sin(a * 7f - 0.7f);
            float radius = Mathf.Sqrt(u * u * 0.68f + v * v * 1.15f);
            float alpha = 1f - Mathf.SmoothStep(edge - 0.045f, edge + 0.02f, radius);
            float fleck = 0.90f + 0.10f * Mathf.Sin(u * 28f + v * 17f);
            texture.SetPixel(x, y, new Color(fleck, fleck, fleck, alpha));
        }
        texture.Apply();
        File.WriteAllBytes(PuddleTexturePath, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(PuddleTexturePath, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(PuddleTexturePath) as TextureImporter;
        if (importer != null)
        {
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
    }

    static void CreateCourtyard(Material ground, Material stone, Material bronze, Material gold,
        Material cyan, Material water, Material decal, Material puddleTint, Material shieldMaterial, Material rippleMaterial)
    {
        var floor = Cube("Courtyard stone ground", new Vector3(0, -0.22f, 0), new Vector3(19f, 0.42f, 19f), ground, true, false);
        Cube("Rear courtyard wall", new Vector3(0, 2.2f, 7.6f), new Vector3(18f, 4.8f, 0.45f), stone, true, false);
        for (int side = -1; side <= 1; side += 2)
        {
            Cube("Side parapet " + side, new Vector3(side * 8.8f, 0.9f, 0.5f), new Vector3(0.42f, 2.2f, 14f), stone, true, false);
            for (int i = 0; i < 3; i++)
            {
                float z = -2.7f + i * 3.8f;
                Cylinder("Courtyard pillar " + side + "-" + i, new Vector3(side * (4.8f + (i % 2) * 0.25f), 1.55f, z),
                    new Vector3(0.62f, 3.2f, 0.62f), stone, true);
                Cylinder("Pillar collar " + side + "-" + i, new Vector3(side * (4.8f + (i % 2) * 0.25f), 3.05f, z),
                    new Vector3(0.88f, 0.22f, 0.88f), gold, true);
            }
        }

        Cube("Brazier dais", new Vector3(0, 0.16f, 2.1f), new Vector3(3.6f, 0.4f, 3.0f), bronze, true, false);
        Cylinder("Brazier lower foot", new Vector3(0, 0.46f, 2.1f), new Vector3(1.55f, 0.42f, 1.55f), bronze, true);
        Cylinder("Brazier upper bowl", new Vector3(0, 0.78f, 2.1f), new Vector3(1.28f, 0.42f, 1.28f), gold, true);
        Cylinder("Brazier dark inset", new Vector3(0, 1.03f, 2.1f), new Vector3(0.94f, 0.10f, 0.94f), cyan, false);

        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI * 2f / 6f;
            Vector3 p = new Vector3(Mathf.Cos(a) * 1.0f, 1.12f, 2.1f + Mathf.Sin(a) * 1.0f);
            Sphere("Brazier rivet " + i, p, Vector3.one * 0.13f, gold, true, false);
        }

        Sphere("Animated flame core", new Vector3(0, 1.43f, 2.1f), new Vector3(0.55f, 0.88f, 0.55f),
            Emissive("M_S25_Flame", new Color(1f, 0.26f, 0.035f), new Color(4f, 0.55f, 0.035f)), false, false)
            .AddComponent<S25_FlameFlicker>();

        var shield = Sphere("Wave shield", new Vector3(0, 2.35f, 2.0f), Vector3.one * 3.15f, shieldMaterial, false, false);
        var shieldRipple = shield.AddComponent<S25_ShieldRipple>();
        shieldRipple.RippleMaterial = rippleMaterial;

        Puddle("Reflective puddle left", new Vector3(-2.65f, 0.012f, -2.7f), 2.15f, 0.95f, -15f, water, decal, puddleTint);
        Puddle("Reflective puddle center", new Vector3(0.15f, 0.013f, -2.45f), 2.3f, 0.73f, 7f, water, decal, puddleTint);
        Puddle("Reflective puddle right", new Vector3(2.65f, 0.012f, -3.3f), 2.0f, 0.90f, 18f, water, decal, puddleTint);

        for (int i = 0; i < 5; i++)
        {
            float x = -4f + i * 2f;
            var accent = Sphere("Back wall glass accent " + i, new Vector3(x, 3.8f, 7.28f),
                Vector3.one * (i == 2 ? 0.52f : 0.34f), i % 2 == 0 ? cyan : gold, true, false);
        }
    }

    static void Puddle(string name, Vector3 center, float radiusX, float radiusZ, float angle,
        Material water, Material decal, Material puddleTint)
    {
        var go = new GameObject(name);
        go.transform.position = center;
        go.transform.rotation = Quaternion.Euler(0, angle, 0);
        var filter = go.AddComponent<MeshFilter>();
        var renderer = go.AddComponent<MeshRenderer>();
        filter.sharedMesh = PuddleMesh(name + " mesh", radiusX, radiusZ, (uint)name.GetHashCode());
        renderer.sharedMaterial = water;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Simple;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = true;

        var projectorObject = new GameObject(name + " decal projector");
        projectorObject.transform.position = center + Vector3.up * 0.28f;
        projectorObject.transform.rotation = Quaternion.LookRotation(Vector3.down);
        var projector = projectorObject.AddComponent<DecalProjector>();
        projector.material = decal;
        projector.size = new Vector3(radiusX * 2.05f, radiusZ * 2.05f, 0.62f);
        projector.drawDistance = 60f;
        projector.fadeScale = 0.92f;
        projector.startAngleFade = 35f;
        projector.endAngleFade = 75f;

        var decalSurface = new GameObject(name + " decal splash");
        decalSurface.transform.position = center + Vector3.up * 0.018f;
        decalSurface.transform.rotation = go.transform.rotation;
        var decalMesh = decalSurface.AddComponent<MeshFilter>();
        var decalRenderer = decalSurface.AddComponent<MeshRenderer>();
        decalMesh.sharedMesh = PuddleMesh(name + " translucent decal surface", radiusX * 0.96f, radiusZ * 0.92f,
            (uint)(name.GetHashCode() ^ 0x2a63));
        decalRenderer.sharedMaterial = puddleTint;
        decalRenderer.shadowCastingMode = ShadowCastingMode.Off;
        decalRenderer.reflectionProbeUsage = ReflectionProbeUsage.Simple;
    }

    static Mesh PuddleMesh(string name, float radiusX, float radiusZ, uint seed)
    {
        int count = 72;
        var vertices = new Vector3[count + 1];
        var uv = new Vector2[count + 1];
        var triangles = new int[count * 3];
        vertices[0] = Vector3.zero;
        uv[0] = new Vector2(0.5f, 0.5f);
        for (int i = 0; i < count; i++)
        {
            float a = Mathf.PI * 2f * i / count;
            float wobble = 0.88f + 0.075f * Mathf.Sin(a * 3f + seed * 0.01f)
                + 0.045f * Mathf.Sin(a * 7f + seed * 0.023f);
            vertices[i + 1] = new Vector3(Mathf.Cos(a) * radiusX * wobble, 0f, Mathf.Sin(a) * radiusZ * wobble);
            uv[i + 1] = new Vector2(0.5f + vertices[i + 1].x / (radiusX * 2f),
                0.5f + vertices[i + 1].z / (radiusZ * 2f));
            int ti = i * 3;
            triangles[ti] = 0;
            triangles[ti + 1] = ((i + 1) % count) + 1;
            triangles[ti + 2] = i + 1;
        }
        var mesh = new Mesh { name = name };
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void CreateReflectionProbe()
    {
        var go = new GameObject("Baked Reflection Probe");
        go.transform.position = new Vector3(0f, 2.25f, 0.2f);
        var probe = go.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Baked;
        probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        probe.resolution = 256;
        probe.size = new Vector3(17.5f, 7.8f, 18f);
        probe.center = Vector3.zero;
        probe.boxProjection = true;
        probe.blendDistance = 1.2f;
        probe.intensity = 1.15f;
        probe.cullingMask = ~0;
        probe.nearClipPlane = 0.1f;
        probe.farClipPlane = 80f;
        probe.hdr = true;
        var data = new SerializedObject(go.GetComponent<ReflectionProbe>());
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CreateLights()
    {
        var key = new GameObject("Moonlit courtyard key");
        var directional = key.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(0.54f, 0.74f, 1f);
        directional.intensity = 0.82f;
        key.transform.rotation = Quaternion.Euler(36f, -24f, 0f);

        PointLight("Brazier warm light", new Vector3(0f, 1.7f, 2.1f), new Color(1f, 0.31f, 0.055f), 4.2f, 7.5f);
        PointLight("Water cyan bounce", new Vector3(-2.4f, 1.1f, -1.8f), new Color(0.10f, 0.56f, 0.78f), 2.2f, 6.5f);
        PointLight("Far side lantern", new Vector3(4.5f, 2.0f, 4.7f), new Color(1f, 0.60f, 0.24f), 1.8f, 5.5f);
    }

    static void CreateCamera()
    {
        var go = new GameObject("S25 Main Camera");
        var camera = go.AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.position = new Vector3(0.2f, 1.35f, -10.2f);
        camera.transform.LookAt(new Vector3(0f, 1.45f, 0.7f));
        camera.fieldOfView = 42f;
        camera.nearClipPlane = 0.08f;
        camera.farClipPlane = 80f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.018f, 0.035f, 0.065f);
        go.AddComponent<AudioListener>();
        camera.allowHDR = true;
    }

    static void CreateInteraction(Material decal)
    {
        var go = new GameObject("S25 Click and Drag Effects");
        var input = go.AddComponent<S25_ClickEffects>();
        var so = new SerializedObject(input);
        so.FindProperty("effectCamera").objectReferenceValue = Camera.main;
        so.FindProperty("shield").objectReferenceValue = UnityEngine.Object.FindFirstObjectByType<S25_ShieldRipple>();
        so.FindProperty("puddleDecalMaterial").objectReferenceValue = decal;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(input);
    }

    static void PointLight(string name, Vector3 position, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.Soft;
    }

    static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material, bool probeStatic, bool groundTag)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (probeStatic) MarkProbeStatic(go);
        
        return go;
    }

    static GameObject Cylinder(string name, Vector3 position, Vector3 scale, Material material, bool probeStatic)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (probeStatic) MarkProbeStatic(go);
        return go;
    }

    static GameObject Sphere(string name, Vector3 position, Vector3 scale, Material material, bool probeStatic, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!keepCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        if (probeStatic) MarkProbeStatic(go);
        return go;
    }

    static void MarkProbeStatic(GameObject go)
    {
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ReflectionProbeStatic);
    }

    static Material Lit(string name, Color color, float metallic, float smoothness)
    {
        string path = Root + "/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.name = name;
        SetColorIfPresent(material, "_BaseColor", color);
        SetColorIfPresent(material, "_Color", color);
        SetFloatIfPresent(material, "_Metallic", metallic);
        SetFloatIfPresent(material, "_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material Emissive(string name, Color color, Color emission)
    {
        Material m = Lit(name, color, 0f, 0.35f);
        m.EnableKeyword("_EMISSION");
        SetColorIfPresent(m, "_EmissionColor", emission);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material ShaderMaterial(string name, string shaderName)
    {
        string path = Root + "/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Shader not found: " + shaderName);
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.name = name;
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material DecalMaterial()
    {
        string path = Root + "/Materials/M_S25_PuddleDecal.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Decal.mat");
            if (source != null) material = new Material(source);
            else
            {
                Shader decal = Shader.Find("Universal Render Pipeline/Decal");
                if (decal == null) throw new InvalidOperationException("URP Decal shader is unavailable.");
                material = new Material(decal);
            }
            AssetDatabase.CreateAsset(material, path);
        }
        material.name = "M_S25_PuddleDecal";
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(PuddleTexturePath);
        if (texture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("Base_Map")) material.SetTexture("Base_Map", texture);
        }
        SetColorIfPresent(material, "_BaseColor", new Color(0.10f, 0.50f, 0.62f, 0.55f));
        SetColorIfPresent(material, "Color", new Color(0.10f, 0.50f, 0.62f, 0.55f));
        EditorUtility.SetDirty(material);
        return material;
    }

    static void SetColorIfPresent(Material m, string property, Color value)
    {
        if (m != null && m.HasProperty(property)) m.SetColor(property, value);
    }

    static void SetFloatIfPresent(Material m, string property, float value)
    {
        if (m != null && m.HasProperty(property)) m.SetFloat(property, value);
    }
}
