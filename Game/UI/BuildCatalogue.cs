using Godot;
using System;
using V=Godot.Vector3;
using P=Godot.Vector2;

public partial class Main
{
    static readonly Part[][] groups = [
        [Part.Floor,Part.Slats,Part.Flagstone,Part.Stairs],
        [Part.Post,Part.Beam,Part.CrossFrame,Part.Portico],
        [Part.Wall,Part.HalfWall,Part.Rail,Part.Masonry],
        [Part.Doorway,Part.Window,Part.Shutter],
        [Part.Roof,Part.Thatch,Part.Slate,Part.Gable]
    ];
    static readonly string[] tabs=["Floors","Framing","Walls","Openings","Roofing"];
    bool choosing;
    int category;
    SubViewport icons;
    void Picker(bool open)
    {
        choosing=open;
        Input.MouseMode=open || testing || mode!="play"?Input.MouseModeEnum.Visible:Input.MouseModeEnum.Captured;
    }
    void MakeIcons()
    {
        // One isolated render of the actual construction meshes.
        icons=Add(this,new SubViewport { Size=new(800,640), OwnWorld3D=true, TransparentBg=true,
            Msaa3D=Viewport.Msaa.Msaa2X, RenderTargetUpdateMode=SubViewport.UpdateMode.Once });
        var camera=Add(icons,new Camera3D { Projection=Camera3D.ProjectionType.Orthogonal,Size=14,Position=new(0,0,9),Current=true });
        camera.Environment=new Godot.Environment { AmbientLightSource=Godot.Environment.AmbientSource.Color,
            AmbientLightColor=Colors.White,AmbientLightEnergy=.68f };
        Add(icons,new DirectionalLight3D { Rotation=new(-.82f,-.58f,0),LightEnergy=1.5f });
        foreach(var (part,mesh) in kit)
        {
            int i=(int)part;
            var model=Model(icons,mesh);
            model.Rotation=new(.43f,-.6f,0);
            model.Position=new V((i%5-2)*3.5f,(1.5f-i/5)*3.5f,0)-model.Basis*mesh.GetAabb().GetCenter();
        }
    }
    partial class Hud
    {
        static Rect2 TabBox(int i)=>new(148+190*i,637,185,39);
        static Rect2 Card(int i)=>new(148+237*i,684,229,123);
        public void Choose(P p)
        {
            for(int i=0;i<tabs.Length;i++) if(TabBox(i).HasPoint(p)) { game.category=i; return; }
            var list=groups[game.category];
            for(int i=0;i<list.Length;i++) if(Card(i).HasPoint(p))
            {
                game.SelectPart(list[i]); game.Picker(false); return;
            }
        }
        void Catalogue()
        {
            Main g=game;
            var mouse=GetLocalMousePosition();
            Panel(130,622,1340,246,.93f);
            for(int i=0;i<tabs.Length;i++)
            {
                var rect=TabBox(i);
                bool active=g.category==i;
                DrawRect(rect,active?gold:new Color(paper,g.choosing && rect.HasPoint(mouse)?.22f:.06f));
                Text((g.choosing?$"{i+1}   ":"")+tabs[i],rect.GetCenter().X,663,20,active?dark:paper,false,true);
            }
            var list=groups[g.category];
            for(int i=0;i<list.Length;i++)
            {
                var k=list[i]; int n=(int)k;
                var rect=Card(i);
                bool active=k==g.selected,hover=g.choosing && rect.HasPoint(mouse);
                DrawRect(rect,new Color(active?gold:paper,hover?.25f:active?.16f:.06f));
                if(active||hover) DrawRect(rect,active?gold:paper,false,2);
                DrawTextureRectRegion(g.icons.GetTexture(),new(rect.GetCenter().X-49,681,98,98),new((n%5)*160,(n/5)*160,160,160));
                Text(k==Part.CrossFrame?"Cross frame":k==Part.HalfWall?"Half wall":k.ToString(),rect.GetCenter().X,795,21,active?gold:paper,true,true);
                // Cost in the card's top corner, coral when the pack is short of it.
                Text(g.creative?"free":CostText(k),rect.End.X-8-sans.GetStringSize(g.creative?"free":CostText(k),HorizontalAlignment.Left,-1,15).X,702,15,g.Affordable(k)?paper:new Color("ff997c"));
            }
            Text(g.choosing?"Choose a piece":"Tab   Choose a piece",1127,664,23,gold,true);
            Text(g.choosing?"1–5   Switch category":"V   Next piece",1127,706,19,paper);
            Text(g.choosing?"Click a picture to build":"Q / E   Joint on new piece",1127,738,19,paper);
            Text(g.choosing?"Esc   Back":"Ctrl + Q / E   Target joint",1127,770,19,paper);
            Text(g.creative?"Creative   ·   no material cost":$"You carry   {g.data.Wood} wood   ·   {g.data.Stone} stone",1127,801,17,gold);
            Text(g.choosing?"Select a category above to browse all 19 pieces":"Left click   Place      Middle click   Dismantle      Right click   Close      Ctrl + wheel   Zoom      F7   Creative",800,848,20,paper,false,true);
        }
    }
}
