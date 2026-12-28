// Unity MCP csharp-exec, class BuildFourRivalsCampaign, method Run.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildFourRivalsCampaign
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Build requires Edit Mode.");
        var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (scenes.Length == 0 || scenes[0] != "Assets/Scenes/MainMenu.unity" || !scenes.Contains("Assets/Scenes/ProceduralGame.unity"))
            throw new InvalidOperationException("Build must start at MainMenu and include ProceduralGame.");
        string folder = Path.GetFullPath(Path.Combine(".utmp", "four-rivals-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")));
        Directory.CreateDirectory(folder);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(folder, "RTSgame2026.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        var summary = report.summary;
        var evidence = new
        {
            result = summary.result.ToString(), unity = Application.unityVersion, output = summary.outputPath,
            bytes = summary.totalSize, seconds = summary.totalTime.TotalSeconds, errors = summary.totalErrors,
            warnings = summary.totalWarnings, scenes
        };
        string json = Newtonsoft.Json.JsonConvert.SerializeObject(evidence, Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText(Path.Combine(folder, "build.json"), json);
        return json;
    }
}
