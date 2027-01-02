using System;
using System.Text;
using System.IO;
using System.Linq;
using RTS.ProceduralGeneration;
public static class ThesisMaps {
    public static string Run() {
        var g = new ProceduralMapGenerator();
        var rows = new StringBuilder("seed,width,height,attempt,valid,same,gateways,grass,water,trees,gold,sheep,max_path,regions,connections\n");
        for(int seed=0;seed<100;seed++) {
            var s = new MapGenerationSettingsData { Seed=seed, Preset=MapLayoutPreset.FourFrontiers };
            if(!g.TryGenerate(s,out var a,out var e) || !g.TryGenerate(s,out var b,out e))
                throw new Exception("seed="+seed+" "+e);
            bool same = a.Terrain.SequenceEqual(b.Terrain) && a.Reserved.SequenceEqual(b.Reserved)
                && a.Resources.SequenceEqual(b.Resources) && a.Layout.RegionIds.SequenceEqual(b.Layout.RegionIds)
                && a.Layout.Routes.SequenceEqual(b.Layout.Routes) && a.Layout.Gateways.SequenceEqual(b.Layout.Gateways);
            var v=a.Validation;
            rows.AppendLine($"{seed},{a.Width},{a.Height},{a.Attempt},{ProceduralMapGenerator.ValidateStrategicMap(s,a).IsValid},{same},{v.ReachableGateways},{v.GrassCells},{v.WaterCells},{v.TreeCount},{v.GoldCount},{v.SheepCount},{v.MaxResourcePathDistance},{a.Layout.Regions.Length},{a.Layout.Connections.Length}");
        }
        var file="Temp/ThesisMaps-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".csv";
        File.WriteAllText(file,rows.ToString());
        return file;
    }
}
