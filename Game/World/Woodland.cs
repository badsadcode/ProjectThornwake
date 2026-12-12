using Godot;
using static Shape;
using static System.Math;
using V = Godot.Vector3;

partial class Land
{
    Region ForestEdge(Region zone,double x,double z,double bank,int i,double spin)
    {
        if(wake) return zone; // Wake already blurs borders per plant in Biome
        if(Height(x,z)>104+RidgeLine(x,z)) return Region.Frostfell;
        return i%3==0 ? Biome(x+Sin(spin)*29,z+Cos(spin)*29,bank) : zone;
    }
    // How strongly a place reads as Redrock, 0 to 1, with the same soft borders as soils.
    // Wake uses it to blend cliff stone, so a rock face never changes colour along a line.
    float Redness(double x,double z,double bank,float elevation)
    {
        double heat=Temperature(x,z,elevation), wet=Wetness(x,z,bank);
        return (float)(S(.5+(heat-.58)/(.13*1.7))*(1-S(.5+(wet-.49)/(.12*1.7))));
    }
    // Match the climate thresholds used by Biome, with soft boundaries for soils.
    Color Soil(double x,double z,double bank,float elevation)
    {
        double heat=Temperature(x,z,elevation), wet=Wetness(x,z,bank);
        double soft=wake?1.7:1; // Wake: wider soil transitions between habitats
        float Fade(double v,double midpoint,double width) => (float)S(.5+(v-midpoint)/(width*soft));
        var col=Palette(Region.Pinewood);
        col=col.Lerp(C("98833c"),Max(Fade(heat,.49,.13),Fade(wet,.68,.12)));
        col=col.Lerp(C("a49a4b"),Max(1-Fade(wet,.39,.14),Fade(heat,.69,.09)));
        col=col.Lerp(C("c77c46"),Fade(heat,.58,.13)*(1-Fade(wet,.49,.12)));
        float marsh=Max(Fade(wet,.56,.14)*(1-Fade(bank,34,29)),Fade(wet,.74,.12)*(1-Fade(bank,78,40)));
        col=col.Lerp(C("567555"),marsh);
        float canopy=Fade(Noise(x+343,z,75),.48,.46);
        col=col.Lerp(C("384c2d"),canopy*.56f*(1-Fade(heat,.55,.18))*Fade(wet,.34,.15));
        col=col.Lerp(C("62806e"),1-Fade(heat,.32,.11));
        col=col.Lerp(C("d3e2e8"),1-Fade(heat,.274,.079));
        return col.Lerp(C("8a9994"),Fade(elevation,91,35)*.52f);
    }
}

partial class Shape
{
    static void FarFir(Shape m,bool snow)
    {
        m.Pole(V.Down,V.Up*8,.28f,.1f,C("533e37"),4);
        for(int i=0;i<4;i++)
        {
            V start=V.Up*(1.67f+i*1.93f);
            V peak=start+V.Up*(4.4f-.31f*i);
            float width=2.15f-.385f*i;
            V Rim(int j) => start+V.Back.Rotated(V.Up,i+j*Mathf.Tau/7)*width
                + V.Up*(.45f*Mathf.Sin(3.2f*(j%7)+i));
            for(int j=0;j<7;j++)
            {
                V a=Rim(j),b=Rim(j+1);
                var col=Tint(C("285747"),.72f+.11f*i+.05f*(j%3));
                m.Tri(a,peak,b,col);
                if(snow) m.Tri(a.Lerp(peak,.18f)+V.Up*.16f,peak+V.Up*.16f,
                    b.Lerp(peak,.19f)+V.Up*.16f,Tint(C("cfdee6"),.8f+.05f*i));
            }
        }
    }

    static void SnowFir(Shape m)
    {
        m.Pole(V.Down*.9f,V.Up*10,.29f,.056f,C("533e37"),7);
        for(int i=0;i<43;i++)
        {
            float t=i/43f;
            V dir = V.Back.Rotated(V.Up,i*2.39996f);
            V start = V.Up*(2.25f+t*7.7f);
            float reach=(2.7f-2.12f*t)*(.81f+.25f*Mathf.Sin(43*i+4));
            V side = dir.Cross(V.Up)*reach*.44f;
            V tip = start+dir*reach-V.Up*(.47f+.25f*Mathf.Cos(i*7));
            V centre = start.Lerp(tip,.57f);
            V left=centre-side, right=centre+side, peak=start+V.Up*(1.55f-t*.65f);
            Color pine=Tint(C("224b48"),.77f+.32f*t);
            m.Tri(start,left,tip,pine); m.Tri(start,tip,right,pine);
            m.Tri(peak,tip,left,pine); m.Tri(peak,right,tip,pine);
            if(i%5==1) continue;
            V lip=tip.Lerp(peak,.17f)+V.Up*.03f;
            Color frost=Tint(C("d7e8ee"),.77f+.22f*t);
            V cap=peak+V.Up*.16f;
            m.Tri(cap,lip,left.Lerp(peak,.12f)+V.Up*.11f,frost);
            m.Tri(cap,right.Lerp(peak,.12f)+V.Up*.11f,lip,Tint(frost,.95f));
        }
        m.Pole(V.Up*9.24f,V.Up*10.91f,.58f,.01f,C("dce9f0"),6);
    }

    static void Fern(Shape m)
    {
        for(int i=0;i<8;i++)
        {
            V dir=V.Back.Rotated(V.Up,i*2.4f);
            float length=.39f+.17f*Mathf.Sin(i*5);
            V side=dir.Cross(V.Up);
            V At(float f) => dir*f*length+V.Up*(length*(1.89f*f-1.28f*f*f)-.025f);
            for(int j=0;j<5;j++)
            {
                float t=j*.19f;
                V a=At(t), b=At(t+.23f);
                V tip=At(t+.32f);
                Color leaf=Tint(C("799548"),.65f+.55f*t+.11f*(i%2));
                m.Tri(a-side*.012f,tip,a+side*.012f,leaf);
                V wing=side*(.097f-.07f*t);
                m.Tri(a,b+wing,At(t+.11f),leaf);
                m.Tri(a,At(t+.11f),b-wing,leaf);
            }
        }
    }
}
