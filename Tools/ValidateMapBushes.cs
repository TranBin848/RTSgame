using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using RTS.ProceduralGeneration;
public static class ValidateMapBushes
{
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 public static string Run()
 {
  var root=UnityEngine.Object.FindFirstObjectByType<GameSceneCompositionRoot>();
  var authoring=UnityEngine.Object.FindFirstObjectByType<ProceduralMapAuthoring>();
  var presentation=UnityEngine.Object.FindFirstObjectByType<ProceduralMapPresentation>();
  var tiles=UnityEngine.Object.FindFirstObjectByType<TilemapManager>();
  var game=UnityEngine.Object.FindFirstObjectByType<GameManager>();
  var fog=UnityEngine.Object.FindFirstObjectByType<FogOfWarManager>();
  if(root==null||!root.IsReady)throw new Exception("Composition not ready: "+root?.LastError);
  var map=authoring.GeneratedMap;var origin=authoring.OriginCell;
  var footprints=(Dictionary<SpriteRenderer,Rect>)typeof(ProceduralMapPresentation).GetField("m_BushFootprints",Flags).GetValue(presentation);
  if(footprints.Count==0||footprints.Count>160)throw new Exception("Bush count "+footprints.Count);
  var refresh=typeof(ProceduralMapPresentation).GetMethod("RefreshBushVisibility",Flags);
  var toggle=typeof(FogOfWarManager).GetMethod("ToggleFogOfWar",Flags);
  bool disabled=fog.IsDisabled;
  foreach(var pair in footprints)
  {
   if(pair.Key.GetComponentsInChildren<Collider2D>().Length!=0||pair.Key.GetComponent<Animator>()==null||pair.Key.GetComponent<Unit>()!=null||pair.Key.GetComponent<ResourceNodeBase>()!=null)throw new Exception("Bush must be animated decoration only");
   var min=tiles.WalkableTilemap.WorldToCell(new Vector3(pair.Value.xMin,pair.Value.yMin));
   var max=tiles.WalkableTilemap.WorldToCell(new Vector3(pair.Value.xMax-.001f,pair.Value.yMax-.001f));
   for(int y=min.y;y<=max.y;y++)for(int x=min.x;x<=max.x;x++)
   {
    int px=x-origin.x,py=y-origin.y;
    if(!map.IsGrass(px,py)||!tiles.WalkableTilemap.HasTile(new Vector3Int(x,y,0)))throw new Exception("Bush footprint touches water/missing grass");
    int index=map.Index(px,py);
    if(map.Reserved[index]!=0||map.Layout.Routes[index]!=0)throw new Exception("Bush touches protected cell/route");
    if(map.Resources.Any(r=>(r.X-px)*(r.X-px)+(r.Y-py)*(r.Y-py)<9))throw new Exception("Bush touches resource spawn clearance");
   }
   foreach(var building in game.GetPlayerStructures())
   {
    var bounds=building.SpriteRenderer.bounds;
    if(pair.Value.Overlaps(Rect.MinMaxRect(bounds.min.x-.3f,bounds.min.y-.3f,bounds.max.x+.3f,bounds.max.y+.3f)))throw new Exception("Bush spawned on building");
   }
  }
  var generator=new ProceduralMapGenerator();
  if(!generator.TryGenerate(authoring.SaveSettings,out var baseline,out var error))throw new Exception(error);
  if(!map.Terrain.SequenceEqual(baseline.Terrain)||!map.Reserved.SequenceEqual(baseline.Reserved)||!map.Resources.SequenceEqual(baseline.Resources))throw new Exception("Gameplay map changed by decor");
  int nav=tiles.NavigationVersion,count=footprints.Count;
  presentation.InitializeBushDecor(game);
  if(count!=footprints.Count||nav!=tiles.NavigationVersion)throw new Exception("Repeat init duplicated bushes or changed navigation");
  try
  {
   if(!disabled)toggle.Invoke(fog,null);refresh.Invoke(presentation,null);
   if(presentation.BushDecorations.Any(r=>!r.enabled))throw new Exception("Valid bush hidden with fog disabled");
   var sample=presentation.BushDecorations[0];var building=game.GetPlayerStructures()[0];var oldPosition=building.transform.position;
   try
   {
    building.transform.position+=sample.bounds.center-building.SpriteRenderer.bounds.center;
    refresh.Invoke(presentation,null);
    if(sample.enabled)throw new Exception("New building overlap did not hide bush");
   }finally{building.transform.position=oldPosition;refresh.Invoke(presentation,null);}
   if(!sample.enabled)throw new Exception("Bush did not return after building removed");
   var mapCell=tiles.WalkableTilemap.WorldToCell(sample.transform.position)-origin;
   int cellIndex=map.Index(mapCell.x,mapCell.y);byte oldTerrain=map.Terrain[cellIndex];
   try{map.Terrain[cellIndex]=(byte)TerrainCell.Water;refresh.Invoke(presentation,null);if(sample.enabled)throw new Exception("Water invalidation did not hide bush");}
   finally{map.Terrain[cellIndex]=oldTerrain;refresh.Invoke(presentation,null);}
  }finally{if(fog.IsDisabled!=disabled)toggle.Invoke(fog,null);refresh.Invoke(presentation,null);}
  string signature=string.Join("|",presentation.BushDecorations.Select(r=>$"{r.name}:{r.transform.position.x:R},{r.transform.position.y:R}:{r.transform.localScale.x:R}"));
  string key="BushDecorSignature."+map.Seed;
  string previous=UnityEditor.SessionState.GetString(key,"");
  if(previous!=""&&signature!=previous)throw new Exception("Repeat seed changed decoration positions");
  UnityEditor.SessionState.SetString(key,signature);
  var variants=presentation.BushDecorations.GroupBy(r=>r.name).Select(g=>g.Key+"="+g.Count());
  string report=$"PASS seed={map.Seed}, bushes={count}, {string.Join(",",variants)}; full footprints grass/no water, protected cells/routes clear, resource/building clearance, prefab Animator/no gameplay components, Core map unchanged, repeat init/nav unchanged, future building hide/restore, water invalidation hide, fog state restored; repeat-seed comparison={(previous==""?"baseline":"MATCH")}.";
  System.IO.File.AppendAllText("Temp/MapBushes-Validation.txt",report+"\n");return report;
 }
}
