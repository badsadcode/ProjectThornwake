using Godot;
using System;
using System.Linq;
using V=Godot.Vector3;
using P=Godot.Vector2;

public partial class Main
{
    // Categories and their pieces come from Content/pieces.json.
    static Part[][] groups => Part.Groups;
    static string[] tabs => Part.Categories.ToArray();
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
        // Five 160 px cells per row, as many rows as there are pieces in Content/pieces.json.
        int rows=(Part.All.Count+4)/5;
        icons=Add(this,new SubViewport { Size=new(800,rows*160), OwnWorld3D=true, TransparentBg=true,
            Msaa3D=Viewport.Msaa.Msaa2X, RenderTargetUpdateMode=SubViewport.UpdateMode.Once });
        var camera=Add(icons,new Camera3D { Projection=Camera3D.ProjectionType.Orthogonal,Size=rows*3.5f,Position=new(0,0,9),Current=true });
        camera.Environment=new Godot.Environment { AmbientLightSource=Godot.Environment.AmbientSource.Color,
            AmbientLightColor=Colors.White,AmbientLightEnergy=.68f };
        Add(icons,new DirectionalLight3D { Rotation=new(-.82f,-.58f,0),LightEnergy=1.5f });
        foreach(var part in Part.All)   // each piece once, in its default material
        {
            int i=part.Index;
            var mesh=KitFor(part,null);
            var model=Model(icons,mesh);
            model.Rotation=new(.43f,-.6f,0);
            model.Position=new V((i%5-2)*3.5f,((rows-1)/2f-i/5)*3.5f,0)-model.Basis*mesh.GetAabb().GetCenter();
        }
    }
    partial class Hud
    {
        // Tabs and cards share the row left of the help column (x 148..1110) and shrink to fit
        // however many categories and pieces Content/pieces.json defines.
        const float RowWidth=962;
        static float TabWidth=>Mathf.Min(190,RowWidth/tabs.Length);
        static float CardWidth(int count)=>Mathf.Min(237,RowWidth/Mathf.Max(1,count));
        static Rect2 TabBox(int i)=>new(148+TabWidth*i,637,TabWidth-5,39);
        static Rect2 Card(int i,int count)=>new(148+CardWidth(count)*i,684,CardWidth(count)-8,123);
        public void Choose(P p)
        {
            for(int i=0;i<tabs.Length;i++) if(TabBox(i).HasPoint(p)) { game.category=i; return; }
            var list=groups[game.category];
            for(int i=0;i<list.Length;i++) if(Card(i,list.Length).HasPoint(p))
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
                int tabSize=TabWidth<150?16:20;
                Text((g.choosing?$"{(i+1)%10}  ":"")+tabs[i],rect.GetCenter().X,663,tabSize,active?dark:paper,false,true);
            }
            var list=groups[g.category];
            for(int i=0;i<list.Length;i++)
            {
                var k=list[i]; int n=k.Index;
                var rect=Card(i,list.Length);
                bool active=k==g.selected,hover=g.choosing && rect.HasPoint(mouse);
                DrawRect(rect,new Color(active?gold:paper,hover?.25f:active?.16f:.06f));
                if(active||hover) DrawRect(rect,active?gold:paper,false,2);
                DrawTextureRectRegion(g.icons.GetTexture(),new(rect.GetCenter().X-49,681,98,98),new((n%5)*160,(n/5)*160,160,160));
                int nameSize=rect.Size.X<200?15:21;
                Text(k.Name,rect.GetCenter().X,795,nameSize,active?gold:paper,true,true);
                // Cost in the card's top corner, coral when the pack is short of it.
                string chosen=k==g.selected?g.material:null;   // the selected card shows its chosen material's cost
                string price=g.creative?"free":CostText(k,chosen);
                int priceSize=rect.Size.X<200?12:15;
                Text(price,rect.End.X-6-sans.GetStringSize(price,HorizontalAlignment.Left,-1,priceSize).X,700,priceSize,g.Affordable(k,chosen)?paper:new Color("ff997c"));
            }
            Text(g.choosing?"Choose a piece":"Tab   Choose a piece",1127,664,23,gold,true);
            Text(g.choosing?(tabs.Length>9?"1–9, 0   Switch category":$"1–{tabs.Length}   Switch category"):g.selected.Materials.Count>1?"V   Next piece      X   Material":"V   Next piece",1127,706,19,paper);
            Text(g.choosing?"Click a picture to build":"Q / E   Joint on new piece",1127,738,19,paper);
            Text(g.choosing?"Esc   Back":"Ctrl + Q / E   Target joint",1127,770,19,paper);
            // What the pack holds of the items this category's pieces cost.
            var needed=list.SelectMany(p=>p.Materials.Count>0?p.Materials.Select(m=>p.CostFor(m)):[p.Cost]).SelectMany(c=>c.Keys).Distinct();
            Text(g.creative?"Creative   ·   no material cost":"You carry   "+string.Join("   ·   ",needed.Select(i=>$"{g.data.Count(i)} {ItemWord(i,g.data.Count(i))}")),1127,801,17,gold);
            Text(g.choosing?$"Select a category above to browse all {Part.All.Count} pieces":"Left click   Place      Middle click   Dismantle      Right click   Close      Ctrl + wheel   Zoom      F7   Creative",800,848,20,paper,false,true);
        }
    }
}
