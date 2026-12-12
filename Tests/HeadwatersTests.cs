using Godot;
using System.Linq;

partial class Land
{
    public bool InspectHeadwaters()
    {
        var b=BasinAt(0,0);
        int broken=0,dry=0;
        for(int k=0;k<b.Down.Length;k++)
        {
            int m=b.Down[k];
            if(b.Bed[k]>0 && (m<0 || b.Area[m]<=b.Area[k] || b.Spill[m]>=b.Spill[k])) broken++;
        }
        foreach(var lake in b.Lakes.GroupBy(k=>b.LakeId[k]))
            if(lake.Any(k=>b.Surface[k]!=b.Surface[lake.First()])) broken++;
        var edges=b.Channels.Where(c=>c!=null).SelectMany(c=>c).Distinct().ToArray();
        foreach(var r in edges)
        {
            var p=Unwarp((r.X+r.Dx*.5-64)*64,(r.Z+r.Dz*.5-64)*64);
            if(!(Depth(p.X,p.Z)>.1)) dry++;
            if(r.Fall<0) broken++;
        }
        foreach(int k in b.Lakes)
        {
            if(b.Surface[k]-b.Bed[k]<4) continue;
            var p=Unwarp((k%Row-64)*64,(k/Row-64)*64);
            var water=Water(p.X,p.Z,true);
            if(water.Flow!=Vector2.Zero || System.Math.Abs(water.Level-b.Surface[k])>.001)
            {
                GD.Print($"Lake {k} expected {b.Surface[k]}, got {water.Level} flow {water.Flow} bed {b.Bed[k]}");
                broken++;
            }
        }
        GD.Print($"Headwaters {seed}, edges {edges.Length}, lake cells {b.Lakes.Count}, forks {b.Junctions.Count}, dry {dry}, routing errors {broken}");
        return broken+dry==0 && edges.Length>0 && b.Lakes.Count<=b.Bed.Count(v=>v>0)*.03;
    }
}

public partial class Main
{
    void StartHeadwaters(int seed)
    {
        Reset(new Journey { Seed=seed, Hour=15 },atlas:true,fresh:true,divide:true,headwaters:true);
        hero.Rotation=new(0,Mathf.Pi-data.Yaw,0);
        last=$"headwaters-{seed}-32.json";
        Check(land.InspectHeadwaters(),"Headwaters drainage "+seed);
    }
    void TestHeadwaters()
    {
        if(frame==1462)
        {
            StartHeadwaters(911);
            foreach(int id in new[]{1,73,314159,7777})
                Check(new Land(id,atlas:true,divide:true,headwaters:true).InspectHeadwaters(),"Headwaters drainage "+id);
        }
        if(frame is 1464 or 1481 or 1501 or 1521 or 1541 or 1561 &&
           pending.Count+queue.Count+distantQueue.Count+distantJobs.Count>0) { frame--; return; }
        if(frame==1480)
        {
            Snapshot("Headwaters911");
            Check(!Blocked(data.X,data.Z) && land.Depth(data.X,data.Z)<0,"dry Headwaters landing");
            ToggleFlight(); SurveyRiver(); watch=true; data.Hour=16.48f;
        }
        if(frame==1500) { Snapshot("NewValley"); SurveyRiver(); }
        if(frame==1520) { Snapshot("NewBasin"); SurveyRiver(); }
        if(frame==1540)
        {
            Snapshot("NewForks");
            var old=new Land(911,atlas:true,divide:true);
            var view=old.Viewpoint(2);
            data.X=view.X; data.Z=view.Z; data.Yaw=view.Yaw;
            altitude=old.Top(data.X,data.Z)+124; pitch=.49f;
        }
        if(frame==1560) { Snapshot("OldForksRevisited"); StartHeadwaters(1729); }
        if(frame==1580)
        {
            Snapshot("Headwaters1729");
            var point=land.Landing;
            var terrain=land.Height(data.X,data.Z);
            Save(); Begin(last);
            Check(land.Headwaters && land.Landing==point && land.Height(data.X,data.Z)==terrain,"Headwaters save round trip");
            GetTree().Quit(fail?1:0);
        }
    }
}
