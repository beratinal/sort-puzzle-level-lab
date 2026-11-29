using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Command line builds, e.g.:
/// Unity -batchmode -quit -projectPath unity-client -executeMethod BuildScripts.BuildWebGL
/// </summary>
public static class BuildScripts
{
    private const string WebGLOutput = "Builds/WebGL";

    public static void BuildWebGL()
    {
        // GitHub Pages cannot send Content-Encoding headers for .br/.gz files, so ship uncompressed.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.defaultWebScreenWidth = 540;
        PlayerSettings.defaultWebScreenHeight = 960;
        PlayerSettings.runInBackground = true;
        PlayerSettings.productName = "Sort Puzzle Level Lab";

        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = WebGLOutput,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("WebGL build result: " + report.summary.result + ", size " + report.summary.totalSize);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("WebGL build failed: " + report.summary.result);
        FitCanvasToWindow(System.IO.Path.Combine(WebGLOutput, "index.html"));
    }

    /// <summary>Desktop template uses a fixed 540x960 canvas; scale it to the window height (9:16).</summary>
    private static void FitCanvasToWindow(string indexPath)
    {
        string html = System.IO.File.ReadAllText(indexPath);
        string fixedSize = "canvas.style.width = \"540px\";\n        canvas.style.height = \"960px\";";
        string fitted = "canvas.style.height = \"min(92vh, 960px)\";\n        " +
                        "canvas.style.width = \"calc(min(92vh, 960px) * 0.5625)\";";
        if (!html.Contains(fixedSize))
        {
            Debug.LogWarning("index.html layout changed; canvas size was not adjusted.");
            return;
        }
        System.IO.File.WriteAllText(indexPath, html.Replace(fixedSize, fitted));
    }
}
