using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

// Frame-time benchmark: `--path . -- test bench`.
// A fixed walk and a fast survey flight over Wake seed 911 (the default world), measured per frame.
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
    ];

    const int BenchStart=5000, BenchFrames=600;
    readonly List<double> benchSamples=[];
    readonly Dictionary<string,double[]> benchResults=[];
    ulong benchLast;
    string benchLeg;

    void TestBench()
    {
        if(frame==BenchStart)
        {
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps=0;
            StartWorld(911,"wake"); // the default world for new players
        }
        // Let streaming settle before each leg so we measure travel, not the initial load.
        if(frame is BenchStart+1 or BenchStart+BenchFrames+3 && StreamBusy) { frame--; return; }
        if(frame==BenchStart+2) BeginLeg("walk");
        else if(benchLeg=="walk")
        {
            data.X-=.58; // running pace, same as the older traverse checks
            if(Sample()) { EndLeg(); ToggleFlight(); altitude=land.Top(data.X,data.Z)+40; pitch=.2f; data.Yaw=-Mathf.Pi/2; }
        }
        if(frame==BenchStart+BenchFrames+4) BeginLeg("flight");
        else if(benchLeg=="flight")
        {
            data.X-=1.9; // Shift flight, about 115 m/s at 60 fps: the streaming worst case
            altitude=Math.Max(altitude,land.Top(data.X,data.Z)+40);
            if(Sample()) { EndLeg(); FinishBench(); }
        }
    }

    bool StreamBusy => pending.Count+queue.Count+distantQueue.Count+distantJobs.Count>0;

    void BeginLeg(string leg) { benchLeg=leg; benchSamples.Clear(); benchLast=Time.GetTicksUsec(); }

    bool Sample()
    {
        ulong now=Time.GetTicksUsec();
        benchSamples.Add((now-benchLast)/1000.0);
        benchLast=now;
        return benchSamples.Count>=BenchFrames;
    }

    void EndLeg()
    {
        var s=benchSamples.OrderBy(v=>v).ToArray();
        double P(double q)=>s[Math.Min(s.Length-1,(int)(q*s.Length))];
        benchResults[benchLeg]=[s.Average(),P(.5),P(.95),P(.99),s[^1],s.Count(v=>v>33.4)];
        benchLeg=null;
    }

    void FinishBench()
    {
        var lines=new List<string>();
        foreach(var (leg,p95,worst) in BenchBudget)
        {
            var r=benchResults[leg];
            string line=string.Create(CultureInfo.InvariantCulture,$"{leg,-7} avg {r[0],6:F2}  p50 {r[1],6:F2}  p95 {r[2],6:F2}  p99 {r[3],6:F2}  worst {r[4],7:F2}  hitches>33ms {r[5]}");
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
