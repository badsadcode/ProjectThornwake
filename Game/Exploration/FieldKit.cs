using Godot;
using System;
using static System.Math;
using static Shape;
using V = Godot.Vector3;

public partial class Main
{
    // Stone aprons hug the plinth. Keep the centre of the north approach clear.
    static void DressPlinth(Shape rock, Shape props)
    {
        Random random = new(47);
        float R() => random.NextSingle();
        V Rad(float angle) => new(Mathf.Cos(angle),0,Mathf.Sin(angle));
        void Flower(V p, float size, Color petals)
        {
            V tip = p + new V(R()-.5f,1,R()-.5f)*size;
            props.Pole(p,tip,.009f,.005f,C("778338"),4);
            for (int k=0;k<5;k++)
            {
                V r = Rad(k*Mathf.Tau/5);
                V mid = p.Lerp(tip,.3f+.08f*k);
                V edge = r.Cross(V.Up)*.023f;
                props.Tri(mid-edge,mid+edge,mid+r*.12f+V.Up*.077f,C("87903a"));
                props.Tri(tip-edge,tip+edge,tip+r*.071f+V.Up*(.018f*R()),petals);
            }
            props.Blob(tip,new(.026f,.024f,.026f),C("f39416"),4);
        }
        for (int side=-1;side<=1;side+=2)
        {
            for (int i=0;i<16;i++)
            {
                float z = 1.43f-i*.188f;
                float x = side*(1.55f+R()*.19f);
                float top = .21f+R()*.39f + .56f*Max(0,-z);
                float radius = .28f+R()*.41f;
                V centre = new(x,top,z);
                Color col = Tint(C("978a79"),.76f+.36f*R());
                V Pt(int j) => Rad(j*Mathf.Tau/6+i)*radius;
                for(int j=0;j<6;j++)
                {
                    V a = Pt(j), b = Pt(j+1);
                    V A = centre+.68f*a - V.Up*(.09f+.12f*a.X);
                    V B = centre+.68f*b - V.Up*(.09f+.12f*b.X);
                    rock.Tri(centre,B,A,col);
                    rock.Quad(A,B,centre+b-V.Up*1.67f,centre+a-V.Up*1.67f,col);
                }
                if (i%3==0) continue;
                for(int k=0;k<9;k++)
                {
                    V p=centre+Rad(k)*R()*.19f-V.Up*.046f;
                    props.Blob(p,new(.113f,.076f,.122f),Tint(C("74823c"),.65f+.45f*R()),5);
                    if(k<4) Flower(p,.17f+R()*.31f,i%2==0?C("ffd02a"):C("fff8e0"));
                }
            }
        }
        // Split edging across the lowest step.
        for(int i=-4;i<=4;i++)
            rock.Box(new(i*.344f,.058f,1.51f),new(.327f,.23f+R()*.073f,.32f+R()*.19f),
                Tint(C("968978"),.76f+.34f*R()),(R()-.5f)*.066f);
    }

    static void FieldKit(Shape props)
    {
        Color hide=C("673b24"), rim=C("dba663"), brass=C("f5bd59");
        for(int j=-1;j<=1;j+=2)
        {
            V strap = new(-1.06f+j*.158f,.498f,1.365f);
            props.Pole(strap-V.Right*.023f,strap+V.Right*.023f,.122f,.122f,hide);
            props.Box(strap+V.Back*.12f,new(.035f,.04f,.012f),brass);
        }
        V cup = new(-.326f,.518f,1.204f);
        props.Pole(cup,cup+V.Up*.206f,.081f,.093f,C("a46435"),10);
        props.Pole(cup+V.Up*.196f,cup+V.Up*.213f,.098f,.098f,rim,10);
        props.Pole(cup+V.Up*.213f,cup+V.Up*.214f,.078f,.078f,C("38241c"),10);
        for(int i=0;i<6;i++)
        {
            V Handle(int j) => cup + new V(.077f+.091f*Mathf.Sin(j*Mathf.Pi/6),.108f+.066f*Mathf.Cos(j*Mathf.Pi/6),0);
            props.Pole(Handle(i),Handle(i+1),.016f,.016f,rim,5);
        }
        for(int page=0;page<2;page++)
            for(int i=0;i<5;i++)
                props.Box(new(.30f+page*.25f,.544f,1.124f+.031f*i),new(i==4?.096f:.155f,.006f,.009f),hide);
    }


}
