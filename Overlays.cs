namespace Orbita;
public class FloatingWindow:Window
{
    public FloatingWindow(double width,double height,bool pass=false){
        Width=width;Height=height;FontFamily=new FontFamily("Segoe UI");WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=Brushes.Transparent;Focusable=false;
        Native.Floating(this,pass);
    }
}
public class Radial:FloatingWindow
{
    readonly List<(System.Windows.Shapes.Path shape,TextBlock label,TextBlock symbol)> sectors=[];
    readonly TextBlock center=Txt("Escolha",20,Ink,true);
    readonly Config config;
    public Radial(Config cfg):base(494,494,true){
        config=cfg;
        var canvas=new Canvas{Width=490,Height=490};
        Content=new Viewbox{Child=canvas};
        var names=cfg.Profiles.Select(p=>p.Name).Append("Modo Jogo").ToList();
        double sweep=2*Math.PI/names.Count;
        Point Pt(double a,double r)=>new(245+r*Math.Sin(a),245-r*Math.Cos(a));
        for(int i=0;i<names.Count;i++){
            double mid=i*sweep,start=mid-sweep/2+0.012,end=mid+sweep/2-0.012;
            var path=new StreamGeometry();
            using(var g=path.Open()){
                g.BeginFigure(Pt(start,237),true,true);
                g.ArcTo(Pt(end,237),new Size(237,237),0,false,SweepDirection.Clockwise,true,false);
                g.LineTo(Pt(end,91),true,false);
                g.ArcTo(Pt(start,91),new Size(91,91),0,false,SweepDirection.Counterclockwise,true,false);
            }
            var shape=canvas.Add(new System.Windows.Shapes.Path{Data=path,Stroke=ColorOf("#525973"),StrokeThickness=1});
            string icon=i==names.Count-1?"\uE7FC":cfg.Profiles[i].Layout switch {"YouTube"=>"\uE768","Twitch"=>"\uE714",_=>"\uE7F4"};
            var glyph=Txt(icon,25,Mint);glyph.FontFamily=new FontFamily("Segoe MDL2 Assets");
            var name=Txt(names[i],names.Count>8?12:15,Ink,true);
            var group=Col(glyph.Gap(0,0,0,6),name);group.Width=Math.Min(122,840.0/names.Count);
            glyph.TextAlignment=name.TextAlignment=TextAlignment.Center;
            var pos=Pt(mid,164);
            Canvas.SetLeft(group,pos.X-group.Width/2);Canvas.SetTop(group,pos.Y-28);
            canvas.Add(group);sectors.Add((shape,name,glyph));
        }
        var help=Txt("Solte BACK",13,Muted);help.TextAlignment=center.TextAlignment=TextAlignment.Center;
        var circle=Box(Col(center,help.Gap(0,5)),Bg,9,87,Line);
        circle.Width=circle.Height=172;circle.Child.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        Canvas.SetLeft(circle,159);Canvas.SetTop(circle,159);canvas.Add(circle);Highlight(-1);
    }
    public void Highlight(int selected){
        for(int i=0;i<sectors.Count;i++){
            var item=sectors[i];bool on=i==selected;
            item.shape.Fill=ColorOf(on?Accent:i==config.Selected?"#333052":"#F51A1F2C");
            item.label.Foreground=ColorOf(on?Dark:Ink);item.symbol.Foreground=ColorOf(on?Dark:Mint);
        }
        center.Text=selected<0?"Cancelar":selected==config.Profiles.Count?"Modo Jogo":config.Profiles[selected].Name;
    }
}

public class Board:FloatingWindow
{
    readonly StackPanel body=new();
    readonly List<List<Button>> rows=[];
    readonly Action<string> emit;
    readonly Action close;
    int x=4,y=1;
    bool upper,numbers;
    public Board(Action<string> emit,Action close):base(910,354){
        this.emit=emit;this.close=close;
        var head=Pair(Txt("Teclado  ·  Português",17,Ink,true),Txt("X   Apagar      Y   Espaço      B   Fechar",14,Muted));
        var inner=Box(Col(head.Gap(4,0,4,12),body),"#FC151A26",18,20,"#545E7C");
        inner.Width=906;inner.Height=350;Content=new Viewbox{Child=inner};
        Draw();
    }
    void Draw(){
        rows.Clear();body.Children.Clear();
        var normal=new[]{"q w e r t y u i o p","a s d f g h j k l ç","⇧ z x c v b n m , ⌫","á à â ã é ê í ó ô õ ú"};
        var other=new[]{"1 2 3 4 5 6 7 8 9 0","! @ # $ % & * ( ) ⌫","- _ = + / ? ; : ' \"","[ ] { } < > \\ | ~ ^ \u0060"};
        foreach(var line in (numbers?other:normal).Append(numbers?"ABC Espaço . Enter Fechar":"123 Espaço . Enter Fechar")){
            var grid=body.Add(new Grid());var row=new List<Button>();rows.Add(row);
            foreach(var raw in line.Split(' ')){
                var s=upper&&raw.Length==1?raw.ToUpperInvariant():raw;
                grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(s=="Espaço"?3:s.Length>2?1.7:1,GridUnitType.Star)});
                var b=Btn(s,()=>Activate(s)); b.Focusable=false;b.Height=49;b.FontSize=s.Length>2?17:21;b.Padding=new Thickness(2);
                Grid.SetColumn(b,row.Count);grid.Add(b.Gap(3,3,3,3));row.Add(b);
            }
        }
        Highlight();
    }
    void Highlight(){
        x=Math.Clamp(x,0,rows[y].Count-1);
        foreach(var row in rows)foreach(var b in row){
            bool selected=b==rows[y][x];
            b.Background=ColorOf(selected?Accent:b.Content.ToString()=="Enter"?"#174D4B":Tile);
            b.Foreground=ColorOf(selected?Dark:Ink);
        }
    }
    public void Navigate(string s){
        switch(s){
            case "←":x=(x-1+rows[y].Count)%rows[y].Count;break;
            case "→":x=(x+1)%rows[y].Count;break;
            case "↑":case "↓":
                int old=rows[y].Count;
                y=(y+(s=="↑"?4:1))%5;x=(int)((x+.5)*rows[y].Count/old);break;
            case "Confirm":Activate(rows[y][x].Content.ToString()!);return;
            case "Cursor":
                Native.GetCursorPos(out var point);
                foreach(var row in rows)foreach(var b in row){
                    var pos=b.PointFromScreen(new Point(point.X,point.Y));
                    if(new Rect(b.RenderSize).Contains(pos)){Activate(b.Content.ToString()!);return;}
                }
                return;
            default:Activate(s);return;
        }
        Highlight();
    }
    void Activate(string s){
        switch(s){
            case "Fechar":close();return;
            case "⇧":upper=!upper;Draw();return;
            case "123":case "ABC":numbers=!numbers;Draw();return;
            case "Enter":emit("Enter");close();return;
            case "Espaço":emit(" ");return;
            default:emit(s);return;
        }
    }
}

public class Popups
{
    Radial? radial;Board? board;Window? notice;
    nint target;
    public void Close(){
        radial?.Close();radial=null;board?.Close();board=null;notice?.Close();notice=null;
    }
    public void Update(Engine e,Config c){
        Close();
        if(e.Mode==Layer.Radial){radial=new Radial(c);Position(radial,.5);}
        if(e.Mode==Layer.Keyboard){
            target=Native.GetForegroundWindow();
            board=new Board(s=>{
                if(Native.GetForegroundWindow()!=target||target==0){e.Reset();Toast("Selecione o campo de texto novamente.");return;}
                if(s is "Enter" or "⌫")Native.Chord(s=="Enter"?KeyCode.Enter:KeyCode.Back);
                else Native.TypeText(s);
            },e.Reset);
            Position(board,.94);
        }
    }
    public void Select(int index)=>radial?.Highlight(index);
    public void Navigate(string s)=>board?.Navigate(s);
    public void Toast(string text){
        notice?.Close();
        var w=notice=new FloatingWindow(406,60,true);
        var label=Txt(text,16,Ink,true);label.TextAlignment=TextAlignment.Center;
        w.Content=Box(label,"#FA202637",11,16,"#70689A");
        Position(w,.08);After(1950,()=>{if(notice==w){w.Close();notice=null;}});
    }
}
