using System.Windows.Interop;
namespace Orbita;

public class StepEditor
{
    public readonly StackPanel View=Col();
    readonly ComboBox type,macro;
    readonly TextBox data=new(){MaxLength=4096};
    readonly Button pick;
    readonly TextBlock hint=Paragraph("",12);
    readonly List<string> choices;
    readonly Config config;
    string Kind=>choices[Math.Max(0,type.SelectedIndex)];
    public Step Value=>new(Kind,Kind=="Macro"?config.Macros.ElementAtOrDefault(macro.SelectedIndex)?.Id??"":
        Kind is "App" or "Url" or "Key" or "Wait" or "Point"?data.Text.Trim():Kind=="Text"?data.Text:"");
    public StepEditor(Config c,Step step,bool inside){
        config=c;
        choices=Actions.Names.Keys.Where(k=>inside?k is not ("Macro" or "None"):k is not ("Wait" or "Point")).ToList();
        type=Combo(choices.Select(k=>Actions.Names[k]),Math.Max(0,choices.IndexOf(step.Kind)));
        macro=Combo(c.Macros.Select(m=>m.Name),c.Macros.Count==0?-1:Math.Max(0,c.Macros.FindIndex(m=>m.Id==step.Data)));
        pick=Btn("Procurar",()=>{
            var d=new Microsoft.Win32.OpenFileDialog{Filter="Aplicativos (*.exe)|*.exe",CheckFileExists=true};
            if(d.ShowDialog()==true)data.Text=d.FileName;
        });
        View.Add(type);View.Add(macro.Gap(0,6));
        var line=View.Add(Pair(data,pick.Gap(6)).Gap(0,6));
        View.Add(hint.Gap(0,4));
        void Render(){
            var k=Kind;bool input=k is "App" or "Url" or "Key" or "Wait" or "Text" or "Point";
            line.Visibility=input?Visibility.Visible:Visibility.Collapsed;
            macro.Visibility=k=="Macro"&&c.Macros.Count>0?Visibility.Visible:Visibility.Collapsed;
            pick.Visibility=k=="App"?Visibility.Visible:Visibility.Collapsed;
            hint.Text=k switch{
                "Key"=>"Exemplos: Ctrl+T, Shift+Tab, Enter, Win+D, F11",
                "Point"=>"Coordenadas em pixels. Exemplo: 320,450",
                "Url"=>"Endereço completo com https://",
                "Text"=>"Salvo como texto simples. Não inclua senhas.",
                "Wait"=>"De 1 a 600000 milissegundos.",
                "Macro" when c.Macros.Count==0=>"Crie uma macro na aba Macros primeiro.",
                _=>""
            };
            hint.Visibility=hint.Text==""?Visibility.Collapsed:Visibility.Visible;
            data.Text=k==step.Kind?step.Data:k=="Wait"?"500":"";
        }
        type.SelectionChanged+=(_,_)=>Render();Render();
    }
}

public partial class Dashboard
{
    void MacrosPage(DockPanel host){
        var list=Col();
        list.Add(Paragraph("Monte sequências de comandos ou grave uma demonstração. Depois, escolha a macro no mapeamento de um botão.").Gap(0,0,0,18));
        if(C.Macros.Count==0){
            list.Add(Box(Col(Txt("Sua primeira macro",21,Ink,true),
                Paragraph("Exemplo de uma sequência para abrir o YouTube e chamar o teclado.").Gap(0,6,0,15),
                Box(Txt("01     Abrir o YouTube     →     02     Aguardar 2 s     →     03     Teclado virtual",14,Accent,true),Bg),
                Btn("Editar este exemplo",()=>EditMacro(null,true)).Gap(0,15)),PanelBg,22,15,Line));
        }
        foreach(var m in C.Macros){
            list.Add(Box(Pair(Col(Txt(m.Name,17,Ink,true),Txt(m.Steps.Count+" ações  ·  "+m.Steps.Where(s=>s.Kind=="Wait").Sum(s=>long.Parse(s.Data))+" ms de pausas",13,Muted).Gap(0,4)),
                Row(Btn("Editar",()=>EditMacro(m)),Btn("Testar",()=>Test(m),Tile,Mint).Gap(7))),PanelBg,17,12,Line).Gap(0,0,0,10));
        }
        list.Add(Paragraph("Para interromper uma macro, use Ctrl + Alt + F8 ou o ícone ao lado do relógio.",13).Gap(0,18));
        host.Add(ScrollBox(list));
    }
    async void Test(Sequence seq){
        if(C.Game||run.Running){Alert(this,"Saia do Modo Jogo ou aguarde a macro atual.");return;}
        if(!Confirm(this,"Executar as ações reais de “"+seq.Name+"” em 3 segundos? Confira os cliques e a janela de destino. Ctrl+Alt+F8 interrompe a sequência."))return;
        Hide();await run.Play(seq,3000);
    }
    void EditMacro(Sequence? original,bool example=false){
        var steps=original?.Steps.ToList()??new List<Step>();
        if(example)steps.AddRange([new("Url","https://www.youtube.com/"),new("Wait","2000"),new("Keyboard")]);
        var name=new TextBox{Text=original?.Name??(example?"YouTube e teclado":""),MaxLength=42};
        var panel=Col(Cap("Nome da macro"),name.Gap(0,5,0,17));
        var w=Dialog(this,original==null?"Nova macro":"Editar macro",670,panel,850);
        var list=Col();
        void Edit(int index=-1){
            var entry=new StepEditor(C,index<0?new Step("Key"):steps[index],true);
            var inner=Col(Cap("Ação").Gap(0,0,0,7),entry.View);
            var modal=Dialog(w,index<0?"Adicionar ação":"Editar ação",470,inner);
            inner.Add(Primary("Confirmar",()=>{
                var step=entry.Value;var err=Actions.Error(step,true);
                if(err.Length>0){Alert(modal,err);return;}
                if(index<0)steps.Add(step);else steps[index]=step;
                modal.Close();Render();
            }).Gap(0,16));
            modal.ShowDialog();
        }
        void Swap(int from,int to){
            if(to<0||to>=steps.Count)return;
            (steps[from],steps[to])=(steps[to],steps[from]);Render();
        }
        void Render(){
            list.Children.Clear();
            if(steps.Count==0)list.Add(Paragraph("Adicione uma ação ou inicie uma gravação.").Gap(8,12));
            for(int i=0;i<steps.Count;i++){
                int n=i;var s=steps[i];var title=Txt($"{i+1:00}   {s.Label}",14,Ink,true);
                var edit=Btn("",()=>Edit(n),PanelBg);edit.Content=title;edit.HorizontalContentAlignment=HorizontalAlignment.Left;
                var controls=Row(Btn("↑",()=>Swap(n,n-1)),Btn("↓",()=>Swap(n,n+1)).Gap(4),
                    Btn("×",()=>{steps.RemoveAt(n);Render();},Tile,Danger).Gap(4));
                list.Add(Pair(edit,controls).Gap(0,0,6,5));
            }
        }
        void Record(){
            if(run.Running||C.Game){Alert(w,"Saia do Modo Jogo ou aguarde a macro atual.");return;}
            var opt=new CheckBox{Content="  Incluir o texto digitado somente nesta sessão",Foreground=ColorOf(Ink),FontSize=14};
            var box=Col(Txt("Gravar uma demonstração",20,Ink,true),
                Paragraph("Uma camada transparente cobrirá o monitor desta janela. Demonstre os cliques, a rolagem e os atalhos na camada. Os comandos só serão reproduzidos ao executar a macro.").Gap(0,10),
                Paragraph("F9 conclui. Esc ou sair da janela descarta. Não digite informações privadas.").Gap(0,10,0,15),opt);
            var d=Dialog(w,"Gravação",505,box);
            box.Add(Primary("Iniciar gravação",()=>d.DialogResult=true).Gap(0,17));
            if(d.ShowDialog()!=true)return;
            var rec=new Recorder(w,opt.IsChecked==true);
            run.Recording=true;E.Paused=true;E.Release();
            try{
                w.Opacity=Opacity=0;
                if(rec.ShowDialog()==true){steps.AddRange(rec.Log.Steps);Render();}
            }finally{w.Opacity=Opacity=1;run.Recording=false;E.Paused=run.UserPaused;E.Release();w.Activate();}
        }
        panel.Add(Pair(Cap("Sequência"),Row(Btn("+  Adicionar",()=>Edit()),Btn("●  Gravar",Record,Tile,Danger).Gap(7))));
        var scroll=ScrollBox(list);scroll.Height=283;panel.Add(Box(scroll,Bg,8,10,Line).Gap(0,10,0,10));
        panel.Add(Paragraph("Clique em uma ação para editar. As setas mudam a ordem. Posições de mouse dependem da localização da janela.",13));
        panel.Add(Primary("Salvar macro",()=>{
            var text=name.Text.Trim();
            if(text==""||steps.Count==0||C.Macros.Any(m=>m!=original&&m.Name.Equals(text,StringComparison.OrdinalIgnoreCase))){Alert(w,"Informe um nome único e inclua pelo menos uma ação.");return;}
            var m=original??new Sequence();m.Name=text;m.Steps=steps;
            if(original==null)C.Macros.Add(m);
            w.Close();run.Save();
        }).Gap(0,18));
        if(original!=null)panel.Add(Btn("Excluir macro",()=>{
            if(!Confirm(w,"Excluir a macro e remover os atalhos associados?"))return;
            foreach(var p in C.Profiles)foreach(var kv in p.Map.Where(k=>k.Value.Kind=="Macro"&&k.Value.Data==original.Id).ToArray())p.Map.Remove(kv.Key);
            C.Macros.Remove(original);w.Close();run.Save();
        },Tile,Danger).Gap(0,7));
        Render();w.ShowDialog();
    }
}

public class Recording(bool includeText)
{
    public readonly List<Step> Steps=[];
    long last=-1;
    public void Add(Step step,long now){
        if(step.Kind=="Text"&&!includeText)return;
        if(step.Kind=="Key"&&!includeText&&IsTextKey(step.Data))return;
        if(last>=0&&now-last>=40)Steps.Add(new Step("Wait",Math.Min(now-last,600000).ToString()));
        Steps.Add(step);last=now;
    }
    static bool IsTextKey(string data){
        var k=Native.ParseKeys(data);
        if(k.Any(a=>a is KeyCode.ControlKey or KeyCode.Menu or KeyCode.LWin))return false;
        return k.Length==0||(int)k[^1] is >=48 and <=90 or >=96 and <=111 or >=186 or 32;
    }
}

public class Recorder:Window
{
    public readonly Recording Log;
    readonly TextBlock count=Txt("",14,Ink,true);
    bool active;
    public Recorder(Window owner,bool withText){
        Owner=owner;Log=new Recording(withText);WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Topmost=true;ShowInTaskbar=false;Background=ColorOf("#32101527");
        var area=Forms.Screen.FromHandle(new WindowInteropHelper(owner).Handle).Bounds;
        var dpi=VisualTreeHelper.GetDpi(owner);Left=area.Left/dpi.DpiScaleX;Top=area.Top/dpi.DpiScaleY;
        Width=area.Width/dpi.DpiScaleX;Height=area.Height/dpi.DpiScaleY;
        var toolbar=Box(Row(Txt("●  Gravando",15,Danger,true),Txt(withText?"Texto ativo":"Sem texto",14,Muted).Gap(15),count.Gap(15),
            Primary("Concluir · F9",()=>End(true)).Gap(18),Btn("Descartar · Esc",()=>End(false)).Gap(7)),PanelBg,10,14,Accent);
        toolbar.HorizontalAlignment=HorizontalAlignment.Center;toolbar.VerticalAlignment=VerticalAlignment.Top;
        var border=Box(toolbar,"#01000000",7,0,Accent);border.BorderThickness=new Thickness(3);Content=border;
        ContentRendered+=(_,_)=>{active=true;if(ShowActivated)Focus();};
        Deactivated+=(_,_)=>{if(active)End(false);};
        PreviewKeyDown+=(_,e)=>{
            if(!active)return;
            var key=e.Key==Key.System?e.SystemKey:e.Key;
            if(key is Key.F9 or Key.Escape){e.Handled=true;End(key==Key.F9);return;}
            if(key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin)return;
            var mods=Keyboard.Modifiers;
            if((mods&(ModifierKeys.Control|ModifierKeys.Alt|ModifierKeys.Windows))==0&&
                key is not (Key.Enter or Key.Back or Key.Tab or Key.Delete or Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End or Key.PageUp or Key.PageDown or >=Key.F1 and <=Key.F24))return;
            var value=(mods.HasFlag(ModifierKeys.Control)?"Ctrl+":"")+(mods.HasFlag(ModifierKeys.Shift)?"Shift+":"")+
                (mods.HasFlag(ModifierKeys.Alt)?"Alt+":"")+(mods.HasFlag(ModifierKeys.Windows)?"Win+":"")+(KeyCode)KeyInterop.VirtualKeyFromKey(key);
            if(Native.ParseKeys(value).Length>0)Append(new("Key",value));
            e.Handled=true;
        };
        PreviewTextInput+=(_,e)=>{if(active&&withText&&e.Text.Length>0&&!e.Text.Any(char.IsControl))Append(new("Text",e.Text));e.Handled=true;};
        MouseDown+=(_,e)=>{
            if(!active||toolbar.IsMouseOver)return;
            PointStep();Append(new(e.ChangedButton switch{MouseButton.Right=>"Right",MouseButton.Middle=>"Middle",_=>"Left"}));
            e.Handled=true;
        };
        MouseWheel+=(_,e)=>{if(active&&!toolbar.IsMouseOver){PointStep();Append(new(e.Delta>0?"WheelUp":"WheelDown"));}};
    }
    void PointStep(){Native.GetCursorPos(out var pt);Append(new("Point",$"{pt.X},{pt.Y}"));}
    void Append(Step s){Log.Add(s,Environment.TickCount64);count.Text=Log.Steps.Count+" passos";}
    void End(bool keep){active=false;DialogResult=keep;}
}
