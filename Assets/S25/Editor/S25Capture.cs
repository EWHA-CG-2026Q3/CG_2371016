#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class S25Capture
{
    const string AssetOut = "Assets/S25/Screenshots";
    const string DeliverOut = "/Users/user/Documents/Codex/2026-12-06/https-cyber-ewha-ac-kr-mod/outputs";

    [MenuItem("S25/Capture Low-Angle Puddle Screenshot")]
    public static void CaptureLowAnglePuddle()
    {
        Directory.CreateDirectory(AssetOut);
        Directory.CreateDirectory(DeliverOut);
        var camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("Open the S25 scene before capturing its Game camera.");
            return;
        }

        const int width = 1600;
        const int height = 900;
        RenderTexture rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        RenderTexture oldTarget = camera.targetTexture;
        RenderTexture oldActive = RenderTexture.active;
        float oldAspect = camera.aspect;
        camera.targetTexture = rt;
        camera.aspect = (float)width / height;
        camera.Render();
        RenderTexture.active = rt;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        byte[] bytes = image.EncodeToPNG();
        File.WriteAllBytes(AssetOut + "/S25_WaterReflection_LowAngle.png", bytes);
        File.WriteAllBytes(DeliverOut + "/S25_WaterReflection_LowAngle.png", bytes);
        camera.targetTexture = oldTarget;
        camera.aspect = oldAspect;
        RenderTexture.active = oldActive;
        RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(image);
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("Saved S25 low-angle puddle screenshot to Assets/S25/Screenshots and outputs.");
    }
}
#endif
