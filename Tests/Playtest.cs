using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static Shape;
using V = Godot.Vector3;
public partial class Main
{
    static string CapturePath(string id)
    {
        string folder = ProjectSettings.GlobalizePath(OS.HasFeature("editor") ? "res://Artifacts/Captures/" : "user://verification/");
        System.IO.Directory.CreateDirectory(folder);
        return folder+"view"+id+".png";
    }
    void Test()
    {
        if (pending.Count + queue.Count > 0 && frame == 0) return;
        frame++;
        if(frame==1 && OS.GetCmdlineUserArgs().Contains("v2probe")) { V2Probe(); GetTree().Quit(0); return; }
        if(frame==1 && OS.GetCmdlineUserArgs().Contains("bench"))
        {
            Mode("play"); frame=BenchStart; TestBench(); return;
        }
        // Only the requested mode runs, so a test that overruns its frames cannot fall into another.
        if(frame>BenchStart && frame<LookStart) { if(OS.GetCmdlineUserArgs().Contains("bench")) TestBench(); else { Check(false,"test overran its frames"); GetTree().Quit(1); } return; }
        if(frame==1 && OS.GetCmdlineUserArgs().Contains("look"))
        {
            Mode("play"); frame=LookStart; TestLook(); return;
        }
        if(frame>LookStart) { if(OS.GetCmdlineUserArgs().Contains("look")) TestLook(); else { Check(false,"test overran its frames"); GetTree().Quit(1); } return; }
        if(frame==1 && OS.GetCmdlineUserArgs().Contains("headwaters"))
        {
            Mode("play"); frame=1462; TestHeadwaters(); return;
        }
        if(frame==1 && OS.GetCmdlineUserArgs().Contains("divide"))
        {
            Mode("play"); frame=1042; TestDivide(); return;
        }
        if (frame == 15 || frame == 45 || frame == 75)
        {
            GetViewport().GetTexture().GetImage().SavePng(CapturePath(frame.ToString()));
            GD.Print("frame ", frame, " fps ", Engine.GetFramesPerSecond(), " position ", hero.Position, " camera ", cam.Position, " actor ", Find<MeshInstance3D>(hero).GetAabb());
        }
        if (frame == 16) { Mode("play"); hero.Rotation = new(0, Mathf.Pi - data.Yaw, 0); }
        if (frame == 46) { data.X = land.River(-66) + 28; data.Z = -51; data.Hour = 18.45f; }
        if (frame == 55) traderSpot = keeper.Position;
        if (frame == 73) Check(keeper.Visible && traderSpot == keeper.Position && anim.HasAnimation("Walk") && anim.HasAnimation("Run"), "stationary trader and regular clips");
        if (frame == 76)
        {
            last = "reach-1729-32.json";
            var log = Nearby(-36, 6, 40).First(s => s.Kind < 3);
            focus = log; action = 0; prey = null; Use();
            Check(data.Wood == 5 && data.Taken.Contains(log.Id), "tree harvest");
            data.X = -36; data.Z = 6; data.Yaw = 0; Camera(0);
            data.Wood = 26; data.Stone = 10; plan = 1; Interact();
            Check(valid, "starting meadow accepts a shelter");
            if (!valid) { GetTree().Quit(1); return; }
            Place(); Interact(); Upgrade(); Interact(); Upgrade(); Interact(); Rest(); Save();
            Check(data.Camp.Count == 1 && data.Camp[0].Tier == 3 && data.Wood == 0 && data.Stone == 0, "build and upgrade costs");
            Begin(last);
            Check(data.Camp[0].Tier == 3 && data.Day == 2 && data.Taken.Contains(log.Id), "reload home, day and stump");
            data.X = -36; data.Z = 10; data.Yaw = 0; data.Hour = 18.23f;
        }
        if (frame == 77 && pending.Count + queue.Count > 0) { frame--; return; }
        if (frame == 99)
        {
            Snapshot("Home");
            data.X = -36; data.Z = 4; Camera(0); Interact();
            int before = data.Food;
            _Input(new InputEventKey { Pressed = true, Keycode = Key.G });
            Interact(); _Input(new InputEventKey { Pressed = true, Keycode = Key.G });
            Check(data.Food == before + 3, "one porch harvest per day");
            data.Raw = 1; action = 0; Use();
            Check(data.Food == before + 5 && data.Raw == 0, "hearth cooking");
            data.Z = 10;
        }
        if (frame >= 100 && frame < 400)
        {
            if (frame == 100) { data.Hour = 13; data.Yaw = -Mathf.Pi / 2; startTime = Time.GetTicksMsec(); hero.Rotation = new(0, -Mathf.Pi / 2, 0); }
            data.X -= .58;
            if (frame % 50 == 0) GD.Print("crossing ", frame, " fps ", Engine.GetFramesPerSecond(), " tiles ", loaded.Count, " queue ", queue.Count);
            if (frame == 180) Snapshot("Forest");
        }
        if (frame == 400)
        {
            GD.Print("300 frame crossing, ms ", Time.GetTicksMsec() - startTime);
            Reset(new Journey { X = 2047991.38, Z = -2047998.7, Size = 4096, Seed = 911 });
        }
        if (frame == 401 && pending.Count + queue.Count > 0) { frame--; return; }
        if (frame == 414) map = true;
        if (frame == 420)
        {
            Check(loaded.Count == 441 && hero.Position.Length() < 300 && float.IsFinite(hero.Position.Y), "4096 km corner stream and origin");
            Check(new Land(911).Height(data.X, data.Z) == land.Height(data.X, data.Z), "seed repeatability");
            Reset(new Journey { Hour = 15.8f });
            last = "reach-1729-32.json";
        }
        if (frame is 421 or 452 or 483 or 514 && pending.Count + queue.Count > 0) { frame--; return; }
        if (frame == 422)
        {
            var areas = new HashSet<Region>();
            for (int x = -1600; x < 1600; x += 50) for (int z = -1600; z < 1600; z += 50)
            {
                if (land.Bank(x, z) < 25) continue;
                var area = land.RegionAt(x, z);
                if (areas.Add(area)) GD.Print(area, " ", x, " ", z);
            }
            Check(areas.Count == 6, "regional diversity");
            Check(land.Bank(-128, -296) < 0 && land.Bank(-69, -302) > 0, "lake and island");
            _Input(new InputEventKey { Pressed = true, Keycode = Key.F6 });
            data.Yaw = 0; pitch = .73f; altitude = 154; data.Z = -89;
        }
        if (frame == 450) Snapshot("Lake");
        if (frame == 451) { data.X = 799; data.Z = 437; pitch = 1.13f; altitude = 280; }
        if (frame == 480) Snapshot("Survey");
        if (frame == 482)
        {
            Save(); var read = System.Text.Json.JsonSerializer.Deserialize<Journey>(System.IO.File.ReadAllText(path + last));
            Check(Flying && read.X == -36 && read.Z == 6 && ox > 384, "flight origin shift and save isolation");
            _Input(new InputEventKey { Pressed = true, Keycode = Key.F6 });
            Check(!Flying && data.X == -36 && data.Z == 6 && hero.Visible, "return to Alden");
        }
        if (frame == 495)
        {
            bool downhill = true, wet = true;
            foreach (int seed in new[] { 1, 73, 911, 1729, 7777, 997313 })
            {
                Land testLand = new(seed); float previous = 100;
                for (int z = 436; z >= -210; z--)
                {
                    double x = testLand.StreamX(z); float l = testLand.Level(x, z);
                    downhill &= l <= previous + .001; wet &= testLand.Depth(x, z) > .05;
                    previous = l;
                }
            }
            Check(downhill && wet, "six connected downhill river profiles");
            data.Hour = 15.3f; _Input(new InputEventKey { Pressed = true, Keycode = Key.F6 }); SurveyRiver();
        }
        if (frame is 496 or 517 or 539 or 566 && pending.Count + queue.Count > 0) { frame--; return; }
        if (frame == 515) Snapshot("Rapids");
        if (frame == 516) SurveyRiver();
        if (frame == 537) Snapshot("Tarn");
        if (frame == 538) SurveyRiver();
        if (frame == 559) Snapshot("Fork");
        if (frame == 565)
        {
            Reset(new Journey { Z = 436, X = land.StreamX(436), Hour = 15 });
        }
        if (frame == 585)
        {
            Check(anim.CurrentAnimation == "Swim" && Math.Abs(hero.Position.Y - 54.03) < .1, "Alden swims on the raised lake");
            Snapshot("Swim");
            data.X = land.StreamX(120); data.Z = 120;
            Move(.05f);
            Check(data.Z < 120 && land.Depth(data.X, data.Z) > 1, "river current carries the swimmer downstream");
            Reset(new(), false, false);
            Check(!land.Highlands && land.Level(0, 200) == 0, "wilderness generation preserved");
            Reset(new(), true);
        }
        if (frame == 603 && pending.Count + queue.Count > 0) { frame--; return; }
        if (frame == 603)
        {
            Check(land.Classic && land.Height(-36, 6) == 8.404568f, "original valley compatible");
            Reset(new Journey { Hour = 15 });
            ToggleFlight(); SurveyAlden(); watch = true; data.Hour = 16.4f;
        }
        if (frame == 605 && pending.Count + queue.Count > 0) { frame--; return; }
        if (frame == 624)
        {
            Snapshot("Alden");
            data.Hour = 18.25f;
        }
        if (frame == 635)
        {
            Snapshot("AldenDusk");
            var (x,z) = land.Summit;
            Check(monument.Visible && Blocked(x,z) && !data.WayfarerMark, "monument streamed and protected");
            ToggleFlight();
            Check(!monument.Visible && !data.WayfarerMark, "survey leaves discovery untouched");
            data.X = x; data.Z = z-3; data.Hour = 16.4f; Stream();
        }
        if (frame == 636 && pending.Count + queue.Count > 0) { frame--; return; }
        if (frame == 637) _Input(new InputEventKey { Pressed = true, Keycode = Key.E });
        if (frame == 646)
        {
            var (x,z) = land.Summit;
            Snapshot("Inscription");
            Check(readingPlaque && !hero.Visible && data.WayfarerMark, "inspect plaque on foot");
            _Input(new InputEventKey { Pressed = true, Keycode = Key.E });
            Camera(0);
            Check(!readingPlaque && hero.Visible && data.Z == z-3, "return to walking camera");
            var restored = System.Text.Json.JsonSerializer.Deserialize<Journey>(System.Text.Json.JsonSerializer.Serialize(data));
            Reset(restored);
            Check(restored.WayfarerMark && land.Summit == (x,z) && monument.Visible, "saved seal and summit");
            foreach (int size in new[]{8,32,4096})
            {
                var world = new Land(1729);
                world.ChooseSummit(new Journey { Size = size });
                var p = world.Summit;
                Check((size != 32 || p == (x,z)) && Math.Max(Math.Abs(p.X),Math.Abs(p.Z)) < size*500 && world.Depth(p.X,p.Z)<-4, $"dry summit within {size} km world");
            }
            Reset(new Journey { Z = 436, X = land.StreamX(436), Yaw=0, Hour=16 });
            last="reach-1729-32.json";
        }
        if(frame==647 && pending.Count+queue.Count>0) { frame--; return; }
        if(frame==648) TestJoinery();
        if(frame==649 && pending.Count+queue.Count>0) { frame--; return; }
        if(frame==650)
        {
            creative=true; // reloading the world reset it; these are geometry checks (see TestJoinery)
            _Input(new InputEventKey { Pressed=true, Keycode=Key.B });
            _Input(new InputEventKey { Pressed=true, Keycode=Key.Key6 });
        }
        if(frame==659)
        {
            Snapshot("Workshop");
            Check(workshop && ghost.Visible && snapped && selected==Part.Get("window"), "live snapping preview after reload");
            _Input(new InputEventKey { Pressed=true, Keycode=Key.Tab });
            Check(choosing && groups.SelectMany(g=>g).Distinct().Count()==Part.All.Count,"catalogue shows every piece");
        }
        if(frame==664)
        {
            Snapshot("Catalogue");
            ui.Choose(new Vector2(192,658)); ui.Choose(new Vector2(300,749));   // the Floors tab, then its second card (slats)
            Check(!choosing && selected==Part.Get("slats"),"select floor variation by picture");
            for(int i=0;i<9;i++) _Input(new InputEventMouseButton { Pressed=true,ButtonIndex=MouseButton.WheelUp,CtrlPressed=true });
            _Input(new InputEventMouseMotion { Relative=new Vector2(0,-1000) }); Camera(0);
            Check(!hero.Visible && -cam.GlobalBasis.Z.Y>.9999 && twist==0,"first person vertical building");
            var beam=new Timber(Part.Get("beam"),data.X,hero.Position.Y+3.4f,data.Z,0);
            data.Pieces.Add(beam); StreamTimber(); Preview();
            int before=data.Pieces.Count;
            _Input(new InputEventMouseButton { Pressed=true,ButtonIndex=MouseButton.Left });
            Check(snapped && aimed==beam && data.Pieces.Count==before+1 && Math.Abs(target.Y-beam.Y)<.01f,"snap slatted panel onto overhead beam");
            _Input(new InputEventMouseButton { Pressed=true,ButtonIndex=MouseButton.WheelDown,CtrlPressed=true });
            Check(zoom>0,"return from first person");
            Reset(new Journey { Seed=1729, Hour=15 },atlas:true,fresh:true);
        }
        if(frame is 665 or 681 && pending.Count+queue.Count>0) { frame--; return; }
        if(frame is 668 or 689 or 708 && (distantQueue.Count+distantJobs.Count+queue.Count+pending.Count)>0) { frame--; return; }
        if(frame==680)
        {
            Snapshot("Atlas1729");
            Check(land.Depth(data.X,data.Z)<0 && !Blocked(data.X,data.Z),"dry clear atlas start");
            var first=land.Landing;
            var repeat=new Land(1729,atlas:true); repeat.FindLanding();
            Check(first==repeat.Landing && repeat.Height(data.X,data.Z)==land.Height(data.X,data.Z),"atlas repeatability");
            Reset(new Journey { Seed=911, Hour=15 },atlas:true,fresh:true);
            Check(land.Landing!=first && land.Depth(data.X,data.Z)<0,"distinct landing by seed");
        }
        if(frame==696)
        {
            Snapshot("Atlas911");
            var point=land.Landing;
            var alternate=new Land(1729,atlas:true);
            int changes=0;
            for(int i=-400;i<=400;i+=50)
                if(Math.Abs(land.Height(i,0)-alternate.Height(i,0))>3) changes++;
            Check(changes>=6, "seed changes terrain at fixed coordinates");
            Check(skyline.Count==farWanted.Count && skyline.Count>150,"distant terrain ring complete");
            last="atlas-911-32.json"; Save(); Begin(last);
            Check(land.Atlas && point==land.Landing && data.X==point.X && data.Z==point.Z,"load original atlas landing");
            ToggleFlight(); SurveyRiver(); watch=true; data.Hour=17.24f; pitch=.32f; altitude=172;
        }
        if(frame==723)
        {
            Snapshot("Uplands");
            data.Yaw=Mathf.Pi*.64f; pitch=.056f; altitude=126; data.Hour=17.66f;
        }
        if(frame==735)
        {
            Snapshot("Evening");
            quality=false;
        }
        if(frame==740)
        {
            Check(skyline.Count<125 && skyline.Count>0,"performance mode reduces horizon work");
            quality=true; ToggleFlight(); data.Yaw=-Mathf.Pi/2; pitch=.09f;
        }
        if(frame==741 && pending.Count+queue.Count+distantQueue.Count+distantJobs.Count>0) { frame--; return; }
        if(frame==742) { startTime=Time.GetTicksMsec(); crossingWorst=0; }
        if(frame>=742 && frame<1042)
        {
            data.X-=.58;
            ulong now=Time.GetTicksMsec();
            if(frame>742) crossingWorst=Math.Max(crossingWorst,now-lastSample);
            lastSample=now;
        }
        if(frame==1042)
        {
            GD.Print("Atlas forest traverse, 300 frames, ms ",Time.GetTicksMsec()-startTime," slowest frame ms ",crossingWorst);
            Check(hero.Position.IsFinite() && skyline.Count>150 && loaded.Count>=400,"atlas crossing keeps near and distant terrain");
        }
        if(frame>=1042)
        {
            TestDivide();
        }
    }
    bool fail;
    ulong startTime, lastSample, crossingWorst;
    void Snapshot(string id) => GetViewport().GetTexture().GetImage().SavePng(CapturePath(id));
    void Check(bool success, string label)
    {
        GD.Print(success ? "PASS " : "FAIL ", label); fail |= !success;
    }
}

