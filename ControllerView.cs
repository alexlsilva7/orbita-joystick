using System.Windows.Shapes;
namespace Orbita;

public class ControllerView:Viewbox
{
    readonly Canvas art=new(){Width=460,Height=266};
    readonly Dictionary<string,Border> buttons=[];
    readonly Dictionary<string,TextBlock> labels=[];
    readonly Action<string> click;
    readonly List<Border> sticks=[];
    readonly List<(double x,double y)> centers=[];
    public ControllerView(Action<string> click){
        this.click=click;Child=art;Stretch=Stretch.Uniform;
        var body=Figure("M 112,35 C 71,35 53,59 39,108 L 15,209 C 7,251 43,264 67,244 L 124,190 Q 135,179 152,179 L 308,179 Q 325,179 336,190 L 393,244 C 417,264 453,251 445,209 L 421,108 C 407,59 389,35 348,35 Q 230,51 112,35 Z","#30394E","#556480",2);
        art.Add(body);
        art.Add(Figure("M 60,132 Q 98,159 125,185 L 62,240 C 41,252 18,241 25,208 Z","#252C3F",Tile,1));
        art.Add(Figure("M 400,132 Q 362,159 335,185 L 398,240 C 419,252 442,241 435,208 Z","#252C3F",Tile,1));
        foreach(var (x,l) in new[]{(102,"L"),(358,"R")}){
            Key(l+"T",x,15,67,25,9,Mint);
            Key(l+"B",x,44,87,24,9,Ink);
        }
        Stick("L3",108,104);Stick("R3",296,155);
        Key("BACK",182,88,45,23,11,Muted);Key("START",278,88,46,23,11,Muted);
        var logo=Key("Ó",230,79,36,36,18,Accent);logo.IsHitTestVisible=false;
        Key("↑",167,127,24,25,5,Ink);Key("↓",167,177,24,25,5,Ink);
        Key("←",142,152,25,24,5,Ink);Key("→",192,152,25,24,5,Ink);
        Key("Y",357,78,28,28,14,"#F5D58C");Key("B",388,108,28,28,14,"#FF9897");
        Key("A",357,138,28,28,14,Mint);Key("X",326,108,28,28,14,"#89C6FF");
    }
    static System.Windows.Shapes.Path Figure(string d,string fill,string border,int thickness)=>new(){
        Data=Geometry.Parse(d),Fill=ColorOf(fill),Stroke=ColorOf(border),StrokeThickness=thickness};
    Border Key(string key,double x,double y,double width,double height,int radius,string fg){
        var text=Txt(key,key.Length>2?10:14,fg,true);text.TextAlignment=TextAlignment.Center;
        var item=Box(text,Bg,0,radius,"#515A74");
        item.Width=width;item.Height=height;item.Cursor=Cursors.Hand;
        item.MouseLeftButtonUp+=(_,_)=>click(key);
        item.MouseEnter+=(_,_)=>item.BorderBrush=ColorOf(Mint);
        item.MouseLeave+=(_,_)=>item.BorderBrush=ColorOf("#515A74");
        item.ToolTip=key switch{"BACK"=>"Menu radial","START"=>"Teclado virtual",_=>"Configurar "+key};
        Canvas.SetLeft(item,x-width/2);Canvas.SetTop(item,y-height/2);
        art.Add(item);buttons[key]=item;labels[key]=text;return item;
    }
    void Stick(string key,double x,double y){
        var ring=art.Add(new Ellipse{Width=67,Height=67,Stroke=ColorOf(key=="L3"?Mint:Accent),StrokeThickness=2.5,Fill=ColorOf("#131726")});
        Canvas.SetLeft(ring,x-33.5);Canvas.SetTop(ring,y-33.5);
        sticks.Add(Key(key,x,y,47,47,24,Muted));centers.Add((x,y));
    }
    public void Update(Pad pad){
        foreach(var(k,b) in buttons){
            if(k=="Ó")continue;
            var active=pad.Down(k);
            b.Background=ColorOf(active?Accent:Bg);
            labels[k].Opacity=active?.8:1;
            if(active)labels[k].Foreground=ColorOf(Dark);
            else if(labels[k].Foreground==ColorOf(Dark))labels[k].Foreground=ColorOf(k switch{
                "Y"=>"#F5D58C","B"=>"#FF9897","A" or "RT" or "LT"=>Mint,"X"=>"#89C6FF",_=>Ink});
        }
        for(int i=0;i<2;i++){
            Canvas.SetLeft(sticks[i],centers[i].x-23.5+(i==0?pad.LX:pad.RX)*.00026);
            Canvas.SetTop(sticks[i],centers[i].y-23.5-(i==0?pad.LY:pad.RY)*.00026);
        }
    }
}
