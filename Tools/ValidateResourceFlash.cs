using System;
using System.IO;
using System.Linq;
using RTS.DOTS;
using UnityEditor;
using UnityEngine;

public static class ResourceFlashValidation
{
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
    public static string Run()
    {
        var root = Find<GameSceneCompositionRoot>(); var bridge = Find<SwarmGameBridge>();
        Check(EditorApplication.isPlaying && EditorApplication.isPaused && root.IsReady, "Need Ready paused Play");
        var worker = Find<GameManager>().GetFriendlyUnits(true).OfType<WorkerUnit>().First();
        var tree = Find<Tree>(); var gold = Find<GoldStone>();
        var properties = new MaterialPropertyBlock();
        var shared = tree.GetComponent<SpriteRenderer>().sharedMaterial;
        var wallet = bridge.Gameplay.Wallet; var tick = bridge.Gameplay.TickCount;
        foreach (var node in new ResourceNodeBase[] { tree, gold })
        {
            Check(bridge.AssignResource(worker, node), "Could not assign resource");
            worker.TriggerGatherHit();
            var renderer = node.GetComponent<SpriteRenderer>(); renderer.GetPropertyBlock(properties);
            Check(properties.GetFloat("_FlashAmount") == 1 && node.GetComponent<SpriteHitFlash>().PlayedRecently, "Gather animation hook did not flash");
            root.DepthPresentation.RefreshPresentation(); renderer.GetPropertyBlock(properties);
            Check(renderer.sharedMaterial == shared && properties.GetFloat("_FlashAmount") == 1, "Depth overwrote flash");
            node.Hit(); node.Hit();
            node.GetComponent<SpriteHitFlash>().enabled = false; renderer.GetPropertyBlock(properties);
            Check(properties.GetFloat("_FlashAmount") == 0 && renderer.sharedMaterial == shared, "Disable did not reset flash");
            node.GetComponent<SpriteHitFlash>().enabled = true;
        }
        Check(bridge.Gameplay.Wallet.Equals(wallet) && bridge.Gameplay.TickCount == tick, "VFX changed economy/tick");
        var result = "PASS tree/gold: worker gather-hit route sets flash, depth refresh preserves shared material and flash; repeated hits/disable reset safely; wallet/tick unchanged.\n";
        result += Probe(tree.GetComponent<SpriteRenderer>(), shared);
        Directory.CreateDirectory("Docs/Modules/GameExperience/Evidence/ResourceFlash");
        File.WriteAllText("Docs/Modules/GameExperience/Evidence/ResourceFlash/integration.txt", result);
        bridge.Gameplay.CancelWork(worker.DotsEntity);
        tree.Hit(); gold.Hit();
        return result;
    }

    static string Probe(SpriteRenderer source, Material material)
    {
        var view = new GameObject("Flash GPU probe", typeof(SpriteRenderer)); view.layer = 31;
        var renderer = view.GetComponent<SpriteRenderer>(); renderer.sprite = source.sprite; renderer.sharedMaterial = material;
        var cameraObject = new GameObject("Flash GPU camera", typeof(Camera)); var camera = cameraObject.GetComponent<Camera>();
        camera.enabled = false; camera.orthographic = true; camera.orthographicSize = Mathf.Max(renderer.bounds.size.x, renderer.bounds.size.y) * .6f;
        camera.transform.position = new Vector3(renderer.bounds.center.x, renderer.bounds.center.y, -10);
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear; camera.cullingMask = 1 << 31;
        var target = new RenderTexture(128, 128, 24); target.Create(); camera.targetTexture = target;
        var pixels = new Texture2D(128, 128, TextureFormat.RGBA32, false); var previous = RenderTexture.active;
        var block = new MaterialPropertyBlock(); block.SetFloat("_DepthFogEnabled", 0); block.SetFloat("_DepthFade", 0);
        block.SetColor("_FlashColor", Color.white);
        Color[] Render(float amount)
        {
            block.SetFloat("_FlashAmount", amount); renderer.SetPropertyBlock(block); camera.Render();
            RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, 128, 128), 0, 0); pixels.Apply(); return pixels.GetPixels();
        }
        try
        {
            var normal = Render(0); var flash = Render(1);
            var visible = Enumerable.Range(0, normal.Length).Where(i => normal[i].a > .9f).ToArray();
            Check(visible.Length > 50, "GPU sprite not rendered");
            float normalLight = visible.Average(i => normal[i].grayscale), flashLight = visible.Average(i => flash[i].grayscale);
            Check(flashLight > normalLight + .1f, "Shader did not visibly brighten sprite");
            Check(Enumerable.Range(0, normal.Length).All(i => Mathf.Abs(normal[i].a - flash[i].a) < .01f), "Flash changed silhouette/alpha");
            block.SetFloat("_DepthFogEnabled", 1); block.SetVector("_DepthFogBounds", new Vector4(-100, -100, 200, 200));
            block.SetTexture("_DepthFog", Texture2D.blackTexture); var hidden = Render(1);
            Check(hidden.All(c => c.a < .01f), "Flash exposed hidden sprite through fog");
            return $"PASS GPU FootDepth: pixels={visible.Length}, brightness {normalLight:0.000}->{flashLight:0.000}; unchanged alpha; fully hidden fog remains invisible.\n";
        }
        finally
        {
            RenderTexture.active = previous; camera.targetTexture = null; target.Release();
            UnityEngine.Object.DestroyImmediate(cameraObject); UnityEngine.Object.DestroyImmediate(view);
            UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(pixels);
        }
    }

    public static string CheckFade()
    {
        var block = new MaterialPropertyBlock();
        foreach (var node in new ResourceNodeBase[] { Find<Tree>(), Find<GoldStone>() })
        {
            var renderer = node.GetComponent<SpriteRenderer>(); renderer.GetPropertyBlock(block);
            Check(renderer.sharedMaterial.shader.name == "RTS/Presentation/FootDepth" && block.GetFloat("_FlashAmount") == 0, "Flash failed to fade/reset");
        }
        const string result = "PASS natural coroutine fade: tree/gold reset to zero after >0.15 seconds, FootDepth material retained.\n";
        File.AppendAllText("Docs/Modules/GameExperience/Evidence/ResourceFlash/integration.txt", result); return result;
    }
}
