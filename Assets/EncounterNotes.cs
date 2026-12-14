using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

[DefaultExecutionOrder(-15000)]
public sealed class EncounterNotes : MonoBehaviour
{
    public static bool Frozen { get; private set; }
    float before;
    bool pausedAudio, capturing, test;
    string evidenceDir;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        Frozen = false;
        var go = new GameObject("Local frame notes");
        DontDestroyOnLoad(go);
        go.AddComponent<EncounterNotes>();
    }

    void Awake()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args,"-reviewDir");
        if (index >= 0 && index + 1 < args.Length) evidenceDir = args[index+1];
        test = !string.IsNullOrEmpty(evidenceDir) && Array.IndexOf(args,"-reviewNotesTest") >= 0;
    }

    void Update()
    {
        if (capturing) return;
        if (test && Time.frameCount == 15) StartCoroutine(Capture(false));
        if (test && Time.frameCount == 19 && Frozen) Resume();
        if (!string.IsNullOrEmpty(evidenceDir) || !Input.GetKeyDown(KeyCode.F8)) return;
        if (Frozen) Resume();
        else StartCoroutine(Capture(true));
    }

    IEnumerator Capture(bool openBrowser)
    {
        capturing = true;
        before = Time.timeScale;
        pausedAudio = AudioListener.pause;
        Time.timeScale = 0;
        AudioListener.pause = true;
        yield return new WaitForEndOfFrame();
        Texture2D image = null;
        try
        {
            image = ScreenCapture.CaptureScreenshotAsTexture();
            var source = Path.Combine(Application.streamingAssetsPath, "EncounterReview");
            var dir = openBrowser ? Path.Combine(Application.persistentDataPath, "FrameNotes") : evidenceDir;
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "EncounterReview.html");
            string html = File.ReadAllText(Path.Combine(source, "review.html"))
                .Replace("__STYLES__", File.ReadAllText(Path.Combine(source, "preview-notes.css")))
                .Replace("__NOTES__", File.ReadAllText(Path.Combine(source, "preview-notes.js")))
                .Replace("__NUMBER__", Time.frameCount.ToString())
                .Replace("__STAMP__", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture))
                .Replace("__BUILD__", Application.buildGUID)
                .Replace("__FRAME__", Convert.ToBase64String(image.EncodeToPNG()));
            File.WriteAllText(path, html, new UTF8Encoding(false));
            Frozen = true;
            Debug.Log($"SHN_NOTES_CAPTURE {Time.frameCount} {image.width}x{image.height} {path}");
            if (openBrowser)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName=path, UseShellExecute=true });
        }
        catch (Exception error)
        {
            Resume();
            Debug.LogError("SHN_NOTES_FAILURE " + error);
        }
        finally
        {
            if (image != null) Destroy(image);
            capturing = false;
        }
    }

    void Resume()
    {
        Time.timeScale = before;
        AudioListener.pause = pausedAudio;
        Frozen = false;
        Debug.Log("SHN_NOTES_RESUMED " + Time.timeScale);
    }

    void OnDisable()
    {
        if (Frozen || capturing) Resume();
    }
}
