using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static Shape;
using static System.Math;
using V = Godot.Vector3;

// Part (a workshop piece) is defined in Content/pieces.json; see Game/Content/Content.cs.
// Paid: built with materials (refunds when dismantled). False for creative builds and older saves.
// Material: which of the piece's materials it is built in (null: the piece's default).
[System.Text.Json.Serialization.JsonConverter(typeof(TimberJson))]
public record Timber(Part Kind, double X, float Y, double Z, float Angle, bool Paid = false, string Material = null);

// Saves store a piece by id (older saves by number), and a retired id stands for a piece in a
// material: a saved "thatch" loads as a roof in thatch (see "aliases" in pieces.json).
public sealed class TimberJson : System.Text.Json.Serialization.JsonConverter<Timber>
{
    const string OlderDefault="tile";
    public override Timber Read(ref System.Text.Json.Utf8JsonReader r, Type type, System.Text.Json.JsonSerializerOptions o)
    {
        string id=null, material=null; double x=0, z=0; float y=0, angle=0; bool paid=false;
        while(r.Read() && r.TokenType!=System.Text.Json.JsonTokenType.EndObject)
        {
            string name=r.GetString(); r.Read();
            switch(name)
            {
                case "Kind": id=r.TokenType==System.Text.Json.JsonTokenType.Number?Part.LegacyId(r.GetInt32()):r.GetString(); break;
                case "X": x=r.GetDouble(); break;
                case "Y": y=r.GetSingle(); break;
                case "Z": z=r.GetDouble(); break;
                case "Angle": angle=r.GetSingle(); break;
                case "Paid": paid=r.GetBoolean(); break;
                case "Material": material=r.TokenType==System.Text.Json.JsonTokenType.Null?null:r.GetString(); break;
                default: r.Skip(); break;
            }
        }
        var (part,aliasMaterial)=Part.Lookup(id);
        // Thatch became the default roof material on 13 Dec 2026. Roofs saved before materials existed
        // carry no material and were tile then, so they load as tile, not as the new default.
        if(material==null && aliasMaterial==null && part.Materials.Contains(OlderDefault)) material=OlderDefault;
        return new Timber(part,x,y,z,angle,paid,material??aliasMaterial);
    }
    public override void Write(System.Text.Json.Utf8JsonWriter w, Timber t, System.Text.Json.JsonSerializerOptions o)
    {
        w.WriteStartObject();
        w.WriteString("Kind",t.Kind.Id); w.WriteNumber("X",t.X); w.WriteNumber("Y",t.Y); w.WriteNumber("Z",t.Z);
        w.WriteNumber("Angle",t.Angle); w.WriteBoolean("Paid",t.Paid);
        if(t.Material!=null) w.WriteString("Material",t.Material);
        w.WriteEndObject();
    }
}

public partial class Main
{
    // Floor and beam datum is the finished top. Stairs and roof rise toward local -Z.
    // The original hand-made meshes, named by "builder" in Content/pieces.json.
    static Shape Hew(string kind)
    {
        Shape m = new();
        Color heart = C("75442c"), edge = C("523226"), plank = C("b57948");
        void Wood(float x,float y,float z,float w,float h,float d, Color c,float tilt=0)
            => m.Box(new(x,y,z),new(w,h,d),c,0,tilt);
        if (kind=="Flagstone")
        {
            for(int j=0;j<4;j++) for(int i=0;i<3;i++)
                Wood((i-1)*.6667f,-.1f,(j-1.5f)*.5f,.66f,.2f,.49f,Tint(C("998f83"),.77f+.055f*((7*i+j*3)%6)));
        }
        else if(kind=="Slats")
        {
            for(int i=0;i<10;i++) Wood(0,-.045f,.9f-i*.2f,2,.09f,.16f,Tint(plank,.84f+.04f*(i%4)));
            for(int s=-1;s<=1;s+=2) Wood(s*.79f,-.14f,0,.177f,.11f,2,edge);
        }
        else if(kind=="HalfWall" || kind=="Rail")
        {
            for(int i=-1;i<=1;i++) Wood(i*.92f,.5f,0,.13f,1,.14f,edge);
            for(int i=0;i<5;i++)
                if(kind=="HalfWall" || i==1 || i==4) Wood(0,.1f+.2f*i,0,2,.17f,.092f,plank);
            Wood(0,.96f,0,2,.08f,.194f,heart);
        }
        else if(kind=="Masonry")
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
        else if(kind is "CrossFrame" or "Portico")
        {
            for(int s=-1;s<=1;s+=2)
            {
                Wood(.92f*s,1,0,.16f,2,.15f,heart);
                m.Box(kind=="CrossFrame"?V.Up:new V(.688f*s,1.67f,0),new(.12f,kind=="CrossFrame"?2.54f:.69f,.12f),plank,-s*.75f);
            }
            Wood(0,1.925f,0,2,.15f,.19f,edge);
        }
        else if(kind=="Gable")
        {
            for(int i=0;i<5;i++) Wood(0,.1f+.2f*i,0,1.83f-i*.4f,.19f,.104f,plank);
            for(int s=-1;s<=1;s+=2) m.Box(new V(.5f*s,.5f,0),new(.14f,1.43f,.16f),heart,s*Mathf.Pi/4);
            Wood(0,.06f,0,2,.12f,.18f,edge);
        }
        else if(kind=="Thatch")
        {
            for(int i=0;i<24;i++)
                Wood(-.9583f+i/12f,.43f,0,.085f,.151f,2.24f+.065f*(i%3),Tint(C("dbaf58"),.73f+.06f*((i*5)%6)),.463648f);
            for(int j=-1;j<=1;j+=2) Wood(0,.515f+j*.244f,-j*.49f,2,.043f,.074f,heart,.463648f);
        }
        else if(kind=="Shutter")
        {
            m=Hew("Window");
            for(int j=-1;j<=1;j+=2)
            {
                Wood(j*.265f,1.328f,0,.511f,.96f,.067f,C("446b67"));
                for(int s=-1;s<=1;s+=2) Wood(j*.265f,1.328f+s*.314f,0,.511f,.082f,.112f,edge);
            }
        }
        else if (kind == "Floor")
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
        else if(kind == "Post")
        {
            Wood(0,1,0,.195f,2,.195f,heart);
            foreach(float y in new[]{.1f,1.9f}) Wood(0,y,0,.226f,.117f,.226f,edge);
        }
        else if(kind == "Beam") Wood(0,-.09f,0,2,.18f,.186f,heart);
        else if(kind is "Stairs" or "Roof" or "Slate")
        {
            bool roof=kind!="Stairs";
            for(int s=-1;s<=1;s+=2)
                Wood(s*.863f,roof?.393f:.86f,0,.144f,.156f,roof?2.236f:2.828f,heart,roof?.463648f:Mathf.Pi/4);
            for(int i=0;i<10;i++)
            {
                if(roof)
                    for(int j=0;j<5;j++)
                        Wood(-.8f+.4f*j,.036f+i*.1f, .9f-i*.2f,.397f,.078f,.274f,
                            Tint(C(kind=="Slate"?"526072":"874437"),.8f+.065f*((i*7+j*3)%6)),.32f);
                else Wood(0,.15f+i*.2f,.9f-i*.2f,2,.1f,.229f,Tint(plank,1-.056f*(i%3)));
            }
        }
        else
        {
            for(int s=-1;s<=1;s+=2)
            {
                Wood(s*.933f,1,0,.134f,2,.154f,heart);
                if(kind!="Wall") Wood(s*.59f,1,0,.109f,2,.166f,heart);
            }
            for(int i=0;i<10;i++)
            {
                var c=Tint(plank,.81f+.046f*((i*7)%5));
                if(kind=="Wall" || kind=="Window" && (i<4||i>=9))
                    Wood(0,.1f+.2f*i,0,1.74f,.197f,.091f,c);
                else for(int s=-1;s<=1;s+=2) Wood(s*.753f,.1f+.2f*i,0,.24f,.197f,.091f,c);
            }
            Wood(0,1.942f,0,2,.116f,.18f,edge);
            if(kind=="Window") Wood(0,.8f,0,1.34f,.09f,.275f,heart);
            if(kind!="Doorway") Wood(0,.076f,0,2,.152f,.164f,heart);
        }
        return m;
    }

    // One mesh per piece and material (material null for pieces without materials).
    readonly Dictionary<(Part,string),Mesh> kit = new();
    Mesh KitFor(Part p,string material) => kit[(p,p.Resolve(material))];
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
                node = rendered[piece] = Model(this,KitFor(piece.Kind,piece.Material));
                if(piece.Kind.Light is { } glow)
                {
                    var lamp=Add(node,new OmniLight3D { LightColor=glow.Color, OmniRange=glow.Range, Position=glow.At, ShadowEnabled=false });
                    HomeLight(lamp,glow.Energy);   // on from dusk, with the lights of home
                }
            }
            // A door swings a quarter turn about its hinge (the -X edge) when open.
            float swing=piece.Kind.Door && IsOpen(piece) ? -Mathf.Pi/2 : 0;
            V hinge=new(-piece.Kind.HalfWidth,0,0);
            node.Rotation = V.Up*(piece.Angle+swing);
            node.Position = Origin(piece)+Turn(hinge,piece.Angle)-Turn(hinge,piece.Angle+swing);
        }
    }
    V Origin(Timber p) => new((float)(p.X-ox),p.Y,(float)(p.Z-oz));
    static V Turn(V v,float angle) => v.Rotated(V.Up,angle);
    static bool Flat(Part k) => k.Flat;
    static bool Pitched(Part k) => k.Pitched;
    static bool Panel(Part k) => k.Panel;
    static float HeightOf(Part k) => k.Height;
    // Joint points, derived from a part's behaviour (type, rise, height, outline, footprint), and
    // for decks the outward direction (yaw, local; Turn(V.Back, yaw) points out) of each edge joint.
    public static (V[] Points, float[] EdgeYaw) Sockets(Part k)
    {
        float[] None(int n) => Enumerable.Repeat(float.NaN, n).ToArray();
        if(k.Type==PieceType.Post) return ([V.Zero,V.Up*2],None(2));
        // Fixtures stand on their base: its corners and centre touch the ground or rest on a floor.
        if(k.Type==PieceType.Fixture)
            return ([V.Zero,new(-k.HalfWidth,0,-k.HalfDepth),new(k.HalfWidth,0,-k.HalfDepth),new(-k.HalfWidth,0,k.HalfDepth),new(k.HalfWidth,0,k.HalfDepth)],None(5));
        V left=V.Left*k.HalfWidth, right=V.Right*k.HalfWidth;
        if(k.Type==PieceType.Beam) return ([left,right,V.Zero],None(3));
        V top=V.Up*HeightOf(k);
        if(k.GableOutline) return ([V.Zero,left,right,top],None(4));
        if(k.WedgeOutline) return ([V.Zero,left,right,top+left],None(4));
        if(Panel(k)) return ([V.Zero,left,right,top,top+left,top+right],None(6));
        // Decks: the edge midpoints first, then the corners.
        float rise=k.Rise, pi=Mathf.Pi;
        V back=V.Back*k.HalfDepth, high=V.Forward*k.HalfDepth+V.Up*rise;
        if(k.Footprint==Footprint.Triangle)
            return ([back,V.Up*rise/2,left+V.Up*rise/2, back+left,back+right,high+left],
                    [0,Mathf.Atan2(k.HalfDepth,-k.HalfWidth),-pi/2, float.NaN,float.NaN,float.NaN]);
        V[] flat=[V.Back*k.HalfDepth,V.Forward*k.HalfDepth,V.Left*k.HalfWidth,V.Right*k.HalfWidth,
            V.Back*k.HalfDepth+V.Left*k.HalfWidth,V.Back*k.HalfDepth+V.Right*k.HalfWidth,
            V.Forward*k.HalfDepth+V.Left*k.HalfWidth,V.Forward*k.HalfDepth+V.Right*k.HalfWidth];
        return (flat.Select(p=>p+V.Up*Top(k,p.X,p.Z)).ToArray(),
                [0,pi,-pi/2,pi/2, float.NaN,float.NaN,float.NaN,float.NaN]);
    }
    // Test oriented local volumes. Sloped panels use their actual incline.
    static bool Inside(Part kind,V q,float margin)
    {
        if(kind.Type==PieceType.Post) return Max(Abs(q.X),Abs(q.Z))<=.105f+margin && q.Y>=-margin && q.Y<=2+margin;
        if(kind.Type==PieceType.Fixture)
            return Abs(q.X)<=kind.HalfWidth+margin && Abs(q.Z)<=kind.HalfDepth+margin && q.Y>=-margin && q.Y<=kind.Height+margin;
        if(Abs(q.X)>kind.HalfWidth+margin) return false;
        if(Panel(kind))
        {
            if(Abs(q.Z)>.106f+margin || q.Y< -margin || q.Y>HeightOf(kind)+margin) return false;
            if(kind.GableOutline && Abs(q.X)*HeightOf(kind)/kind.HalfWidth+q.Y>HeightOf(kind)+.09f+margin) return false;
            if(kind.WedgeOutline && q.Y>HeightOf(kind)*(kind.HalfWidth-q.X)/kind.Width+.09f+margin) return false;
            if(kind.Opening is { } gap && Abs(q.X)<gap.HalfWidth-margin && q.Y<gap.Top-margin && q.Y>gap.Bottom+margin) return false;
            return true;
        }
        if(Abs(q.Z)>(kind.Type==PieceType.Beam?.1f:kind.HalfDepth)+margin) return false;
        if(kind.Deck && !kind.Covers(q.X,q.Z,margin)) return false;
        float height = Top(kind,q.X,q.Z);
        return q.Y>=height-.2f-margin && q.Y<=height+margin+(kind.Stairs?.18f:0);
    }
    // Height of a deck's top at local (x, z). The pitch is Rise metres across the full depth, so a
    // slope climbs Rise toward -Z, a ridge or peak rises Rise/2 to its middle, a hip or valley corner Rise.
    static float Top(Part k,float x,float z)
    {
        if(k.Rise==0) return 0;
        float pitch=k.Rise/k.Depth, fromBack=Clamp(k.HalfDepth-z,0,k.Depth), fromSide=Clamp(k.HalfWidth-x,0,k.Width);
        return k.Profile switch
        {
            Profile.Ridge => pitch*Clamp(k.HalfDepth-Abs(z),0,k.HalfDepth),
            Profile.Outer => pitch*Min(fromBack,fromSide),
            Profile.Inner => Min(pitch*Max(fromBack,fromSide),k.Rise),
            Profile.Peak  => pitch*Clamp(Min(k.HalfDepth-Abs(z),k.HalfWidth-Abs(x)),0,k.HalfDepth),
            _             => pitch*fromBack
        };
    }
    float WaterAtFeet() => land.Level(data.X,data.Z) - WalkingSurface(data.X,data.Z,land.Ground(data.X,data.Z));
    float WalkingSurface(double x,double z,float ground)
    {
        if (rendered.Count==0) return ground;
        float limit = Max(data.Footing ?? ground,land.Level(x,z))+.39f+lift;
        foreach(var p in rendered.Keys)
        {
            if((!Flat(p.Kind) && !p.Kind.Stairs) || Abs(x-p.X)>3 || Abs(z-p.Z)>3) continue;
            V q=Turn(new((float)(x-p.X),0,(float)(z-p.Z)),-p.Angle);
            if(!p.Kind.Covers(q.X,q.Z,.035f)) continue;
            float top=p.Y+Top(p.Kind,q.X,q.Z);
            if(top<=limit) ground=Max(ground,top);
        }
        return ground;
    }
    bool TimberBlocks(double x,double z,float y,bool camera)
    {
        foreach(var p in rendered.Keys)
        {
            if(Abs(x-p.X)>3 || Abs(z-p.Z)>3 || !p.Kind.Solid || p.Kind.Door && IsOpen(p)) continue;
            float feet=!camera && (Flat(p.Kind)||p.Kind.Stairs)?Max(y,land.Level(x,z)):y;
            V q=Turn(new((float)(x-p.X),feet-p.Y,(float)(z-p.Z)),-p.Angle);
            if(camera) { if(Inside(p.Kind,q,.035f)) return true; }
            else if(Panel(p.Kind)||p.Kind.Type is PieceType.Post or PieceType.Fixture)
            {
                if(Inside(p.Kind,q+V.Up*.3f,.18f)||Inside(p.Kind,q+V.Up*1.41f,.18f)) return true;
            }
            else if((Flat(p.Kind)||p.Kind.Stairs) && Top(p.Kind,q.X,q.Z)-q.Y>.4f &&
                    Top(p.Kind,q.X,q.Z)-q.Y<1.85f && p.Kind.Covers(q.X,q.Z,0)) return true;
        }
        return false;
    }
}
