using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

// Disabled in normal play. Capture the framebuffer after game, UI and post-render callbacks.
public sealed class EncounterCapture : MonoBehaviour
{
    static string Arg(string key, string fallback)
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args,key);
        return index >= 0 && index+1 < args.Length ? args[index+1] : fallback;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (string.IsNullOrEmpty(Arg("-reviewDir", ""))) return;
        var obj = new GameObject("Verification capture");
        DontDestroyOnLoad(obj);
        obj.AddComponent<EncounterCapture>();
    }

    IEnumerator Start()
    {
        var dir = Arg("-reviewDir", "");
        Directory.CreateDirectory(dir);
        var frames = Array.ConvertAll(Arg("-reviewFrames","60").Split(','), int.Parse);
        Array.Sort(frames);
        Time.captureFramerate = Mathf.Clamp(int.Parse(Arg("-reviewFPS","60")),1,240);
        var end = new WaitForEndOfFrame();
        int count = 0;
        for (int frame=1; frame<=frames[frames.Length-1]; frame++)
        {
            yield return end;
            if (frame != frames[count]) continue;
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            string name = "frame-" + frame.ToString("D6", CultureInfo.InvariantCulture) + ".png";
            File.WriteAllBytes(Path.Combine(dir, name),tex.EncodeToPNG());
            Debug.Log($"SHN_FRAME {name} {tex.width}x{tex.height} t={Time.time:F4}");
            Destroy(tex);
            count++;
        }
        Debug.Log($"SHN_CAPTURE_COMPLETE {count}");
        Application.Quit(count==frames.Length ? 0 : 3);
    }
}
