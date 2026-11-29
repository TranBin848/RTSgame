using System;
using System.IO;
using System.Linq;
using System.Reflection;
using RTS.DOTS;
using UnityEditor;
using UnityEngine;

public static class SelectionFeedbackValidation
{
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
    public static string Run()
    {
        var root = Find<GameSceneCompositionRoot>(); var game = Find<GameManager>();
        Check(EditorApplication.isPlaying && EditorApplication.isPaused && root.IsReady, "Need Ready paused Play");
        var units = game.GetFriendlyUnits(true).Where(u => u.IsSelectable && u.SpriteRenderer != null).ToList();
        foreach (var structure in game.GetPlayerStructures()) if (!units.Contains(structure)) units.Add(structure);
        var block = new MaterialPropertyBlock();
        var sourceMaterial = Find<DayNightCycleManager>().Presentation.FootDepthMaterial;
        float originalWidth = sourceMaterial.GetFloat("_OutlineWidth");
        try
        {
            sourceMaterial.SetFloat("_OutlineWidth", 2); root.DepthPresentation.RefreshPresentation();
            Check(units[0].SpriteRenderer.sharedMaterial.GetFloat("_OutlineWidth") == 2, "Runtime copy ignored source Material width");
        }
        finally { sourceMaterial.SetFloat("_OutlineWidth", originalWidth); root.DepthPresentation.RefreshPresentation(); }
        foreach (var unit in units)
        {
            game.RestoreLoadedSelection(new[] { unit }); root.DepthPresentation.RefreshPresentation();
            unit.SpriteRenderer.GetPropertyBlock(block);
            Check(block.GetFloat("_SelectionOutline") == 1 && unit.SpriteRenderer.sharedMaterial.shader.name == "RTS/Presentation/FootDepth", "Missing outline: " + unit.name);
            game.RestoreLoadedSelection(Array.Empty<Unit>()); root.DepthPresentation.RefreshPresentation(); unit.SpriteRenderer.GetPropertyBlock(block);
            Check(block.GetFloat("_SelectionOutline") == 0, "Outline stuck after deselection: " + unit.name);
        }
        game.RestoreLoadedSelection(units); root.DepthPresentation.RefreshPresentation();
        Check(units.All(u => { u.SpriteRenderer.GetPropertyBlock(block); return block.GetFloat("_SelectionOutline") == 1; }), "Group selection outline missing");
        Check(root.DepthPresentation.SelectionRingCount == 0 && !UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Any(r => r.name == "E5 selection batch"), "Selection rings still created");
        var feedback = root.ActionFeedback; feedback.RefreshPresentation(0);
        int gather = feedback.GatherCount, pulses = feedback.ActivePulseCount;
        var emit = typeof(ActionFeedbackPresentation).GetMethod("OnEvent", BindingFlags.Instance | BindingFlags.NonPublic);
        foreach (int resourceType in new[] { 0, 1 })
            emit.Invoke(feedback, new object[] { new GameplayEvent { Kind = GameplayEventKind.Gather, ResourceType = resourceType, Position = new Unity.Mathematics.float2(Camera.main.transform.position.x, Camera.main.transform.position.y) } });
        feedback.RefreshPresentation(0);
        Check(feedback.GatherCount == gather + 2 && feedback.ActivePulseCount == pulses, "Gather still emits dust");
        int deposits = feedback.DepositCount;
        emit.Invoke(feedback, new object[] { new GameplayEvent { Kind = GameplayEventKind.Deposit, Position = new Unity.Mathematics.float2(Camera.main.transform.position.x, Camera.main.transform.position.y) } });
        feedback.RefreshPresentation(0);
        Check(feedback.DepositCount == deposits + 1 && feedback.ActivePulseCount == pulses + 1, "Deposit feedback unexpectedly removed");
        var result = $"PASS source Material width updates runtime copy immediately and restores. {units.Count} units/structures: select/deselect and group selection update outline on FootDepth. No selection ring renderer. Wood/gold Gather events counted without new pulses; Deposit still emits its pulse.\n";
        result += Probe(units.OfType<WorkerUnit>().First().SpriteRenderer);
        game.RestoreLoadedSelection(new[] { units.OfType<WorkerUnit>().First() }); root.DepthPresentation.RefreshPresentation();
        Directory.CreateDirectory("Docs/Modules/GameExperience/Evidence/SelectionFeedback");
        File.WriteAllText("Docs/Modules/GameExperience/Evidence/SelectionFeedback/integration.txt", result);
        return result;
    }

    static string Probe(SpriteRenderer source)
    {
        var go = new GameObject("Outline GPU sprite", typeof(SpriteRenderer)); go.layer = 31;
        var renderer = go.GetComponent<SpriteRenderer>(); renderer.sprite = source.sprite; renderer.sharedMaterial = source.sharedMaterial;
        var cameraObject = new GameObject("Outline GPU camera", typeof(Camera)); var camera = cameraObject.GetComponent<Camera>();
        camera.enabled = false; camera.orthographic = true; camera.orthographicSize = Mathf.Max(renderer.bounds.size.x, renderer.bounds.size.y) * .6f;
        camera.transform.position = new Vector3(renderer.bounds.center.x, renderer.bounds.center.y, -10);
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear; camera.cullingMask = 1 << 31;
        var target = new RenderTexture(256, 256, 24); target.Create(); camera.targetTexture = target;
        var pixels = new Texture2D(256, 256, TextureFormat.RGBA32, false); var previous = RenderTexture.active;
        var block = new MaterialPropertyBlock(); block.SetFloat("_DepthFogEnabled", 0); block.SetFloat("_DepthFade", 0);
        Color[] Render(float selected, float width = 1)
        {
            block.SetFloat("_OutlineWidth", width);
            block.SetFloat("_SelectionOutline", selected); renderer.SetPropertyBlock(block); camera.Render();
            RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); pixels.Apply(); return pixels.GetPixels();
        }
        try
        {
            var normal = Render(0); var outlined = Render(1);
            int edge = Enumerable.Range(0, normal.Length).Count(i => normal[i].a < .01f && outlined[i].a > .9f && outlined[i].grayscale > .9f);
            Check(edge > 20, "No visible white outline outside sprite");
            var zero = Render(1, 0); var thicker = Render(1, 2);
            Check(Enumerable.Range(0, normal.Length).All(i => Mathf.Abs(normal[i].a - zero[i].a) < .01f), "Width zero still adds outline");
            int thickEdge = Enumerable.Range(0, normal.Length).Count(i => normal[i].a < .01f && thicker[i].a > .9f && thicker[i].grayscale > .9f);
            Check(thickEdge > edge, "Width 2 did not thicken outline");
            block.SetFloat("_DepthFogEnabled", 1); block.SetVector("_DepthFogBounds", new Vector4(-100, -100, 200, 200));
            block.SetTexture("_DepthFog", Texture2D.blackTexture);
            Check(Render(1).All(c => c.a < .01f), "Outline leaked through fog");
            return $"PASS GPU worker sprite: width1={edge}, width2={thickEdge} white outer-outline pixels; width0 adds no alpha; fully hidden fog clips outline.\n";
        }
        finally
        {
            RenderTexture.active = previous; camera.targetTexture = null; target.Release();
            UnityEngine.Object.DestroyImmediate(cameraObject); UnityEngine.Object.DestroyImmediate(go);
            UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(pixels);
        }
    }
}
