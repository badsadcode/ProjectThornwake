using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

// Frame-time benchmark: `--path . -- test bench`.
// A fixed walk, a fast survey flight and a low flight over open water on Wake seed 911
// (the default world), measured per frame. The water leg starts at the lake lookout, steers
// toward deeper water and keeps about 80% of the screen water, where refraction and foam cost most.
// Exits 1 when any budget below is exceeded, so it can guard every change.
// The previous Thornwake died of performance; this is the tripwire.
public partial class Main
{
    // Budgets in milliseconds. The first baseline (Tests/Baselines) ran at about 2.5 ms a frame
    // on an RTX 3080 at 720p. The budget keeps 60 fps with no hitch, leaving room for the
    // atmosphere work. Tighten as things get faster; loosen only as a recorded decision.
    static readonly (string Leg, double P95, double Worst)[] BenchBudget =
    [
        ("walk",   12, 33),
        ("flight", 12, 33),
        ("water",  12, 33),
        ("night",  12, 33),
        ("forest", 12, 33),
    ];

    const int BenchStart=5000, BenchFrames=600;
    readonly List<double> benchSamples=[];
    readonly Dictionary<string,double[]> benchResults=[];
    readonly List<(long Draws,long Objects,long Triangles)> benchRender=[];
    ulong benchLast;
    string benchLeg;

    void TestBench()
    {
        if(frame==BenchStart)
        {
            for(int k=0;k<assets.Length;k++)
                GD.Print($"TREE asset {k}: {((ArrayMesh)assets[k]).SurfaceGetArrayLen(0)/3} triangles");
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps=0;
            StartWorld(911,"wake"); // the default world for new players
        }
        // Each leg waits for streaming to settle, so we measure travel, not the initial load.
        switch(benchLeg)
        {
            case null when frame>BenchStart && !StreamBusy: BeginLeg("walk"); break;
            case "walk":
                data.X-=.58; // running pace, same as the older traverse checks
                if(Sample()) { EndLeg(); ToggleFlight(); altitude=land.Top(data.X,data.Z)+40; pitch=.2f; data.Yaw=-Mathf.Pi/2; benchLeg="settle flight"; }
                break;
            case "settle flight": if(!StreamBusy) BeginLeg("flight"); break;
            case "flight":
                data.X-=1.9; // Shift flight, about 115 m/s at 60 fps: the streaming worst case
                altitude=Math.Max(altitude,land.Top(data.X,data.Z)+40);
                if(Sample())
                {
                    EndLeg();
                    var lake=land.Viewpoint(1);
                    data.X=lake.X; data.Z=lake.Z; data.Yaw=lake.Yaw; pitch=.38f;
                    altitude=land.Top(data.X,data.Z)+5; benchLeg="settle water";
                }
                break;
            case "settle water": if(!StreamBusy) { BeginLeg("water"); overWater=0; } break;
            case "water":
                // Every 10 frames steer toward the deepest of five headings 40 m ahead.
                if(benchSamples.Count%10==0)
                {
                    float best=data.Yaw, deepest=float.NegativeInfinity;
                    for(int k=-2;k<=2;k++)
                    {
                        float yaw=data.Yaw+k*.22f;
                        float depth=land.Depth(data.X+Mathf.Sin(yaw)*40,data.Z-Mathf.Cos(yaw)*40)-Math.Abs(k)*.4f;
                        if(depth>deepest) { deepest=depth; best=yaw; }
                    }
                    data.Yaw=best;
                }
                data.X+=Mathf.Sin(data.Yaw)*.9; data.Z-=Mathf.Cos(data.Yaw)*.9;
                altitude=land.Top(data.X,data.Z)+5;
                if(land.Depth(data.X,data.Z)>.3f) overWater++;
                if(Sample())
                {
                    EndLeg();
                    Snapshot("BenchWater"); // after timing, so the capture does not count
                    Check(overWater>=BenchFrames*.6,$"water leg spent {100*overWater/BenchFrames}% over water (60% needed)");
                    // Night: every lamp on. A homestead (area lights) beside the nearest village (spots).
                    Spot village=default; double best=double.MaxValue;
                    int vi=(int)Math.Round(data.X/896), vj=(int)Math.Round(data.Z/487);
                    for(int i=-4;i<=4;i++) for(int j=-4;j<=4;j++)
                    {
                        var v=land.Village(vi+i,vj+j); if(v.Id==null) continue;
                        double d=Math.Pow(v.X-data.X,2)+Math.Pow(v.Z-data.Z,2); if(d<best) { best=d; village=v; }
                    }
                    data.Camp.Add(new Build(village.X+16,village.Z+4,3,data.Day));
                    data.X=village.X+4; data.Z=village.Z+78; data.Yaw=0; pitch=.08f; data.Hour=21.8f; storm=0;
                    altitude=land.Top(data.X,data.Z)+3; Rebuild(); benchLeg="settle night";
                }
                break;
            case "settle night": if(!StreamBusy) BeginLeg("night"); break;
            case "night":
                data.Z-=.1; data.Hour=21.8f; // a slow approach that keeps the lit village and homestead in view
                altitude=land.Top(data.X,data.Z)+3;
                if(Sample())
                {
                    EndLeg(); Snapshot("BenchNight");
                    // Forest: the densest woodland within 2 km of the landing, flown through at tree height.
                    forestCentre=land.DensestForest(data.X,data.Z);
                    ForestCircle(0); pitch=.06f; data.Hour=14; storm=0; benchLeg="settle forest";
                }
                break;
            case "settle forest": if(!StreamBusy) BeginLeg("forest"); break;
            case "forest":
                ForestCircle(benchSamples.Count/(float)BenchFrames); // one lap around the densest woods at tree height
                if(Sample()) { EndLeg(); Snapshot("BenchForest"); FinishBench(); }
                break;
        }
    }
    int overWater;
    (double X,double Z) forestCentre;
    void ForestCircle(float lap)
    {
        float a=lap*Mathf.Tau;
        data.X=forestCentre.X+70*Mathf.Sin(a); data.Z=forestCentre.Z+70*Mathf.Cos(a);
        data.Yaw=a-Mathf.Pi*.5f-.35f; // along the circle, turned slightly toward its centre
        altitude=land.Top(data.X,data.Z)+15; // just over the canopy
    }

    bool StreamBusy => pending.Count+queue.Count+distantQueue.Count+distantJobs.Count>0;

    void BeginLeg(string leg) { benchLeg=leg; benchSamples.Clear(); benchRender.Clear(); benchLast=Time.GetTicksUsec(); }

    bool Sample()
    {
        ulong now=Time.GetTicksUsec();
        benchSamples.Add((now-benchLast)/1000.0);
        benchRender.Add(((long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),
            (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalObjectsInFrame),
            (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)));
        benchLast=now;
        return benchSamples.Count>=BenchFrames;
    }

    void EndLeg()
    {
        var s=benchSamples.OrderBy(v=>v).ToArray();
        double P(double q)=>s[Math.Min(s.Length-1,(int)(q*s.Length))];
        benchResults[benchLeg]=[s.Average(),P(.5),P(.95),P(.99),s[^1],s.Count(v=>v>33.4),
            benchRender.Average(r=>r.Draws),benchRender.Average(r=>r.Objects),benchRender.Average(r=>r.Triangles)];
        benchLeg=null;
    }

    void FinishBench()
    {
        var lines=new List<string>();
        foreach(var (leg,p95,worst) in BenchBudget)
        {
            var r=benchResults[leg];
            string line=string.Create(CultureInfo.InvariantCulture,$"{leg,-7} avg {r[0],6:F2}  p50 {r[1],6:F2}  p95 {r[2],6:F2}  p99 {r[3],6:F2}  worst {r[4],7:F2}  hitches>33ms {r[5]}  draws {r[6]:F0}  objects {r[7]:F0}  triangles {r[8]/1e6:F2}M");
            GD.Print("BENCH ",line); lines.Add(line);
            Check(r[2]<=p95,$"{leg} p95 {r[2]:F1} ms within {p95} ms");
            Check(r[4]<=worst,$"{leg} worst frame {r[4]:F1} ms within {worst} ms");
        }
        string folder=ProjectSettings.GlobalizePath(OS.HasFeature("editor")?"res://Artifacts/Logs/":"user://verification/");
        System.IO.Directory.CreateDirectory(folder);
        System.IO.File.WriteAllLines(folder+"bench-latest.txt",
            [$"{DateTime.Now.ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture)} {RenderingServer.GetVideoAdapterName()} {DisplayServer.WindowGetSize()}",..lines]);
        GetTree().Quit(fail?1:0);
    }
}
