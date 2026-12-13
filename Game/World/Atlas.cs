using Godot;
using static System.Math;

// The atlas is a separate generation so all earlier elevations and object IDs stay valid.
partial class Land
{
    public bool Atlas => atlas;
    double RidgeLine(double x,double z) => 16*(Noise(x,z,76)-.5);
    public (int X,int Z,float Yaw) Landing { get; private set; }

    // Long folds set the orientation of ranges. Successively finer displacements
    // cut saddles and side valleys without making the whole surface craggy.
    float AtlasHeight(double x,double z,Channel channel)
    {
        double bank=channel.Bank;
        double warp=Noise(x+154,z-804,374)-.5;
        double u=.82*x+.572*z+warp*309;
        double v=.82*z-.572*x+119*(Noise(x,z+600,240)-.5);
        double upland=S((Noise(u-894,v,1090)-.26)*2.02);
        double fold=Noise(u*1.35,v*.47,463);
        double ridge=1-Abs(2*fold-1);
        double gully=Abs(Noise(u,v,102)*2-1);
        double spurs=Noise(u+80,v-180,206);
        double relief=16+upland*(48+ridge*ridge*(87+116*spurs));
        double runoff=1-.53*Pow(1-gully,3)*S(upland*2);
        double wash=S(bank/(91+upland*114));
        double terrace=S(bank/29)*(1+Noise(x,z,36)*4)+Min(2.4,bank*.25);
        double foothills=wash*relief*runoff;
        double scree=S(bank/42)*(Noise(x,z,14)-.5)*(1.7+4*upland);
        return (float)(terrace+foothills+scree)+channel.Level;
    }

    public (double X,double Z,float Yaw) Viewpoint(int index)
    {
        if(islesViews!=null) return islesViews[index & 3];
        if(divide) return RiverView(index);
        uint key=Hash(231,-139);
        double angle=key*(Tau/uint.MaxValue);
        double c=Cos(angle),s=Sin(angle);
        double t=index switch { 0=>148+(key>>4)%68, 1=>436, 2=>86, _=>-255 };
        double u=Meander(t,angle,key);
        return (u*c-t*s,u*s+t*c,(float)angle);
    }
    double Meander(double t,double angle,uint key)
    {
        double phase=key%1500+23;
        double scale= .65+((key>>13)%97)*.01;
        return (32+key%47)*Sin(t*.009*scale+angle)+97*(Noise(phase,t,171)-.5)+9*Sin(t*.03);
    }

    public void FindLanding()
    {
        if(Isles) return;   // surveyed with the island (SurveyIsles)
        double best=double.NegativeInfinity;
        // Score dry shoulders looking into open country, well inside even an 8 km map.
        for(int i=1;i<=640 || double.IsNegativeInfinity(best);i++)
        {
            int half=divide?(i<560?1450:2850):1200;
            int x=(int)(Hash(i,386)%(2*half+1))-half,z=(int)(Hash(i,-227)%(2*half+1))-half;
            double b=Bank(x,z);
            if(b<14||b>83) continue;
            float y=Height(x,z);
            var village=Village((int)Round(x/896d),(int)Round(z/487d));
            if(village.Id!=null && Max(Abs(x-village.X),Abs(z-village.Z))<26) continue;
            double tilt=Max(Abs(Height(x+4,z)-Height(x-4,z)),Abs(Height(x,z+4)-Height(x,z-4)));
            for(int j=0;j<8;j++)
            {
                double yaw=j*PI/4,dx=Sin(yaw),dz=-Cos(yaw);
                var w=Water(x+dx*63,z+dz*63);
                if(divide && (tilt>4 || y<Level(x,z)+1 || y>93) && i<640) continue;
                double score=Min(30,-w.Bank)-tilt*7+.18*Min(60,y-w.Level)
                    +.21*Min(145,Height(x+dx*265,z+dz*265))-Abs(b-33)*.14;
                if(score>best) { best=score; Landing=(x,z,(float)yaw); }
            }
        }
    }
}
