using System;
using System.IO;
using System.Text;
using System.Linq;
using RTS.ProceduralGeneration;
public static class ThesisAtlas {
 public static string Run(){
  var g=new ProceduralMapGenerator();
  var log=new StringBuilder("seed,terrain,region_ids,trees,gold,sheep\n");
  foreach(int seed in new[]{0,1,7,1543}){
   var s=new MapGenerationSettingsData{Seed=seed,Preset=MapLayoutPreset.FourFrontiers};
   if(!g.TryGenerate(s,out var a,out var error))throw new Exception(error);
   string Points(ProceduralResourceKind kind)=>string.Join(" ",a.Resources.Where(x=>x.Kind==kind).Select(x=>x.X+"-"+x.Y));
   log.AppendLine($"{seed},{Convert.ToBase64String(a.Terrain)},{Convert.ToBase64String(a.Layout.RegionIds)},{Points(ProceduralResourceKind.Tree)},{Points(ProceduralResourceKind.Gold)},{Points(ProceduralResourceKind.Sheep)}");
  }
  var file="Temp/Atlas-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".csv";
  File.WriteAllText(file,log.ToString());return file;
 }
}