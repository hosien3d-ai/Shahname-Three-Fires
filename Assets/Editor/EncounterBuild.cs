using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EncounterBuild
{
    public static void Windows()
    {
        const string path = "Assets/Scenes/Encounter.unity";
        string output = Environment.GetEnvironmentVariable("SHN_BUILD_EXE");
        if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output))
            throw new InvalidOperationException("SHN_BUILD_EXE must be an absolute path.");

        if (!File.Exists(path))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0,0,-10);
            var cam = go.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(10,17,24,255);
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new IOException("Cannot save the empty encounter scene.");
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path,true) };
        EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
        PlayerSettings.companyName = "Shahnameh Studio";
        PlayerSettings.productName = "Shahnameh - Three Fires Lite";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.defaultIsNativeResolution = false;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
        var mode = Environment.GetEnvironmentVariable("SHN_DEVELOPMENT") == "1" ? BuildOptions.Development : BuildOptions.None;
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] {path}, locationPathName = output,
            target = BuildTarget.StandaloneWindows64, options = mode
        });
        Debug.Log($"SHN_BUILD {report.summary.result} errors={report.summary.totalErrors} bytes={report.summary.totalSize}");
        if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Windows build failed.");
    }
}
