using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Reference shot board: `--path . -- test look [family]`, family = headwaters (default) or wake.
// Captures the same views of seeds 911 and 1729 so visual changes are judged side by side.
// Shots land in Artifacts/Captures as view<family>-<seed>-<name>.png.
public partial class Main
{
    const int LookStart=9000;
    readonly Queue<(string Name,Action Setup)> lookShots=new();
    string lookFamily, lookCurrent;
    int lookSettle;

    void TestLook()
    {
        if(frame==LookStart)
        {
            var args=OS.GetCmdlineUserArgs();
            lookFamily=args.Contains("wake")?"wake":"headwaters";
            ui.Visible=false;
            foreach(int seed in new[]{911,1729}) QueueLook(seed);
        }
        if(lookCurrent!=null)
        {
            if(StreamBusy) { lookSettle=0; return; }
            if(++lookSettle<12) return; // let fades, shadows and LOD swaps finish
            Snapshot($"{lookFamily}-{lookCurrent}");
            GD.Print("LOOK ",lookFamily,"-",lookCurrent);
            lookCurrent=null;
        }
        if(lookShots.Count==0) { GetTree().Quit(fail?1:0); return; }
        var (name,setup)=lookShots.Dequeue();
        setup(); lookCurrent=name; lookSettle=0;
    }

    void QueueLook(int seed)
    {
        void View(int index,float lift,float tilt)
        {
            var v=land.Viewpoint(index);
            data.X=v.X; data.Z=v.Z; data.Yaw=v.Yaw;
            altitude=land.Top(data.X,data.Z)+lift; pitch=tilt; map=false;
        }
        lookShots.Enqueue(($"{seed}-ground",()=>
        {
            if(Flying) ToggleFlight();
            StartWorld(seed,lookFamily);
            hero.Rotation=new(0,Mathf.Pi-data.Yaw,0);
        }));
        string[] names=["river","lake","fork","summit"];
        for(int i=0;i<4;i++)
        {
            int index=i;
            lookShots.Enqueue(($"{seed}-{names[i]}",()=>{ if(!Flying) ToggleFlight(); data.Hour=15; View(index,124,.49f); }));
        }
        lookShots.Enqueue(($"{seed}-lakeshore",()=>View(1,26,.28f)));
        lookShots.Enqueue(($"{seed}-riverside",()=>View(0,14,.2f)));
        lookShots.Enqueue(($"{seed}-wading",()=>{ data.Hour=15; View(0,3.2f,.42f); }));
        lookShots.Enqueue(($"{seed}-eyelevel",()=>View(0,1.7f,.04f)));
        lookShots.Enqueue(($"{seed}-rain",()=>{ data.Hour=14; storm=1; View(0,9,.3f); }));
        lookShots.Enqueue(($"{seed}-dawn",()=>{ storm=0; data.Hour=6.7f; View(0,30,.12f); }));
        lookShots.Enqueue(($"{seed}-dusk",()=>{ data.Hour=17.7f; View(2,60,.22f); }));
    }

    void StartWorld(int seed,string family)
    {
        bool wake=family=="wake";
        Reset(new Journey { Seed=seed, Hour=15 },atlas:true,fresh:true,divide:true,headwaters:true,wake:wake);
        last=$"{family}-{seed}-32.json";
    }
}
