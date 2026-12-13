using Godot;
using System;
using static System.Math;
using static Shape;
using V = Godot.Vector3;

partial class Land
{
    public (int X, int Z) Summit { get; private set; }
    public bool AtSummit(double x, double z, double radius) =>
        Abs(x - Summit.X) <= radius && Abs(z - Summit.Z) <= radius;

    // Fixed work even on continental maps. Sample on terrain vertices, favour
    // level footing with a clear approach to the north and a distant drop.
    public void ChooseSummit(Journey journey)
    {
        if (journey.SummitX is int sx && journey.SummitZ is int sz)
        {
            Summit = (sx, sz);
            return;
        }
        if (Isles) { Summit = islesSummit; return; }   // surveyed with the island (SurveyIsles)
        int range = journey.Size * 125 - 24;
        double best = double.NegativeInfinity;
        for (int i = 1; i <= 768 || best == double.NegativeInfinity; i++)
        {
            int Axis(int salt)
            {
                if(!divide) return ((int)(Hash(i, salt) % (2 * range)) - range) * 4;
                // Sample a seeded district rather than generating hundreds of
                // distant watersheds on a continental map.
                int span=Min(640,range);
                int origin=i>768?0:(int)(Hash(943,salt)%(2*(range-span)+1))-(range-span);
                return (origin+(int)(Hash(i,salt)%(2*span))-span)*4;
            }
            int x = Axis(453), z = Axis(-971);
            if (Max(Abs(x), Abs(z)) < 700) continue;
            float h = Height(x,z);
            if (h < Level(x,z) + 4) continue;
            var village = Village((int)Round(x / 896d), (int)Round(z / 487d));
            if (village.Id != null && Max(Abs(x-village.X), Abs(z-village.Z)) < 38) continue;
            if (journey.Camp.Exists(b => Max(Abs(x-b.X), Abs(z-b.Z)) < 10)) continue;
            float slope = 0;
            for (int a = -4; a <= 4; a += 4)
                for (int b = -4; b <= 4; b += 4)
                    slope = Max(slope, Abs(Height(x+a,z+b) - h));
            double score = h - 21 * slope - .25 * (Top(x,z+130) + Top(x,z-100)) - Max(0, Top(x,z-10)-h) * 5;
            if (score > best) { best = score; Summit = (x,z); }
        }
        (journey.SummitX, journey.SummitZ) = Summit;
    }
}

public partial class Main
{
    Node3D monument;
    bool readingPlaque;
    bool AtPlaque => data.Z < land.Summit.Z - 1.5 && Dist(land.Summit.X, land.Summit.Z) < 4.3;
    void InspectPlaque()
    {
        hero.Visible = false;
        cam.Position = monument.Position + new V(.15f,1.68f,-3.22f);
        cam.LookAt(monument.Position + new V(0,1.14f,-1.08f));
    }
    void ReadPlaque()
    {
        readingPlaque = true;
        map = false;
        if (data.WayfarerMark) return;
        data.WayfarerMark = true;
        Save();
    }
    void SurveyAlden()
    {
        data.X = land.Summit.X + 2.45;
        data.Z = land.Summit.Z - 7.4;
        altitude = land.Height(land.Summit.X,land.Summit.Z) + 3.55f;
        data.Yaw = -Mathf.Pi + .32f; pitch = .069f; map = false;
    }
    void StreamMonument()
    {
        var (x,z) = land.Summit;
        bool visible = Max(Abs((int)Floor(x/64d)-cx), Abs((int)Floor(z/64d)-cz)) <= radius;
        if (visible && monument == null) monument = MakeMonument();
        if (monument == null) return;
        monument.Visible = visible;
        if (visible) monument.Position = Pos(x,z);
    }

    Node3D MakeMonument()
    {
        Node3D root = Add(this, new Node3D { Name = "FirstExplorer", Rotation = V.Up * Mathf.Pi });
        Shape m = new();
        var stone = C("ad9e88"); var pale = C("cabba2"); var dark = C("786f64");
        var brass = C("bc904d"); var ink = C("403930");
        void Box(float x,float y,float z,float w,float h,float d,Color c,float roll=0) =>
            m.Box(new(x,y,z),new(w,h,d),c,roll);
        // Chamfered masonry and carved figure, facing local +Z.
        void Block(float x,float y,float z,float w,float h,float d,Color color)
        {
            float a = w/2, b = d/2, k = Min(a,b)*.24f;
            V[] ring = [new(-a+k,0,b),new(a-k,0,b),new(a,0,b-k),new(a,0,-b+k),
                new(a-k,0,-b),new(-a+k,0,-b),new(-a,0,-b+k),new(-a,0,b-k)];
            V low = new(x,y-h/2,z), high = low + V.Up*h;
            for(int i=0;i<8;i++)
            {
                V p=ring[i], q=ring[(i+1)%8];
                m.Quad(low+p,high+p,high+q,low+q,Tint(color,1-.028f*(i%3)));
                m.Tri(high,high+q,high+p,color);
                m.Tri(low,low+p,low+q,color);
            }
        }
        Block(0,-.52f,0,3.55f,1.66f,2.95f,dark);
        Block(0,.41f,0,3.18f,.21f,2.62f,stone);
        Block(0,1.16f,0,2.65f,1.31f,2.04f,stone);
        Block(0,1.91f,0,2.86f,.2f,2.26f,pale);
        Block(0,2.09f,0,2.42f,.17f,1.89f,dark);
        Box(0,1.16f,1.03f,1.98f,1.19f,.065f,dark);
        Box(0,1.16f,1.07f,1.91f,1.13f,.043f,pale);
        var font = new SystemFont { FontNames = ["Georgia","Constantia"] };
        void Inscribe(string s,float y,float size,float x=0,float z=1.097f) =>
            Add(root,new Label3D { Text=s, Position=new(x,y,z), Font=font, FontSize=80,
                PixelSize=size/80, OutlineSize=0, Modulate=ink, VisibilityRangeEnd=38 });
        Inscribe("ALDEN WAYFARER",1.58f,.158f);
        Inscribe("THE FIRST EXPLORER",1.385f,.087f);
        Inscribe("He went first",.947f,.119f);
        Inscribe("because somebody had to.",.807f,.119f);
        for(int i=-1;i<=1;i++)
            for(int j=-1;j<=1;j+=2)
                Box(.145f*i+.05f*j,1.17f-.035f*Abs(i),1.097f,.017f,.16f,.01f,ink,.68f*j);
        for(int side=-1;side<=1;side+=2)
        {
            Block(side*.36f,2.34f,.09f,.48f,.34f,.72f,dark);
            Box(side*.327f,2.96f,0,.435f,1.08f,.49f,stone,side*.075f);
            Block(side*.778f,4.14f,0,.39f,.64f,.65f,stone);
        }
        Block(0,3.95f,0,1.24f,1.29f,.79f,stone);
        Block(0,3.63f,0,1.32f,.18f,.86f,dark);
        Box(0,3.63f,.455f,.31f,.23f,.08f,brass);
        Box(0,3.63f,.502f,.205f,.13f,.02f,ink);
        Block(-.8f,3.57f,0,.32f,.62f,.44f,pale);
        Block(-.8f,3.22f,.055f,.38f,.37f,.48f,stone);
        m.Pole(new(.8f,3.84f,0),new(1.05f,3.99f,.58f),.21f,.19f,pale,6);
        Block(1.06f,4,.61f,.38f,.39f,.37f,stone);
        m.Pole(new(.97f,2.16f,.61f),new(1.12f,5.25f,.61f),.075f,.096f,dark);
        m.Blob(new(1.12f,5.36f,.61f),new(.16f,.32f,.17f),dark,6);
        Block(0,5.04f,0,1.14f,1.09f,1,pale);
        Block(0,4.68f,.05f,1.17f,.41f,1.09f,dark);
        Block(0,5.59f,-.04f,1.26f,.34f,1.11f,dark);
        Block(0,5.18f,-.426f,1.19f,.76f,.27f,dark);
        for(int s=-1;s<=1;s+=2)
        {
            Box(s*.245f,5.035f,.508f,.098f,.116f,.023f,ink);
            Box(s*.544f,5.245f,.265f,.157f,.49f,.42f,dark);
            Box(s*.39f,5.535f,.45f,.48f,.29f,.32f,dark,-s*.35f);
            Box(s*.45f,4.17f,.398f,.105f,.82f,.066f,dark);
        }
        Box(-.12f,5.685f,.21f,.86f,.24f,.78f,dark,.124f);
        Block(0,4.9f,.579f,.22f,.226f,.26f,stone);
        Block(0,4.05f,-.596f,1.09f,1.14f,.55f,dark);
        m.Pole(new(-.64f,4.56f,-.62f),new(.64f,4.56f,-.62f),.216f,.216f,stone);
        Shape carving = m;
        m = new Shape();
        DressPlinth(carving, m);
        FieldKit(m);
        // A traveller's pack, bedroll, field notes and a burning lamp.
        Box(-1.06f,.758f,1.176f,.46f,.49f,.28f,C("734326"),-.14f);
        Box(-1.06f,.887f,1.318f,.48f,.19f,.054f,C("a36431"),-.14f);
        for(int j=-1;j<=1;j+=2) Box(-1.06f+j*.14f,.8f,1.35f,.047f,.112f,.023f,brass);
        m.Pole(new(-1.33f,.498f,1.365f),new(-.79f,.498f,1.365f),.117f,.117f,C("ceac72"));
        Box(.43f,.529f,1.19f,.49f,.025f,.223f,C("ecd399"));
        Box(.43f,.545f,1.19f,.022f,.016f,.221f,dark);
        V lamp = new(1.109f,.768f,1.184f);
        for(int j=-1;j<=1;j+=2)
        {
            m.Box(lamp+V.Up*j*.21f,new(.315f,.066f,.306f),ink);
            for(int k=-1;k<=1;k+=2) m.Box(lamp+new V(.128f*j,0,.128f*k),new(.028f,.42f,.028f),ink);
        }
        m.Pole(lamp+V.Up*.23f,lamp+V.Up*.345f,.196f,.054f,ink,4);
        Model(root,new BoxMesh { Size=new(.22f,.378f,.22f),Material=new StandardMaterial3D {
            EmissionEnabled=true,Emission=C("ffae46"),EmissionEnergyMultiplier=2.6f } },lamp);
        Add(root,new OmniLight3D { Position=lamp+V.Back*.23f,LightColor=C("ffb454"),LightEnergy=.76f,OmniRange=2.6f });
        Random rng = new(1729);
        float R() => rng.NextSingle();
        void Moss(V p,int length)
        {
            for(int i=0;i<length;i++)
            {
                m.Blob(p,new V(.088f,.061f,.063f)*(.52f+R()),Tint(C("74813b"),.65f+.62f*R()),5);
                p+=new V((R()-.5f)*.085f,-.052f,0);
            }
        }
        for(int j=-1;j<=1;j+=2)
        {
            for(int i=0;i<7;i++) Moss(new(j*(1.025f+R()*.17f),1.81f,1.019f),3+rng.Next(19));
            Moss(new(j*.51f,3.69f,.434f),5);
            Moss(new(j*.68f,4.465f,.299f),j==1?3:9);
            for(int i=0;i<36;i++)
            {
                V p=new(j*(1.23f+R()*.29f),.49f,R()*2.2f-1.1f);
                V q=p+new V((R()-.5f)*.35f,.1f+.35f*R(),.13f);
                m.Pole(p,q,.017f,.009f,C("728437"),4);
                m.Blob(p,new(.125f,.093f,.138f),C("637436"),5);
                if(i%2==0) m.Blob(q,V.One*.055f,i%4==0?C("ffbc21"):C("fff0cb"),5);
            }
        }
        Block(-1.467f,.78f,1.43f,.36f,.42f,.284f,stone);
        Inscribe("EXPLORE\nTEST\nBREAK\nREPEAT",.78f,.059f,-1.467f,1.578f);
        Model(root,carving.Bake(ShaderOf("Carving")));
        Model(root,m.Bake(solid)).VisibilityRangeEnd = 94;
        return root;
    }
}
