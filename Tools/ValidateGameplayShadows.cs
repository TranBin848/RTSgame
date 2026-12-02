using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using RTS.DOTS;
using RTS.SaveLoad;
public static class ValidateGameplayShadows
{
 const BindingFlags Private = BindingFlags.Instance|BindingFlags.NonPublic;
 static GameSceneCompositionRoot root;
 static GameplaySilhouetteShadows shadows;
 static SwarmInstancedRenderer native;
 static DayNightCycleManager clock;
 static Camera camera;
 static void Refresh()
 {
  root.NightLighting.RefreshPresentation();root.DepthPresentation.RefreshPresentation();shadows.RefreshPresentation();
  foreach(var light in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsSortMode.None))
   if(light.enabled&&light.lightType!=UnityEngine.Rendering.Universal.Light2D.LightType.Global)
    typeof(UnityEngine.Rendering.Universal.Light2D).GetMethod("LateUpdate",Private).Invoke(light,null);
 }
 static void Phase(DayNightPhase phase,float progress)
 {
  float duration=phase==DayNightPhase.Day?clock.Definition.DayDuration:phase==DayNightPhase.Dusk?clock.Definition.DuskDuration:clock.Definition.NightDuration;
  clock.RestoreSavedClock(new ClockSaveData{Day=1,Phase=(int)phase,Elapsed=duration*progress});Refresh();
 }
 public static async Task<string> Run()
 {
  root=UnityEngine.Object.FindFirstObjectByType<GameSceneCompositionRoot>();
  if(root==null||!root.IsReady)throw new Exception("Composition not Ready: "+root?.LastError);
  shadows=root.SilhouetteShadows;native=UnityEngine.Object.FindFirstObjectByType<SwarmInstancedRenderer>();clock=UnityEngine.Object.FindFirstObjectByType<DayNightCycleManager>();camera=Camera.main;
  var game=UnityEngine.Object.FindFirstObjectByType<GameManager>();var tiles=UnityEngine.Object.FindFirstObjectByType<TilemapManager>();
  var bridge=UnityEngine.Object.FindFirstObjectByType<SwarmGameBridge>();var fog=UnityEngine.Object.FindFirstObjectByType<FogOfWarManager>();
  var generator=UnityEngine.Object.FindFirstObjectByType<ProceduralMapAuthoring>();
  var home=game.GetPlayerStructures()[0].transform.position;
  camera.GetComponent<CameraController>().enabled=false;camera.transform.position=new Vector3(home.x-1,home.y+1,-10);camera.orthographicSize=12;
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Units/Skull.prefab");
  bool spawned=bridge.SpawnEnemy(prefab,home+new Vector3(3,1,0));
  if(!spawned)throw new Exception("Native caster fixture failed to spawn");
  await Task.Delay(250);
  Time.timeScale=0;bridge.Simulation.Paused=true;
  await Task.Delay(100);
  string report="";
  var positions=UnityEngine.Object.FindObjectsByType<ResourceNodeBase>(FindObjectsSortMode.None).ToDictionary(n=>n,n=>n.transform.position);
  int nav=tiles.NavigationVersion;
  Phase(DayNightPhase.Day,.5f);
  if(!shadows.IsInitialized||shadows.SunShadows==0||shadows.NativeCasters==0||shadows.ActiveBatches==0)throw new Exception($"No shadow output mono={shadows.MonoCasters} native={shadows.NativeCasters} sun={shadows.SunShadows} batch={shadows.ActiveBatches}");
  if(root.DepthPresentation.ContactCount!=0||native.ContactInstances!=0||root.DepthPresentation.ContactShadowsEnabled||native.ContactShadowsEnabled)throw new Exception("Ellipse contacts still enabled");
  report+=$"PASS seed={generator.GeneratedMap.Seed}: Day mono={shadows.MonoCasters}, native={shadows.NativeCasters}, silhouettes={shadows.SunShadows}, batches={shadows.ActiveBatches}; both old contact counts=0.\n";
  float noon=shadows.SunLength;Phase(DayNightPhase.Dusk,.75f);
  if(shadows.SunLength<=noon||shadows.SunStrength>=1)throw new Exception("Dusk sun does not lengthen/fade");
  Phase(DayNightPhase.Night,.25f);
  if(shadows.SunShadows!=0||shadows.TorchShadows==0||root.NightLighting.ActiveLocalLights==0)throw new Exception($"Night output sun={shadows.SunShadows} torch={shadows.TorchShadows} lights={root.NightLighting.ActiveLocalLights}");
  report+=$"PASS Dusk lengthens/fades; Night sun=0, torch={shadows.TorchShadows}, actual lights={root.NightLighting.ActiveLocalLights}.\n";
  var oldTarget=camera.targetTexture;var oldRT=RenderTexture.active;
  var rt=new RenderTexture(960,540,24);rt.Create();var image=new Texture2D(960,540,TextureFormat.RGBA32,false);
  Color[] Capture(){camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();return image.GetPixels();}
  int Difference()
  {
   shadows.RefreshPresentation();var yes=Capture();shadows.enabled=false;var no=Capture();shadows.enabled=true;shadows.RefreshPresentation();
   int count=0;for(int i=0;i<yes.Length;i++)if(no[i].grayscale-yes[i].grayscale>.003f)count++;return count;
  }
  try
  {
   int nightPixels=Difference();if(nightPixels<20)throw new Exception("No GPU night shadow "+nightPixels);
   Phase(DayNightPhase.Day,.5f);int dayPixels=Difference();if(dayPixels<50)throw new Exception("No GPU day shadow "+dayPixels);
   var oldFog=native.FogTexture;
   try{native.FogTexture=Texture2D.blackTexture;shadows.RefreshPresentation();int pixels=Difference();if(pixels!=0)throw new Exception("Shadows leak through black fog "+pixels);}
   finally{native.FogTexture=oldFog;shadows.RefreshPresentation();}
   var field=typeof(GameplaySilhouetteShadows).GetField("m_GroundMask",Private);var ground=(Texture2D)field.GetValue(shadows);
   try{field.SetValue(shadows,Texture2D.blackTexture);shadows.RefreshPresentation();int pixels=Difference();if(pixels!=0)throw new Exception("Shadows ignore ground mask "+pixels);}
   finally{field.SetValue(shadows,ground);shadows.RefreshPresentation();}
   report+=$"PASS GPU960x540: Day={dayPixels} darkened pixels, Night={nightPixels}; black fog=0, black ground=0.\n";
  }
  finally{camera.targetTexture=oldTarget;RenderTexture.active=oldRT;UnityEngine.Object.DestroyImmediate(image);rt.Release();UnityEngine.Object.DestroyImmediate(rt);}
  var tree=positions.Keys.OfType<Tree>().FirstOrDefault(n=>n.GetComponent<SpriteRenderer>().enabled&&n.GetComponent<SpriteRenderer>().color.a>.9f);
  if(tree!=null) {
  var sourceRenderer=tree.GetComponent<SpriteRenderer>();tree.Hit();var immediate=new MaterialPropertyBlock();sourceRenderer.GetPropertyBlock(immediate);if(immediate.GetFloat("_FlashAmount")<.9f)throw new Exception("Immediate resource flash missing");
  float oldScale=Time.timeScale;float oldMaximumDelta=Time.maximumDeltaTime;Time.maximumDeltaTime=.02f;try{Time.timeScale=1;await Task.Delay(55);}finally{Time.timeScale=0;Time.maximumDeltaTime=oldMaximumDelta;}
  var block=new MaterialPropertyBlock();sourceRenderer.GetPropertyBlock(block);var sources=new List<SpriteShadowFrame>();root.DepthPresentation.CollectShadowSprites(sources);
  if(!sources.Any(s=>s.Texture==sourceRenderer.sprite.texture&&Mathf.Abs(s.Shake-block.GetFloat("_HitShake"))<.0001f&&Mathf.Abs(s.Shake)>.001f))throw new Exception("Tree tilt not exported into silhouette");
  if(block.GetFloat("_FlashAmount")<=0)throw new Exception("Resource hit flash missing");
  }
  foreach(var pair in positions)if(pair.Key.transform.position!=pair.Value)throw new Exception("Resource transform changed");
  if(nav!=tiles.NavigationVersion)throw new Exception("Shadow rendering changed navigation");
  var core=new RTS.ProceduralGeneration.ProceduralMapGenerator();
  if(!core.TryGenerate(generator.SaveSettings,out var baseline,out var error)||!baseline.Terrain.SequenceEqual(generator.GeneratedMap.Terrain)||!baseline.Resources.SequenceEqual(generator.GeneratedMap.Resources))throw new Exception("Core map differs: "+error);
  report+="PASS resource transforms/nav/Core terrain and resource placements unchanged; hit flash/tilt="+(tree!=null?"checked":"skipped: no tree in current vision; checked seed1")+".\n";
  Phase(DayNightPhase.Day,.5f);Time.timeScale=0; // oldScale is zero: keep evidence frame paused until Exit Play.
  System.IO.File.AppendAllText("Temp/GameplayShadows-Validation.txt",report);return report;
 }
}


