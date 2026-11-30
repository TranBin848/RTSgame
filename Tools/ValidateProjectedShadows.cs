using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.Universal;
public static class ValidateProjectedShadows
{
 public static string Run()
 {
  var p=UnityEngine.Object.FindFirstObjectByType<RealtimeLightingPreview>();
  var positions=p.Shadows.Select(s=>s.transform.position).ToArray();
  var c=Camera.main;var old=c.targetTexture;var oldRT=RenderTexture.active;
  var rt=new RenderTexture(640,360,24);rt.Create();var image=new Texture2D(640,360,TextureFormat.RGBA32,false);
  Color[] Capture(){c.targetTexture=rt;c.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,640,360),0,0);image.Apply();return image.GetPixels();}
  void RefreshLights(){p.Refresh();foreach(var l in new[]{p.Sun,p.Torch})typeof(Light2D).GetMethod("LateUpdate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(l,null);foreach(var s in p.Shadows)s.Refresh();}
  string report="";
  try
  {
   foreach(var mode in new[]{RealtimeLightingPreview.PreviewMode.Sun,RealtimeLightingPreview.PreviewMode.Torch})
   {
    p.Mode=mode;RefreshLights();
    foreach(var s in p.Shadows)
    {
     var foot=new SerializedObject(s).FindProperty("m_FootPivot").vector2Value;
     Vector2 expected=s.transform.TransformPoint(foot);
     if(Vector2.Distance(s.ProjectToGround(foot,mode==RealtimeLightingPreview.PreviewMode.Torch),expected)>.0001f)throw new Exception("Foot drift: "+s.name);
    }
    var yes=Capture();
    foreach(var s in p.Shadows){s.SetLighting(Vector2.up,0,false,Vector2.zero,7,9,false);s.Refresh();}
    var no=Capture();int darkened=0;
    for(int i=0;i<yes.Length;i++)if(no[i].grayscale-yes[i].grayscale>.015f)darkened++;
    if(darkened<100)throw new Exception("No silhouette pixels for "+mode);
    report+=$"PASS {mode}: finite sprite silhouette changes {darkened} pixels at640x360; all four feet anchored.\n";
   }
   var tree=p.Shadows.First(s=>s.name.StartsWith("Tree"));
   var top=new Vector2(0,tree.GetComponent<SpriteRenderer>().sprite.bounds.max.y);
   Vector2 basePoint=tree.transform.position;
   tree.SetLighting(Vector2.left,.65f,true,basePoint+Vector2.left*3,7,9,true);tree.Refresh();
   var fromLeft=tree.ProjectToGround(top,true);
   tree.SetLighting(Vector2.left,.65f,true,basePoint+Vector2.right*3,7,9,true);tree.Refresh();
   var fromRight=tree.ProjectToGround(top,true);
   if(fromLeft.x<=basePoint.x||fromRight.x>=basePoint.x||Vector2.Distance(fromLeft,basePoint)>9.01f)throw new Exception("Point shadow direction/length invalid");
   tree.SetLighting(Vector2.left,.65f,true,Vector2.zero,7,9,false);tree.Refresh();
   var left=tree.ProjectToGround(top,false);
   tree.SetLighting(Vector2.right,.65f,true,Vector2.zero,7,9,false);tree.Refresh();
   var right=tree.ProjectToGround(top,false);
   if(left.x>=basePoint.x||right.x<=basePoint.x||Mathf.Abs(left.y-basePoint.y)>.001f)throw new Exception("Sun projection not grounded/directional");
   var renderer=tree.GetComponent<SpriteRenderer>();var original=renderer.sprite;
   var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/TerrainObjects/Tree1Idle.anim");
   var binding=AnimationUtility.GetObjectReferenceCurveBindings(clip).Single(b=>b.propertyName=="m_Sprite");
   var frames=AnimationUtility.GetObjectReferenceCurve(clip,binding);
   var filter=tree.GetComponentsInChildren<MeshFilter>().First(f=>f.name.Contains("sun"));
   try{
    renderer.sprite=(Sprite)frames[0].value;tree.Refresh();Vector2 uv=filter.sharedMesh.uv[0];
    renderer.sprite=(Sprite)frames[1].value;tree.Refresh();if(filter.sharedMesh.uv[0]==uv)throw new Exception("Shadow did not follow animation UV");
    renderer.enabled=false;tree.Refresh();if(tree.GetComponentsInChildren<MeshRenderer>().Any(v=>v.enabled))throw new Exception("Hidden source casts shadow");
   }finally{renderer.enabled=true;renderer.sprite=original;}
   for(int i=0;i<p.Shadows.Length;i++)if(p.Shadows[i].transform.position!=positions[i])throw new Exception("Source transform moved");
   if(UnityEngine.Object.FindObjectsByType<ShadowCaster2D>(FindObjectsSortMode.None).Any(s=>s.enabled))throw new Exception("Old infinite native shadows still on");
   report+="PASS sunlight reverses with direction; torch reverses with lamp position; finite point projection; current sprite UV follows animation; hidden renderer hides its shadow; source transforms unchanged; native wall casters off.\n";
   System.IO.File.WriteAllText("Temp/ProjectedShadowValidation.txt",report);return report;
  }
  finally
  {
   p.Mode=RealtimeLightingPreview.PreviewMode.Sun;RefreshLights();c.targetTexture=old;RenderTexture.active=oldRT;
   UnityEngine.Object.DestroyImmediate(image);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
  }
 }
}
