using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static Shape;
using static System.Math;
using V = Godot.Vector3;

public enum Part { Floor, Post, Beam, Wall, Doorway, Window, Stairs, Roof, Flagstone, Slats, HalfWall, Rail, CrossFrame, Masonry, Portico, Shutter, Gable, Thatch, Slate }
// Paid: built with materials (refunds when dismantled). False for creative builds and older saves.
public record Timber(Part Kind, double X, float Y, double Z, float Angle, bool Paid = false);

public partial class Main
{
    // Floor and beam datum is the finished top. Stairs and roof rise toward local -Z.
    static Shape Hew(Part kind)
    {
        Shape m = new();
        Color heart = C("75442c"), edge = C("523226"), plank = C("b57948");
        void Wood(float x,float y,float z,float w,float h,float d, Color c,float tilt=0)
            => m.Box(new(x,y,z),new(w,h,d),c,0,tilt);
        if (kind==Part.Flagstone)
        {
            for(int j=0;j<4;j++) for(int i=0;i<3;i++)
                Wood((i-1)*.6667f,-.1f,(j-1.5f)*.5f,.66f,.2f,.49f,Tint(C("998f83"),.77f+.055f*((7*i+j*3)%6)));
        }
        else if(kind==Part.Slats)
        {
            for(int i=0;i<10;i++) Wood(0,-.045f,.9f-i*.2f,2,.09f,.16f,Tint(plank,.84f+.04f*(i%4)));
            for(int s=-1;s<=1;s+=2) Wood(s*.79f,-.14f,0,.177f,.11f,2,edge);
        }
        else if(kind==Part.HalfWall || kind==Part.Rail)
        {
            for(int i=-1;i<=1;i++) Wood(i*.92f,.5f,0,.13f,1,.14f,edge);
            for(int i=0;i<5;i++)
                if(kind==Part.HalfWall || i==1 || i==4) Wood(0,.1f+.2f*i,0,2,.17f,.092f,plank);
            Wood(0,.96f,0,2,.08f,.194f,heart);
        }
        else if(kind==Part.Masonry)
        {
            for(int j=0;j<7;j++)
            {
                float x=-1;
                for(int i=0;x<.99f;i++)
                {
                    float w=Min(1-x,j%2==1 && i==0?.33f:.667f);
                    Wood(x+w/2,(j+.5f)*2/7,0,w-.009f,.28f,.212f,Tint(C("9d938b"),.74f+.06f*((i*3+j)%6)));
                    x+=w;
                }
            }
        }
        else if(kind is Part.CrossFrame or Part.Portico)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Wood(.92f*s,1,0,.16f,2,.15f,heart);
                m.Box(kind==Part.CrossFrame?V.Up:new V(.688f*s,1.67f,0),new(.12f,kind==Part.CrossFrame?2.54f:.69f,.12f),plank,-s*.75f);
            }
            Wood(0,1.925f,0,2,.15f,.19f,edge);
        }
        else if(kind==Part.Gable)
        {
            for(int i=0;i<5;i++) Wood(0,.1f+.2f*i,0,1.83f-i*.4f,.19f,.104f,plank);
            for(int s=-1;s<=1;s+=2) m.Box(new V(.5f*s,.5f,0),new(.14f,1.43f,.16f),heart,s*Mathf.Pi/4);
            Wood(0,.06f,0,2,.12f,.18f,edge);
        }
        else if(kind==Part.Thatch)
        {
            for(int i=0;i<24;i++)
                Wood(-.9583f+i/12f,.43f,0,.085f,.151f,2.24f+.065f*(i%3),Tint(C("dbaf58"),.73f+.06f*((i*5)%6)),.463648f);
            for(int j=-1;j<=1;j+=2) Wood(0,.515f+j*.244f,-j*.49f,2,.043f,.074f,heart,.463648f);
        }
        else if(kind==Part.Shutter)
        {
            m=Hew(Part.Window);
            for(int j=-1;j<=1;j+=2)
            {
                Wood(j*.265f,1.328f,0,.511f,.96f,.067f,C("446b67"));
                for(int s=-1;s<=1;s+=2) Wood(j*.265f,1.328f+s*.314f,0,.511f,.082f,.112f,edge);
            }
        }
        else if (kind == Part.Floor)
        {
            for(int i=0;i<8;i++)
                Wood(-.875f+i*.25f,-.044f,0,.244f,.088f,2,Tint(plank,1-.045f*(3*i%5)));
            for(int s=-1;s<=1;s+=2)
            {
                Wood(0,-.139f,s*.9f,2,.106f,.18f,heart);
                Wood(s*.912f,-.139f,0,.176f,.106f,1.64f,heart);
                for(int i=0;i<8;i++) Wood(-.875f+i*.25f,0,s*.899f,.028f,.006f,.028f,edge);
            }
        }
        else if(kind == Part.Post)
        {
            Wood(0,1,0,.195f,2,.195f,heart);
            foreach(float y in new[]{.1f,1.9f}) Wood(0,y,0,.226f,.117f,.226f,edge);
        }
        else if(kind == Part.Beam) Wood(0,-.09f,0,2,.18f,.186f,heart);
        else if(kind is Part.Stairs or Part.Roof or Part.Slate)
        {
            bool roof=kind!=Part.Stairs;
            for(int s=-1;s<=1;s+=2)
                Wood(s*.863f,roof?.393f:.86f,0,.144f,.156f,roof?2.236f:2.828f,heart,roof?.463648f:Mathf.Pi/4);
            for(int i=0;i<10;i++)
            {
                if(roof)
                    for(int j=0;j<5;j++)
                        Wood(-.8f+.4f*j,.036f+i*.1f, .9f-i*.2f,.397f,.078f,.274f,
                            Tint(C(kind==Part.Slate?"526072":"874437"),.8f+.065f*((i*7+j*3)%6)),.32f);
                else Wood(0,.15f+i*.2f,.9f-i*.2f,2,.1f,.229f,Tint(plank,1-.056f*(i%3)));
            }
        }
        else
        {
            for(int s=-1;s<=1;s+=2)
            {
                Wood(s*.933f,1,0,.134f,2,.154f,heart);
                if(kind!=Part.Wall) Wood(s*.59f,1,0,.109f,2,.166f,heart);
            }
            for(int i=0;i<10;i++)
            {
                var c=Tint(plank,.81f+.046f*((i*7)%5));
                if(kind==Part.Wall || kind==Part.Window && (i<4||i>=9))
                    Wood(0,.1f+.2f*i,0,1.74f,.197f,.091f,c);
                else for(int s=-1;s<=1;s+=2) Wood(s*.753f,.1f+.2f*i,0,.24f,.197f,.091f,c);
            }
            Wood(0,1.942f,0,2,.116f,.18f,edge);
            if(kind==Part.Window) Wood(0,.8f,0,1.34f,.09f,.275f,heart);
            if(kind!=Part.Doorway) Wood(0,.076f,0,2,.152f,.164f,heart);
        }
        return m;
    }

    readonly Dictionary<Part,Mesh> kit = new();
    readonly Dictionary<Timber,MeshInstance3D> rendered = new();
    void StreamTimber()
    {
        foreach(var (piece,node) in rendered.ToArray())
            if (!data.Pieces.Contains(piece) || Dist(piece.X,piece.Z)>460)
            {
                node.QueueFree(); rendered.Remove(piece);
            }
        foreach(var piece in data.Pieces)
        {
            if(Dist(piece.X,piece.Z)>460) continue;
            if(!rendered.TryGetValue(piece,out var node))
            {
                node = rendered[piece] = Model(this,kit[piece.Kind]);
                node.Rotation = V.Up*piece.Angle;
            }
            node.Position = Origin(piece);
        }
    }
    V Origin(Timber p) => new((float)(p.X-ox),p.Y,(float)(p.Z-oz));
    static V Turn(V v,float angle) => v.Rotated(V.Up,angle);
    static bool Flat(Part k) => k is Part.Floor or Part.Slats or Part.Flagstone;
    static bool Pitched(Part k) => k is Part.Roof or Part.Slate or Part.Thatch;
    static bool Panel(Part k) => !Deck(k) && k is not (Part.Post or Part.Beam);
    static float HeightOf(Part k) => k is Part.Rail or Part.HalfWall or Part.Gable?1:2;
    static V[] Sockets(Part k)
    {
        if(k==Part.Post) return [V.Zero,V.Up*2];
        if(k==Part.Beam) return [V.Left,V.Right,V.Zero];
        if(k==Part.Gable) return [V.Zero,V.Left,V.Right,V.Up];
        V top=V.Up*HeightOf(k);
        if(Panel(k)) return [V.Zero,V.Left,V.Right,top,top+V.Left,top+V.Right];
        float rise=k==Part.Stairs?2:Pitched(k)?1:0;
        V high=V.Forward+V.Up*rise;
        return [V.Back,high,V.Left+V.Up*rise/2,V.Right+V.Up*rise/2,
            V.Back+V.Left,V.Back+V.Right,high+V.Left,high+V.Right];
    }
    static readonly V[][] joints = Enum.GetValues<Part>().Select(Sockets).ToArray();
    // Test oriented local volumes. Sloped panels use their actual incline.
    static bool Inside(Part kind,V q,float margin)
    {
        if(kind==Part.Post) return Max(Abs(q.X),Abs(q.Z))<=.105f+margin && q.Y>=-margin && q.Y<=2+margin;
        if(Abs(q.X)>1+margin) return false;
        if(Panel(kind))
        {
            if(Abs(q.Z)>.106f+margin || q.Y< -margin || q.Y>HeightOf(kind)+margin) return false;
            if(kind==Part.Gable && Abs(q.X)+q.Y>1.09f+margin) return false;
            if(kind==Part.Portico && Abs(q.X)<.81f-margin && q.Y<1.78f-margin) return false;
            if(Abs(q.X)<.53f-margin && q.Y<1.88f-margin &&
                (kind==Part.Doorway || kind==Part.Window && q.Y>.84f+margin)) return false;
            return true;
        }
        if(Abs(q.Z)>(kind==Part.Beam?.1f:1)+margin) return false;
        float height = Rise(kind,q.Z);
        return q.Y>=height-.2f-margin && q.Y<=height+margin+(kind==Part.Stairs?.18f:0);
    }
    static float Rise(Part k,float z) => Clamp(1-z,0,2)*(k==Part.Stairs?1:Pitched(k)?.5f:0);
    float WaterAtFeet() => land.Level(data.X,data.Z) - WalkingSurface(data.X,data.Z,land.Height(data.X,data.Z));
    float WalkingSurface(double x,double z,float ground)
    {
        if (rendered.Count==0) return ground;
        float limit = Max(data.Footing ?? ground,land.Level(x,z))+.39f+lift;
        foreach(var p in rendered.Keys)
        {
            if((!Flat(p.Kind) && p.Kind!=Part.Stairs) || Abs(x-p.X)>1.6 || Abs(z-p.Z)>1.6) continue;
            V q=Turn(new((float)(x-p.X),0,(float)(z-p.Z)),-p.Angle);
            if(Max(Abs(q.X),Abs(q.Z))>1.035f) continue;
            float top=p.Y+Rise(p.Kind,q.Z);
            if(top<=limit) ground=Max(ground,top);
        }
        return ground;
    }
    bool TimberBlocks(double x,double z,float y,bool camera)
    {
        foreach(var p in rendered.Keys)
        {
            if(Abs(x-p.X)>1.7 || Abs(z-p.Z)>1.7) continue;
            float feet=!camera && (Flat(p.Kind)||p.Kind==Part.Stairs)?Max(y,land.Level(x,z)):y;
            V q=Turn(new((float)(x-p.X),feet-p.Y,(float)(z-p.Z)),-p.Angle);
            if(camera) { if(Inside(p.Kind,q,.035f)) return true; }
            else if(Panel(p.Kind)||p.Kind==Part.Post)
            {
                if(Inside(p.Kind,q+V.Up*.3f,.18f)||Inside(p.Kind,q+V.Up*1.41f,.18f)) return true;
            }
            else if((Flat(p.Kind)||p.Kind==Part.Stairs) && Rise(p.Kind,q.Z)-q.Y>.4f &&
                    Rise(p.Kind,q.Z)-q.Y<1.85f && Max(Abs(q.X),Abs(q.Z))<1) return true;
        }
        return false;
    }
}
