using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
public static class ValidateTreePivotShake
{
 public static string Run()
 {
  var root=new GameObject("Pivot shake GPU probe");root.transform.position=new Vector3(10000,10000,0);root.layer=31;
  var sr=root.AddComponent<SpriteRenderer>();
  var texture=new Texture2D(8,128);texture.SetPixels(Enumerable.Repeat(Color.white,8*128).ToArray());texture.Apply();
  var sprite=Sprite.Create(texture,new Rect(0,0,8,128),new Vector2(.5f,0),64);sr.sprite=sprite;
  var cameraObject=new GameObject("Pivot shake probe camera");var camera=cameraObject.AddComponent<Camera>();
  camera.transform.position=new Vector3(10000,10001,-10);camera.orthographic=true;camera.orthographicSize=1.4f;
  camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
  var target=new RenderTexture(256,256,24);target.Create();camera.targetTexture=target;
  var image=new Texture2D(256,256,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
  Material material=null;string report="";
  float Centroid(float low,float high)
  {
   int lo=Mathf.RoundToInt((low+.4f)/2.8f*256),hi=Mathf.RoundToInt((high+.4f)/2.8f*256);
   var pixels=image.GetPixels();float sum=0;int count=0;
   for(int y=lo;y<=hi;y++)for(int x=0;x<256;x++)if(pixels[y*256+x].r>.5f){sum+=x;count++;}
   if(count==0)throw new Exception("GPU probe has no visible pixels");return sum/count;
  }
  try
  {
   foreach(string shaderName in new[]{"RTS/Presentation/SpriteEmission","RTS/Presentation/FootDepth"})
   {
    material=new Material(Shader.Find(shaderName));sr.sharedMaterial=material;
    material.SetFloat("_EmissionEnabled",0);
    var block=new MaterialPropertyBlock();block.SetFloat("_DepthFootY",10000);
    float[] baseX=new float[3],topX=new float[3];float[] angles={0,.08f,-.08f};
    for(int i=0;i<3;i++)
    {
     block.SetFloat("_HitShake",angles[i]);sr.SetPropertyBlock(block);camera.Render();
     RenderTexture.active=target;image.ReadPixels(new Rect(0,0,256,256),0,0);image.Apply();
     baseX[i]=Centroid(.04f,.14f);topX[i]=Centroid(1.78f,1.9f);
    }
    float baseShift=Mathf.Max(Mathf.Abs(baseX[1]-baseX[0]),Mathf.Abs(baseX[2]-baseX[0]));
    float topShift=Mathf.Min(Mathf.Abs(topX[1]-topX[0]),Mathf.Abs(topX[2]-topX[0]));
    if(baseShift>2||topShift<8||(topX[1]-topX[0])*(topX[2]-topX[0])>=0)throw new Exception($"Pivot GPU failed {shaderName}, base={baseShift}, top={topShift}");
    report+=$"PASS GPU {shaderName}: base band shift <= {baseShift:F3}px; tip band shift >= {topShift:F3}px in opposite directions at +/-0.08 radians. Local pivot (0,0) remains invariant.\n";
    UnityEngine.Object.DestroyImmediate(material);material=null;
   }
   var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/TerrainObjects/Tree1Idle.anim");
   var binding=AnimationUtility.GetObjectReferenceCurveBindings(clip).Single(b=>b.propertyName=="m_Sprite");
   var frames=AnimationUtility.GetObjectReferenceCurve(clip,binding).Select(k=>(Sprite)k.value).ToArray();
   report+="Tree idle pivots: "+string.Join(",",frames.Select(f=>f.pivot.ToString()));
   System.IO.File.WriteAllText("Temp/TreePivotShake-GPU.txt",report);return report;
  }
  finally
  {
   RenderTexture.active=previous;camera.targetTexture=null;
   UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(cameraObject);
   if(material!=null)UnityEngine.Object.DestroyImmediate(material);
   UnityEngine.Object.DestroyImmediate(sprite);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(image);target.Release();UnityEngine.Object.DestroyImmediate(target);
  }
 }
}
