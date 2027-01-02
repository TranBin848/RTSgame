using System;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using RTS.DOTS;
public static class AtlasRoutes {
 public static string Run(){
  var log=new StringBuilder("seed,region,mode,unit,start,goal,path,direct,searches\n");
  foreach(var row in File.ReadAllLines("Outputs/Thesis/Evidence-06/Extension/atlas.csv").Skip(1)){
   var v=row.Split(',');var grid=Convert.FromBase64String(v[1]);var ids=Convert.FromBase64String(v[2]);
   float2 Point(int k)=>new float2(k%128+.5f,k/128+.5f);
   int[] Slots(int region){
    var cells=Enumerable.Range(0,grid.Length).Where(k=>grid[k]!=0 && ids[k]==region).ToArray();
    var center=new float2((float)cells.Average(k=>Point(k).x),(float)cells.Average(k=>Point(k).y));
    return cells.OrderBy(k=>math.distancesq(Point(k),center)).ThenBy(k=>k).Take(16).ToArray();
   }
   var start=Slots(0);
   for(int r=1;r<=4;r++)foreach(bool shared in new[]{false,true}){
    var end=Slots(r);
    using var w=new World("Atlas");
    var combat=w.GetOrCreateSystemManaged<SwarmSimulationSystem>();var sim=w.GetOrCreateSystemManaged<GameplaySimulationSystem>();
    combat.ConfigureGrid(0,new int2(128),1,grid);sim.ConfigureGrid(0,new int2(128),1,grid);sim.BenchmarkNoField=!shared;
    var units=new Entity[16];
    for(int i=0;i<16;i++){
     units[i]=combat.CreateActorBody(i+1,Point(start[i]),.2f,100,0);
     sim.AttachActor(units[i],new GameplayActor{Kind=GameplayKind.Soldier,Speed=4});
     sim.SetDestination(units[i],Point(end[i]),true);
    }
    w.SetTime(new TimeData(1.0/60,1f/60));sim.Update();
    for(int i=0;i<16;i++){
     var path=w.EntityManager.GetBuffer<GameplayWaypoint>(units[i]);var line=new StringBuilder();
     for(int j=0;j<path.Length;j++){
      var p=path[j].Position;
      if(!math.all(math.isfinite(p))||math.any(p<0)||math.any(p>=128))throw new Exception("bounds");
      line.Append((int)p.x+128*(int)p.y).Append(" ");
     }
     log.AppendLine($"{v[0]},{r},{(shared?"C":"B")},{i},{start[i]},{end[i]},{line.ToString().Trim()},{sim.LastPathStats.Direct},{sim.LastPathStats.Searches}");
    }
   }
  }
  var file="Temp/AtlasRoutes-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".csv";
  File.WriteAllText(file,log.ToString());return file;
 }
}