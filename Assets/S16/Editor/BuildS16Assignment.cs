using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class BuildS16Assignment
{
    const string Root = "Assets/S16";
    const string CoalPath = "Assets/ThirdParty/S13_Pavilion/Mat_S13_Coal.mat";
    const string MaterialPath = Root + "/Mat_S16_MyCoal.mat";
    const string ScenePath = Root + "/S16_Landscape.unity";
    const string ScreenshotPath = Root + "/S16_GameView.png";

    [MenuItem("S16/Build Charcoal Material Assignment")]
    public static void Build()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/S16_MyCoal.shader");
        var coal = AssetDatabase.LoadAssetAtPath<Material>(CoalPath);
        if (shader == null) throw new System.InvalidOperationException("S16_MyCoal shader did not import.");
        if (coal == null) throw new System.InvalidOperationException("Mat_S13_Coal was not found in the project.");

        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "Mat_S16_MyCoal" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        material.shader = shader;
        material.SetColor("_BaseColor", new Color(0.035f, 0.075f, 0.16f, 1f));
        material.SetColor("_EmissionColor", new Color(0.06f, 0.38f, 0.88f, 1f));
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.55f, .58f, .64f);
        RenderSettings.fog = false;
        var camera = CreateCamera(new Color(.055f, .075f, .115f, 1f), 3.0f);
        CreateLight();

        var targetCoal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        targetCoal.name = "Target charcoal - Mat_S13_Coal";
        targetCoal.transform.position = new Vector3(-3.45f, 0f, 0f);
        targetCoal.transform.localScale = Vector3.one * 1.75f;
        targetCoal.GetComponent<Renderer>().sharedMaterial = coal;

        var shaderSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shaderSphere.name = "Our shader sphere - Mat_S16_MyCoal";
        shaderSphere.transform.position = new Vector3(-1.05f, 0f, 0f);
        shaderSphere.transform.localScale = Vector3.one * 1.75f;
        shaderSphere.GetComponent<Renderer>().sharedMaterial = material;

        var diamond = CreateDiamondMesh("S16_CustomDiamond");
        var diamondObject = CreateMeshObject("Our custom diamond mesh", diamond, material,
            new Vector3(1.55f, 0f, 0f), Vector3.one * 1.2f);
        diamondObject.transform.rotation = Quaternion.Euler(0f, -18f, 0f);
        var prism = CreatePrismMesh("S16_CustomPrism");
        var prismObject = CreateMeshObject("Our custom prism mesh", prism, material,
            new Vector3(4.05f, 0f, 0f), Vector3.one * 1.2f);
        prismObject.transform.rotation = Quaternion.Euler(-12f, 22f, 0f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Capture(camera, ScreenshotPath);
        Debug.Log("S16 charcoal assignment built: target coal, shader sphere and two custom meshes.");
    }

    static Camera CreateCamera(Color background, float size)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(0f, 0f, -12f);
        go.transform.rotation = Quaternion.identity;
        var camera = go.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = size;
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 100f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = background;
        camera.allowHDR = true;
        go.AddComponent<AudioListener>();
        go.AddComponent<UniversalAdditionalCameraData>();
        return camera;
    }

    static void CreateLight()
    {
        var go = new GameObject("Directional Light");
        go.transform.rotation = Quaternion.Euler(38f, -28f, 0f);
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
    }

    static GameObject CreateMeshObject(string name, Mesh mesh, Material material, Vector3 position, Vector3 scale)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    static Mesh CreateDiamondMesh(string name)
    {
        var m = new Mesh { name = name };
        m.vertices = new[] {
            new Vector3(0, 1, 0), new Vector3(0, -1, 0),
            new Vector3(-.72f, 0, -.58f), new Vector3(.72f, 0, -.58f),
            new Vector3(.72f, 0, .58f), new Vector3(-.72f, 0, .58f)
        };
        m.triangles = new[] {
            0,2,3, 0,3,4, 0,4,5, 0,5,2,
            1,3,2, 1,4,3, 1,5,4, 1,2,5
        };
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static Mesh CreatePrismMesh(string name)
    {
        var m = new Mesh { name = name };
        m.vertices = new[] {
            new Vector3(-.72f,-.7f,-.65f), new Vector3(.72f,-.7f,-.65f), new Vector3(0f,.75f,-.65f),
            new Vector3(-.72f,-.7f,.65f), new Vector3(.72f,-.7f,.65f), new Vector3(0f,.75f,.65f)
        };
        m.triangles = new[] {
            0,2,1, 3,4,5, 0,1,4, 0,4,3, 1,2,5, 1,5,4, 2,0,3, 2,3,5
        };
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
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
