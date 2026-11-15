using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class BuildS17Assignment
{
    const string Root = "Assets/S17";
    const string GridPath = Root + "/T_S17_Grid.png";

    [MenuItem("S17/Build Texture Mapping Scenes")]
    public static void BuildAll()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(GridPath);
        if (texture == null) throw new System.InvalidOperationException("S17 grid texture is missing.");
        var importer = (TextureImporter)TextureImporter.GetAtPath(GridPath);
        if (importer != null)
        {
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        texture = AssetDatabase.LoadAssetAtPath<Texture2D>(GridPath);
        var customMesh = CreateAndSaveDiamond();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        customMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/S17_CustomMesh.asset");

        CreateMaterials(texture);
        BuildScene("Mat_S17_Texture", Root + "/S17_Texture_Start.unity", "S17_Texture_Start", false);
        BuildScene("Mat_S17_MyTexture_B2", Root + "/S17_Mission_B2.unity", "S17_Mission_B2", false);
        BuildScene("Mat_S17_MyTexture_Quarter", Root + "/S17_Mission_Quarter.unity", "S17_Mission_Quarter", false);
        var finalCamera = BuildScene("Mat_S17_MyTexture", Root + "/S17_Landscape.unity", "S17_Landscape", true);
        Capture(finalCamera, Root + "/S17_GameView.png");
        AssetDatabase.SaveAssets();
        Debug.Log("S17 texture assignment built: baseline, B2, quarter-image mission and final D3 scene.");
    }

    static Mesh CreateAndSaveDiamond()
    {
        const string path = Root + "/S17_CustomMesh.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        var m = new Mesh { name = "S17_CustomMesh_NoUV" };
        m.vertices = new[] {
            new Vector3(0,1,0), new Vector3(0,-1,0),
            new Vector3(-.72f,0,-.58f), new Vector3(.72f,0,-.58f),
            new Vector3(.72f,0,.58f), new Vector3(-.72f,0,.58f)
        };
        m.triangles = new[] { 0,2,3, 0,3,4, 0,4,5, 0,5,2, 1,3,2, 1,4,3, 1,5,4, 1,2,5 };
        // The class diamond has no meaningful UV layout; keep every vertex at (0,0).
        m.uv = new Vector2[m.vertexCount];
        m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void CreateMaterials(Texture2D texture)
    {
        MakeMaterial("Mat_S17_Texture", "CG/S17_Texture", texture);
        MakeMaterial("Mat_S17_MyTexture", "CG/S17_MyTexture", texture);
        MakeMaterial("Mat_S17_MyTexture_B2", "CG/S17_MyTexture_B2", texture);
        MakeMaterial("Mat_S17_MyTexture_Quarter", "CG/S17_MyTexture_Quarter", texture);
    }

    static Material MakeMaterial(string name, string shaderName, Texture2D texture)
    {
        var shader = Shader.Find(shaderName);
        if (shader == null) throw new System.InvalidOperationException(shaderName + " did not compile.");
        var path = Root + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        material.SetTexture("_BaseMap", texture);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Camera BuildScene(string materialName, string scenePath, string sceneName, bool captureReady)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/" + materialName + ".mat");
        if (material == null) throw new System.InvalidOperationException(materialName + " is missing.");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = sceneName;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.7f, .72f, .76f);
        RenderSettings.fog = false;
        var camera = CreateCamera();
        CreateLight();

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Quad";
        quad.transform.position = new Vector3(-3.15f, 0f, 0f);
        quad.transform.localScale = new Vector3(2.05f, 2.05f, 1f);
        quad.GetComponent<Renderer>().sharedMaterial = material;

        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "Sphere";
        sphere.transform.position = new Vector3(0f, 0f, 0f);
        sphere.transform.localScale = Vector3.one * 2.05f;
        sphere.transform.rotation = Quaternion.Euler(0f, -30f, 0f);
        sphere.GetComponent<Renderer>().sharedMaterial = material;

        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/S17_CustomMesh.asset");
        var own = new GameObject("Our custom diamond mesh");
        own.transform.position = new Vector3(3.15f, 0f, 0f);
        own.transform.localScale = Vector3.one * 1.05f;
        own.AddComponent<MeshFilter>().sharedMesh = mesh;
        own.AddComponent<MeshRenderer>().sharedMaterial = material;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
        if (captureReady) return camera;
        return camera;
    }

    static Camera CreateCamera()
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(0f, 0f, -12f);
        go.transform.rotation = Quaternion.identity;
        var camera = go.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 3.25f;
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 100f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.1f, .14f, .2f, 1f);
        camera.allowHDR = true;
        go.AddComponent<AudioListener>();
        go.AddComponent<UniversalAdditionalCameraData>();
        return camera;
    }

    static void CreateLight()
    {
        var go = new GameObject("Directional Light");
        go.transform.rotation = Quaternion.Euler(35f, -28f, 0f);
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
    }

    static void Capture(Camera camera, string path)
    {
        var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        var old = RenderTexture.active;
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        image.Apply();
        File.WriteAllBytes(path, image.EncodeToPNG());
        RenderTexture.active = old;
        camera.targetTexture = null;
        target.Release();
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(image);
        AssetDatabase.Refresh();
    }
}
