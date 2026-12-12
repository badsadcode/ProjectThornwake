using Godot;
using System.Linq;

partial class Land
{
    // Climate follows elevation: no snowfield habitat on low dry ground, mostly cold summits.
    public bool InspectClimate()
    {
        int low=0,lowCold=0,high=0,highCold=0;
        for(int i=-30;i<=30;i++) for(int j=-30;j<=30;j++)
        {
            double x=i*97, z=j*97;
            var sample=SampleDivide(x,z,false);
            if(sample.Water.Bank<0) continue;
            bool cold=Biome(x,z,sample.Water.Bank,sample.Height)==Region.Frostfell;
            if(sample.Height<25) { low++; if(cold) lowCold++; }
            if(sample.Height>190) { high++; if(cold) highCold++; }
        }
        GD.Print($"Wake climate {seed}: low ground {low} (cold {lowCold}), summits {high} (cold {highCold})");
        return low>0 && lowCold==0 && (high==0 || highCold*2>=high);
    }

    // For the forest benchmark: the 64 m tile within about 1.3 km whose 3x3 block holds the most
    // trees, counted from the tiles themselves (low-detail build), so it matches what is drawn.
    public (double X,double Z) DensestForest(double cx,double cz)
    {
        int ci=(int)System.Math.Floor(cx/Span), cj=(int)System.Math.Floor(cz/Span), r=20;
        var trees=new int[2*r+3,2*r+3];
        System.Threading.Tasks.Parallel.For(-r-1,r+2,i=>{ for(int j=-r-1;j<=r+1;j++)
            trees[i+r+1,j+r+1]=Make(new Cell(ci+i,cj+j,2)).Things.Count(t=>t.Kind<3); });
        (double,double) best=(cx,cz); int top=-1;
        for(int i=-r;i<=r;i++) for(int j=-r;j<=r;j++)
        {
            int sum=0;
            for(int a=-1;a<=1;a++) for(int b=-1;b<=1;b++) sum+=trees[i+r+1+a,j+r+1+b];
            if(sum>top) { top=sum; best=((ci+i+.5)*Span,(cj+j+.5)*Span); }
        }
        GD.Print($"Densest forest near {cx:F0},{cz:F0}: {top} trees in 3x3 tiles at {best.Item1:F0},{best.Item2:F0}");
        return best;
    }

    // Rivers are sized by catchment: narrow creeks near sources, broad rivers downstream.
    public bool InspectRiverWidths()
    {
        var widths=BasinAt(0,0).Channels.Where(c=>c!=null).SelectMany(c=>c).Select(r=>r.Width).ToArray();
        double narrow=widths.Min(), broad=widths.Max();
        GD.Print($"Wake rivers {seed}: half-width {narrow:F1} to {broad:F1} m");
        return narrow<=2.5 && broad>=6;
    }
}

partial class Land
{
    // Distant sectors must have finite positions and valid colours. One NaN colour becomes a
    // white firefly that bloom spreads into a glowing orb.
    public bool InspectSkyline(int cx,int cz,int radius)
    {
        int bad=0, negative=0, nan=0, badPos=0; string first=null;
        for(int i=-radius;i<=radius;i++) for(int j=-radius;j<=radius;j++)
        {
            var m=Skyline((cx/256+i)*256,(cz/256+j)*256);
            for(int k=0;k<m.points.Count;k++)
            {
                var c=m.colors[k]; var p=m.points[k];
                bool cn=float.IsNaN(c.R)||float.IsNaN(c.G)||float.IsNaN(c.B), cneg=c.R<0||c.G<0||c.B<0, pn=!p.IsFinite();
                if(cn) nan++; if(cneg) negative++; if(pn) badPos++;
                if((cn||cneg||pn) && bad++==0) first=$"sector {(cx/256+i)*256},{(cz/256+j)*256} point {p} colour {c}";
            }
        }
        GD.Print($"Skyline {seed} ({(wake?"wake":"old")}): NaN colours {nan}, negative {negative}, bad positions {badPos}"+(first!=null?$", first: {first}":""));
        return bad==0;
    }
}

public partial class Main
{
    // Sum of Headwaters 911 heights on a fixed grid. Existing saves depend on it: if this
    // changes, Headwaters geography moved. Make new terrain a new family instead.
    const double HeadwatersPrint=40009.182918958366;
    static double HeadwatersFingerprint()
    {
        var hw=new Land(911,atlas:true,divide:true,headwaters:true);
        double sum=0;
        for(int i=-12;i<=12;i++) for(int j=-12;j<=12;j++) sum+=hw.Height(i*173.5,j*161.25);
        return sum;
    }
    void TestWake()
    {
        if(frame==1600)
        {
            StartWorld(911,"wake");
            hero.Rotation=new(0,Mathf.Pi-data.Yaw,0);
            foreach(int id in new[]{911,1,73,314159,7777})
            {
                var wake=new Land(id,atlas:true,divide:true,headwaters:true,wake:true);
                Check(wake.InspectHeadwaters(),"Wake drainage "+id);
                Check(wake.InspectClimate(),"Wake climate follows elevation "+id);
            }
            Check(land.InspectRiverWidths(),"Wake rivers widen downstream");
            var river=land.Viewpoint(0);
            Check(land.InspectSkyline((int)river.X,(int)river.Z,8),"Wake distant landscape has valid colours");
            new Land(911,atlas:true,divide:true,headwaters:true).InspectSkyline((int)river.X,(int)river.Z,8); // comparison only
            double print=HeadwatersFingerprint();
            GD.Print("Headwaters fingerprint "+print.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
            Check(print==HeadwatersPrint,"existing Headwaters worlds keep their geography");
        }
        if(frame==1601 && StreamBusy) { frame--; return; }
        if(frame==1620)
        {
            Snapshot("Wake911");
            Check(!Blocked(data.X,data.Z) && land.Depth(data.X,data.Z)<0,"dry Wake landing");
            var point=land.Landing;
            var terrain=land.Height(data.X,data.Z);
            Save(); Begin(last);
            Check(land.Wake && land.Landing==point && land.Height(data.X,data.Z)==terrain,"Wake save round trip");
        }
        if(frame>=1640) TestSupport();
    }
}
