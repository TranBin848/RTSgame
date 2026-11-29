using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildSaveLoadSL89
{
    const string Generated = "Assets/SaveLoadValidationGenerated";
    static readonly string[] Sources = { "SaveLoadReleaseProbe.cs", "ValidateSaveLoadSL5.cs", "ValidateSaveLoadSL6.cs" };

    public static string Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Directory.Exists(Generated))
            throw new InvalidOperationException("Exit Play Mode and clean the previous generated validation folder.");
        Directory.CreateDirectory(Generated);
        foreach (string source in Sources)
            File.WriteAllText(Path.Combine(Generated, source), "#if SL89_VALIDATION\n" + File.ReadAllText(Path.Combine("Tools", source)) + "\n#endif\n");
        AssetDatabase.Refresh();
        return Generated;
    }

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Editor must be idle.");
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Scene is dirty.");
        if (!Sources.All(x => File.Exists(Path.Combine(Generated, x)))) throw new InvalidOperationException("Run Prepare first.");
        var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (scenes.FirstOrDefault() != "Assets/Scenes/MainMenu.unity") throw new InvalidOperationException("MainMenu must be first.");
        string directory = Path.GetFullPath(".utmp/sl89-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(directory);
        var summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes, locationPathName = Path.Combine(directory, "RTSgame2026.exe"),
            target = BuildTarget.StandaloneWindows64, options = BuildOptions.None, extraScriptingDefines = new[] { "SL89_VALIDATION" }
        }).summary;
        var output = new { result = summary.result.ToString(), errors = summary.totalErrors, warnings = summary.totalWarnings,
            seconds = summary.totalTime.TotalSeconds, output = summary.outputPath, unity = Application.unityVersion,
            backend = PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone).ToString(),
            development = (summary.options & BuildOptions.Development) != 0 };
        Directory.CreateDirectory("Outputs/SaveLoad/SL89");
        string json = JsonConvert.SerializeObject(output, Formatting.Indented);
        File.WriteAllText("Outputs/SaveLoad/SL89/Build.json", json);
        if (summary.result != BuildResult.Succeeded) throw new InvalidOperationException(json);
        return json;
    }

    public static bool Cleanup()
    {
        if (!Directory.Exists(Generated)) return true;
        var names = Directory.GetFiles(Generated).Select(Path.GetFileName);
        if (Directory.GetDirectories(Generated).Length != 0 || names.Any(name => !Sources.Any(source => name == source || name == source + ".meta")))
            throw new InvalidOperationException("Generated folder contains unexpected files.");
        return AssetDatabase.DeleteAsset(Generated);
    }
}
