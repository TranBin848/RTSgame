using System;
using System.Text;
using System.Diagnostics;
using System.IO;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using RTS.DOTS;
public static class ThesisScale {
 public static string Run(){
  if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit Mode only");
  var log=new StringBuilder("round,order,layout,n,budget,mode,tick,ms,new_paths,pending,fields,direct,searches\n");
  int[] sizes={16,32,64,128}, budgets={8,16,32};
  for(int r=-2;r<12;r++)
  for(int j=0;j<4;j++)
  for(int h=0;h<2;h++)
  for(int q=0;q<3;q++)
  for(int order=0;order<2;order++){
   int n=sizes[(j+r+4)%4],budget=budgets[(q+r+3)%3];
   bool shared=((r+order)&1)!=0,wall=((h+r)&1)!=0;
   using var w=new World("ThesisScale");
   var combat=w.GetOrCreateSystemManaged<SwarmSimulationSystem>();
   var sim=w.GetOrCreateSystemManaged<GameplaySimulationSystem>();
   sim.PathBudget=budget;sim.BenchmarkNoField=!shared;
   var grid=new byte[4096];Array.Fill(grid,(byte)1);
   if(wall)for(int y=0;y<34;y++)grid[64*y+32]=0;
   combat.ConfigureGrid(0,new int2(64),1,grid);sim.ConfigureGrid(0,new int2(64),1,grid);
   var units=new Entity[n];var seen=new bool[n];
   float2 Pos(int i,int x)=>new float2(x+i%8+.5f,10.5f+i/8);
   for(int i=0;i<n;i++){
    units[i]=combat.CreateActorBody(i+1,Pos(i,4),.2f,100,0);
    sim.AttachActor(units[i],new GameplayActor{Kind=GameplayKind.Soldier,Speed=4});
   }
   w.SetTime(new TimeData(0,1f/60));sim.Update();
   for(int i=0;i<n;i++)sim.SetDestination(units[i],Pos(i,50),true);
   int pending=n;
   for(int tick=1;tick<=40 && pending>0;tick++){
    w.SetTime(new TimeData(tick/60.0,1f/60));
    long start=Stopwatch.GetTimestamp();sim.Update();
    double ms=(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency;
    var s=sim.LastPathStats;
    int count=0;
    for(int i=0;i<n;i++){
     if(seen[i]||w.EntityManager.GetComponentData<GameplayActor>(units[i]).PathDirty!=0)continue;
     var path=w.EntityManager.GetBuffer<GameplayWaypoint>(units[i]);
     if(path.Length==0||!math.all(path[path.Length-1].Position==Pos(i,50)))throw new Exception("Wrong goal");
     seen[i]=true;count++;
    }
    pending-=count;
    if(r>=0)log.AppendLine(FormattableString.Invariant($"{r},{order},{(wall?"wall":"open")},{n},{budget},{(shared?"C":"B")},{tick},{ms:F6},{count},{pending},{s.Fields},{s.Direct},{s.Searches}"));
   }
   if(pending!=0)throw new Exception("Timeout");
  }
  string file="Temp/ThesisScale-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".csv";
  File.WriteAllText(file,log.ToString());return file;
 }
}
