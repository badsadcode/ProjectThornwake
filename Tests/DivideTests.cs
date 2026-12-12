using Godot;
using System;
using static System.Math;
partial class Land
{
    public bool InspectDivide()
    {
        var b=BasinAt(0,0);
        int broken=0, segments=0, low=0, high=0, dry=0, widest=0;
        double max=0;
        for(int k=0;k<b.Down.Length;k++)
        {
            max=Max(max,b.Bed[k]);
            int d=b.Down[k];
            if(b.Bed[k]>110) high++;
            if(b.Bed[k]>b.Surface[k]) dry++;
            if(b.Bed[k]>b.Surface[k]+1 && b.Bed[k]<55) low++;
            if(d<0) continue;
            if(b.Spill[k]<b.Spill[d] || b.Area[k]>=b.Area[d]) broken++;
            if(b.Area[k]<13 || b.Spill[k]<=0) continue;
            widest=Max(widest,b.Area[k]);
            segments++;
            for(int t=0;t<=64;t+=8)
            {
                double x=(k%Row-64)*64+t*(d%Row-k%Row);
                double z=(k/Row-64)*64+t*(d/Row-k/Row);
                var p=Unwarp(x,z);
                if(Depth(p.X,p.Z)<.25) broken++;
            }
        }
        GD.Print($"Divide seed {seed}, peak {max:F1}, dry {dry}, lowland {low}, high {high}, channels {segments}, junctions {b.Junctions.Count}, lake cells {b.Lakes.Count}, largest catchment {widest}, gaps {broken}");
        return broken==0 && segments>0 && low>0 && high>0;
    }
}
public partial class Main
{
    void StartDivide(int seed)
    {
        Reset(new Journey { Seed=seed, Hour=15 },atlas:true,fresh:true,divide:true);
        hero.Rotation=new(0,Mathf.Pi-data.Yaw,0);
        last=$"divide-{seed}-32.json";
        Check(land.InspectDivide(),"downhill drainage and submerged channel centres");
    }
    void TestDivide()
    {
        if(frame==1042)
        {
            StartDivide(911);
            foreach(int id in new[]{1,73,314159,7777})
                Check(new Land(id,atlas:true,divide:true).InspectDivide(),"regional drainage "+id);
        }
        if(frame is 1044 or 1061 or 1081 or 1101 or 1121 or 1141 or 1161 &&
           pending.Count+queue.Count+distantQueue.Count+distantJobs.Count>0) { frame--; return; }
        if(frame==1060)
        {
            Snapshot("Divide911");
            Check(!Blocked(data.X,data.Z) && land.Depth(data.X,data.Z)<0,"dry Divide landing");
            ToggleFlight(); SurveyRiver(); watch=true; data.Hour=16.48f;
        }
        if(frame==1080) { Snapshot("Valley"); SurveyRiver(); }
        if(frame==1100) { Snapshot("Basin"); SurveyRiver(); }
        if(frame==1120) { Snapshot("Forks"); SurveyRiver(); pitch=.29f; data.Hour=17.33f; }
        if(frame==1140) { Snapshot("Ranges"); StartDivide(1729); }
        if(frame==1160)
        {
            Snapshot("Divide1729");
            var point=land.Landing;
            var terrain=land.Height(data.X,data.Z);
            Save(); Begin(last);
            Check(land.Divide && land.Landing==point && land.Height(data.X,data.Z)==terrain,"Divide save round trip");
            var huge=new Land(73,atlas:true,divide:true);
            double edge=2047991;
            Check(float.IsFinite(huge.Height(edge,-edge)) && huge.Height(edge,-edge)==new Land(73,atlas:true,divide:true).Height(edge,-edge),"continental Divide repeatability");
        }
        if(frame==1162) startTime=Time.GetTicksMsec();
        if(frame>=1162 && frame<1462) data.X-=.58;
        if(frame==1462)
        {
            GD.Print("Divide traverse, 300 frames, ms ",Time.GetTicksMsec()-startTime);
        }
        if(frame>=1462) TestHeadwaters();
    }
}
