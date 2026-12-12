using System.Windows.Controls.Primitives;
using System.Windows.Interop;
namespace Orbita;

public partial class Dashboard:Window
{
    readonly Runtime run;
    Config C=>run.C;
    Engine E=>run.E;
    readonly Grid content=new();
    readonly TextBlock status=Txt("",13,Mint,true),active=Txt("",14,Ink,true);
    readonly StackPanel nav=Col();
    readonly List<Button> navButtons=[];
    readonly DispatcherTimer monitor=new(){Interval=TimeSpan.FromMilliseconds(55)};
    public Action Quit=()=>{};
    int page,edited;
    ControllerView? drawing;
    TextBlock? values;
    public Dashboard(Runtime runtime){
        run=runtime;
        Title="Órbita  ·  Controle do PC";Background=ColorOf(Bg);Foreground=ColorOf(Ink);
        Icon=System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Orbita;component/Orbita.ico"));
        FontFamily=new FontFamily("Segoe UI");
        Width=Math.Min(1120,SystemParameters.WorkArea.Width);Height=Math.Min(800,SystemParameters.WorkArea.Height);
        MinWidth=840;MinHeight=550;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        edited=C.Selected;
        var root=new DockPanel{Background=ColorOf(Bg)};Content=root;
        var side=new DockPanel{Width=196,Background=ColorOf("#151925")};DockPanel.SetDock(side,Dock.Left);root.Add(side);
        var mark=new Image{Source=Icon,Width=32,Height=32};
        var logo=Row(mark,Txt("Órbita",25,Ink,true).Gap(9));DockPanel.SetDock(logo,Dock.Top);side.Add(logo.Gap(22,21,0,24));
        var foot=Col(Cap("Em uso"),active.Gap(0,4,0,15),Txt("Controle XInput",14,Ink,true),status.Gap(0,3,0,16),
            Btn("Pausar / retomar",()=>run.SetPaused(!run.UserPaused),PanelBg,Mint).Gap(0,0,0,8),
            Btn("Sair do aplicativo",()=>Quit(),PanelBg,Muted));
        DockPanel.SetDock(foot,Dock.Bottom);side.Add(foot.Gap(15,10,15,15));
        side.Add(nav.Gap(12,0,12));
        string[] tabs=["Perfis","Macros","Diagnóstico","Ajustes"];
        string[] icons=["\uE7FC","\uE8EF","\uE9D9","\uE713"];
        for(int i=0;i<tabs.Length;i++){
            int target=i;var button=Btn("",()=>Go(target));
            var ico=Txt(icons[i],16,Muted);ico.FontFamily=new FontFamily("Segoe MDL2 Assets");
            button.Content=Row(ico,Txt(tabs[i],15,Ink,true).Gap(12));
            button.HorizontalContentAlignment=HorizontalAlignment.Left;button.Height=45;
            nav.Add(button.Gap(0,2,0,2));navButtons.Add(button);
        }
        nav.Add(Box(Col(Txt("BACK  +  analógico D",12,Accent,true),Txt("Menu radial",13,Muted).Gap(0,3,0,14),
            Txt("START",13,Accent,true),Txt("Teclado virtual",13,Muted).Gap(0,3)),PanelBg,13).Gap(0,22));
        root.Add(content.Gap(27,21,25,18));
        run.Refresh=()=>{if(edited>=C.Profiles.Count)edited=C.Selected;Go(page);};
        run.Changed=()=>{RefreshStatus();if(page==0&&E.Mode is Layer.Game or Layer.Profile&&IsVisible)Dispatcher.BeginInvoke(()=>{if(page==0){edited=C.Selected;Go(0);}});};
        monitor.Tick+=(_,_)=>{if(IsVisible)RefreshStatus();};
        if(!run.Testing)monitor.Start();
        Closed+=(_,_)=>monitor.Stop();
        Go(0);
    }
    void RefreshStatus(){
        status.Text=E.Controller<0?"○   Desconectado":"●   Conectado  ·  "+(E.Controller+1);
        status.Foreground=ColorOf(E.Controller<0?Muted:Mint);
        active.Text=E.Paused?"Suspenso":C.Game?"Modo Jogo":C.Current.Name;
        var p=E.Latest;
        drawing?.Update(p);
        if(values!=null)values.Text=$"L   {p.LX,6}   {p.LY,6}         R   {p.RX,6}   {p.RY,6}\nLT  {p.LT,3}                        RT  {p.RT,3}\n"+string.Join("   ",Pad.Mask.Keys.Where(k=>p.Down(k)));
    }
    public void Go(int i){
        drawing=null;values=null;page=i;content.Children.Clear();
        for(int n=0;n<navButtons.Count;n++)navButtons[n].Background=ColorOf(n==i?"#393554":"#151925");
        var host=new DockPanel();
        content.Add(host);
        string[] title=["Perfis de controle","Macros","Diagnóstico","Ajustes"];
        var head=Txt(title[i],27,Ink,true);
        UIElement action=i switch {
            0=>Primary("+  Novo perfil",()=>EditProfile(true)),
            1=>Primary("+  Nova macro",()=>EditMacro(null)),
            _=>Btn("Voltar aos perfis",()=>Go(0))
        };
        var h=Pair(head,action).Gap(0,0,0,18);DockPanel.SetDock(h,Dock.Top);host.Add(h);
        switch(i){
            case 0:ProfilesPage(host);break;
            case 1:MacrosPage(host);break;
            case 2:Diagnosis(host);break;
            default:Settings(host);break;
        }
        RefreshStatus();
    }
    void ProfilesPage(DockPanel host){
        var p=C.Profiles[edited];
        var box=Combo(C.Profiles.Select((v,i)=>v.Name+(i==C.Selected&&!C.Game?"   ·   Ativo":"")),edited,i=>{edited=i;Go(0);});
        var game=Btn(C.Game?"Sair do Modo Jogo":"Modo Jogo",()=>E.Switch(C.Game?C.Selected:C.Profiles.Count),Tile,C.Game?Mint:Ink);
        var actions=Row(Btn("Editar perfil",()=>EditProfile(false)),game.Gap(9),Primary(!C.Game&&edited==C.Selected?"Ativo":"Ativar",()=>E.Switch(edited)).Gap(9));
        actions.Children[2].IsEnabled=C.Game||edited!=C.Selected;
        var controls=Pair(box.Gap(0,0,10),actions).Gap(0,0,0,16);
        DockPanel.SetDock(controls,Dock.Top);host.Add(controls);
        var body=host.Add(new Grid());
        body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(0.95,GridUnitType.Star)});
        body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1.05,GridUnitType.Star)});
        drawing=new ControllerView(b=>{if(Actions.Buttons.Contains(b))Bind(b);else Alert(this,b=="BACK"?"Segure BACK e escolha o perfil com o analógico direito.":"START abre ou fecha o teclado virtual.");}){MaxHeight=239};
        var left=Col(Box(Col(Pair(Cap("Controle"),Txt("XInput",12,Mint,true)),drawing.Gap(0,12,0,10),
            Paragraph("Clique em um botão do desenho para editar suas ações.",13)),PanelBg,17,15,Line));
        var sticks=Col(Cap("Analógicos").Gap(0,0,0,13));
        void Axis(string label,string current,Action<string> setter){
            var combo=Combo(Actions.Axes,Array.IndexOf(Actions.Axes,current),i=>{setter(Actions.Axes[i]);run.Save();});
            combo.Width=140;sticks.Add(Pair(Txt(label),combo).Gap(0,0,0,8));
        }
        Axis("Esquerdo",p.LeftAxis,v=>p.LeftAxis=v);Axis("Direito",p.RightAxis,v=>p.RightAxis=v);
        left.Add(Box(sticks,PanelBg,17,15,Line).Gap(0,13));
        left.Add(Paragraph(C.Game?"Modo Jogo ativo. Para voltar, segure "+string.Join(" + ",Actions.Returns[C.ReturnCombo])+" por 2 segundos.":"As alterações são salvas neste PC. Fechar a janela mantém o Órbita ativo junto ao relógio.",13).Gap(4,15,4));
        body.Add(ScrollBox(left.Gap(0,0,4)).Gap(0,0,12));
        var list=Col();
        foreach(string key in Actions.Buttons){
            var badge=Box(Txt(key,14,Accent,true),"#34304D",3,7);badge.Width=43;badge.Height=30;
            ((TextBlock)badge.Child).TextAlignment=TextAlignment.Center;
            var summary=C.Describe(p.Get(key));
            bool multi=p.Get(key,1).Kind!="None"||p.Get(key,2).Kind!="None";
            var label=Txt(summary,14,Ink,true);
            var sub=Txt("Duplo ou longo configurado",11,Mint);sub.Visibility=multi?Visibility.Visible:Visibility.Collapsed;
            var row=new DockPanel();DockPanel.SetDock(badge,Dock.Left);row.Add(badge.Gap(0,0,12));row.Add(Pair(Col(label,sub),Txt("›",20,Muted)));
            var b=Btn("",()=>Bind(key),PanelBg);b.Padding=new Thickness(10,6,12,6);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            b.Content=row;b.ToolTip=summary;list.Add(b.Gap(0,0,4,3));
        }
        var mappings=new DockPanel();
        var title=Pair(Cap("Botões e gestos"),Txt("Toque principal",12,Muted));DockPanel.SetDock(title,Dock.Top);mappings.Add(title.Gap(9,2,10,12));
        mappings.Add(ScrollBox(list));
        var card=Box(mappings,PanelBg,9,15,Line);Grid.SetColumn(card,1);body.Add(card);
    }
    void EditProfile(bool create){
        if(create&&C.Profiles.Count>=11){Alert(this,"O menu comporta 11 perfis e o Modo Jogo.");return;}
        var p=C.Profiles[edited];var panel=Col();var w=Dialog(this,create?"Novo perfil":"Editar perfil",455,panel);
        var name=new TextBox{Text=create?"":p.Name,MaxLength=24};
        panel.Add(Cap("Nome do perfil"));panel.Add(name.Gap(0,7,0,15));
        var layouts=new[]{"Desktop","YouTube","Twitch"};
        panel.Add(Cap(create?"Usar comandos de":"Reprodutor de referência"));
        var layout=panel.Add(Combo(layouts,Math.Max(0,Array.IndexOf(layouts,p.Layout))).Gap(0,7,0,18));
        panel.Add(Primary("Salvar perfil",()=>{
            var text=name.Text.Trim();
            if(text==""||text.Equals("Modo Jogo",StringComparison.OrdinalIgnoreCase)||C.Profiles.Any(q=>(create||q!=p)&&q.Name.Equals(text,StringComparison.OrdinalIgnoreCase))){Alert(w,"Escolha um nome diferente.");return;}
            string l=layouts[layout.SelectedIndex];
            if(create){p=Profile.Default(l);C.Profiles.Add(p);edited=C.Profiles.Count-1;}
            p.Layout=l;p.Name=text;w.Close();run.Save();
        }));
        if(!create&&C.Profiles.Count>1)panel.Add(Btn("Excluir perfil",()=>{
            if(!Confirm(w,"Excluir o perfil "+p.Name+"?"))return;
            var keep=C.Current;C.Profiles.RemoveAt(edited);edited=C.Selected=Math.Max(C.Profiles.IndexOf(keep),0);
            w.Close();E.Reset();run.Save();
        },Tile,Danger).Gap(0,9));
        w.ShowDialog();
    }
    void Bind(string key){
        var p=C.Profiles[edited];var panel=Col(Txt("Botão "+key,23,Ink,true),Txt(p.Name,14,Mint).Gap(0,4,0,8));
        var w=Dialog(this,"Mapeamento",490,panel,780);
        var editors=Enumerable.Range(0,3).Select(i=>{
            panel.Add(Cap(Actions.Gestures[i]).Gap(0,14,0,6));
            var entry=new StepEditor(C,p.Get(key,i),false);panel.Add(entry.View);return entry;
        }).ToArray();
        panel.Add(Paragraph("Quando há toque duplo, o toque simples aguarda a janela de reconhecimento.",13).Gap(0,12,0,15));
        panel.Add(Primary("Salvar ações",()=>{
            var steps=editors.Select(e=>e.Value).ToArray();
            foreach(var s in steps)if(Actions.Error(s)!=""){Alert(w,Actions.Error(s));return;}
            E.Release();for(int i=0;i<3;i++)p.Bind(key,i,steps[i]);w.Close();run.Save();
        }));
        w.ShowDialog();
    }
    void Diagnosis(DockPanel host){
        drawing=new ControllerView(_=>{}){MaxHeight=300};
        values=Txt("",15,Mint);values.FontFamily=new FontFamily("Consolas");values.Height=72;
        var slots=Combo(["Automático","Controle 1","Controle 2","Controle 3","Controle 4"],C.Slot+1,i=>{C.Slot=i-1;run.Reader.Slot=C.Slot;run.Save();});
        var panel=Col(Pair(Txt("Origem XInput",16,Ink,true),slots),
            Paragraph("Confira os eixos, gatilhos e botões. Use o Modo Jogo para testar sem enviar comandos ao PC.").Gap(0,12),drawing.Gap(0,18),Box(values,Bg,14),
            Btn(C.Game?"Retornar ao perfil":"Ativar Modo Jogo",()=>E.Switch(C.Game?C.Selected:C.Profiles.Count)).Gap(0,12));
        host.Add(ScrollBox(Box(panel,PanelBg,20,14,Line)));
    }
    void Settings(DockPanel host){
        var panel=Col();
        void Slide(string name,int min,int max,int value,Action<int> setter,string unit=""){
            var count=Txt(value+unit,14,Mint,true);
            var slider=new Slider{Minimum=min,Maximum=max,Value=value,IsSnapToTickEnabled=true,TickFrequency=1,Height=28};
            slider.ValueChanged+=(_,_)=>count.Text=((int)slider.Value)+unit;
            panel.Add(Pair(Txt(name,15,Ink,true),count).Gap(0,0,0,6));panel.Add(slider.Gap(0,0,0,12));
            apply+=()=>setter((int)slider.Value);
        }
        apply=()=>{};
        Slide("Velocidade do ponteiro",100,4000,C.Speed,v=>C.Speed=v," px/s");
        Slide("Velocidade da rolagem",1,50,C.Scroll,v=>C.Scroll=v," passos/s");
        Slide("Zona morta dos analógicos",5,45,C.Dead,v=>C.Dead=v,"%");
        Slide("Intervalo do toque duplo",150,600,C.DoubleMs,v=>C.DoubleMs=v," ms");
        Slide("Pressionamento longo",300,1500,C.HoldMs,v=>C.HoldMs=v," ms");
        var combo=Combo(Actions.Returns.Select(k=>string.Join(" + ",k)),C.ReturnCombo);combo.Width=188;
        panel.Add(Pair(Txt("Sair do Modo Jogo  ·  2 segundos"),combo));
        var boot=new CheckBox{Content="  Iniciar com o Windows, junto ao relógio",IsChecked=Program.Startup,Foreground=ColorOf(Ink),FontSize=15};
        panel.Add(boot.Gap(0,21,0,20));
        panel.Add(Primary("Salvar ajustes",()=>{
            try{Program.SetStartup(boot.IsChecked==true);apply();C.ReturnCombo=combo.SelectedIndex;run.Save();run.Popup.Toast("Ajustes salvos");}
            catch(Exception ex){Alert(this,ex.Message);}
        }));
        panel.Add(Paragraph("Ctrl + Alt + F8 interrompe a execução de macros. Os dados ficam em "+run.Store.FilePath,13).Gap(0,17));
        host.Add(ScrollBox(Box(panel,PanelBg,21,14,Line)));
    }
    Action apply=()=>{};
}
