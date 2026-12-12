using System.Windows.Media.Imaging;
namespace Orbita;

public static class Checks
{
    public static int Run(string dir){
        Directory.CreateDirectory(dir);
        List<string> log=[];
        void Check(bool ok,string test){if(!ok)throw new Exception("Falhou: "+test); log.Add("OK  "+test);}
        try{
            var store=new Storage(Path.Combine(dir,Guid.NewGuid().ToString("N")));
            var c=store.Load();
            Check(c.Valid()&&c.Current.Name=="Desktop","Perfis iniciais");
            var e=new Engine(c);
            List<string> events=[];long t=0;
            e.Run=s=>events.Add(s.Kind+":"+s.Data);e.Click=(s,d)=>events.Add(s+d);e.Move=(x,y)=>events.Add("move");
            e.Scroll=d=>events.Add("scroll");e.Key=k=>events.Add(k);
            void Frame(int buttons=0,int wait=10,int rx=0,int ry=0,int trigger=0,int lx=0,int id=0){
                t+=wait;e.Tick(id,new Pad{Buttons=(ushort)buttons,RX=(short)rx,RY=(short)ry,RT=(byte)trigger,LX=(short)lx},t);
            }
            Frame();Frame(lx:200);Check(events.Count==0,"Repouso e zona morta");
            Frame(lx:30000);Check(events.Contains("move"),"Movimento");
            Frame(trigger:200);Frame(trigger:70);Frame(id:-1);Frame(trigger:130);Frame();
            Check(events.Count(s=>s=="LeftTrue")==1&&events.Last()=="LeftFalse","Arraste, desconexão e reconexão sem clique extra");
            events.Clear();Frame(32);Frame(32,rx:30000);Frame(rx:30000);Frame(ry:30000);Frame();
            Check(c.Current.Name=="YouTube"&&events.Count==0,"Menu radial e bloqueio da rolagem residual");
            Frame(32);Frame(32,ry:-30000);Frame(32);Frame();Frame();
            Check(c.Selected==1,"Cancelar no centro");
            for(int i=0;i<10;i++)Frame(ry:30000);
            Check(events.Contains("scroll"),"Rolagem proporcional");
            events.Clear();Frame(16);Frame();Frame(1);Frame();Frame(4096);Frame();Frame(16);Frame();
            Check(events.SequenceEqual(new[]{"↑","Confirm"})&&e.Mode==Layer.Profile,"Teclado tem prioridade e START fecha");
            e.Switch(3);Frame();Frame(192);Frame(192,1999);Frame();Frame(16);Frame();
            Check(e.Mode==Layer.Game,"Modo Jogo ignora gestos curtos e START");
            Frame(192);Frame(192,2000);Frame(64);Frame();Frame();
            Check(e.Mode==Layer.Profile&&c.Selected==1,"Retorno após dois segundos e soltura completa");
            c.Current.Bind("A",1,new("Mute"));c.Current.Bind("A",2,new("Full"));
            events.Clear();Frame(4096);Frame();Frame(wait:290);Frame(4096);Frame();Frame(4096);Frame();Frame(4096);Frame(4096,600);Frame();
            Check(events.SequenceEqual(new[]{"Play:","Mute:","Full:"}),"Toque, duplo, longo sem repetição");
            var rec=new Recording(true);rec.Add(new("Text","ação"),10);rec.Add(new("Key","Ctrl+T"),130);
            Check(rec.Steps.Count==3&&rec.Steps[1].Data=="120","Intervalos e texto permitido");
            var safe=new Recording(false);safe.Add(new("Text","ação"),20);safe.Add(new("Key","A"),40);safe.Add(new("Key","Ctrl+T"),100);
            Check(safe.Steps.Count==1&&safe.Steps[0].Kind=="Key","Nova sessão sem texto nem letras isoladas");
            Check(Actions.Error(new("Url","file:///C:/test"))!=""&&Native.ParseKeys("Ctrl+Shift+Tab").Length==3,"Validação de ações");
            c.Macros.Add(new Sequence{Steps=rec.Steps});store.Save(c);store.Save(c);
            var reloaded=store.Load();Check(reloaded.Macros.Count==1&&reloaded.Current.Get("A",1).Kind=="Mute","Persistência de gestos e macros");
            File.WriteAllText(store.FilePath,"{");Check(store.Load().Macros.Count==1,"Recuperação de arquivo inválido");
            var entered=new List<string>();var board=new Board(entered.Add,()=>{});
            board.Navigate("Confirm");board.Navigate("→");board.Navigate("Confirm");board.Navigate("Espaço");
            Check(string.Concat(entered)=="gh ","Digitação pelo direcional");
            var device=Enumerable.Range(0,4).Where(i=>Native.Read(i,out _)).ToList();
            log.Add("XInput no PC: "+(device.Count==0?"nenhum controle ativo":string.Join(", ",device.Select(i=>"porta "+(i+1)))));
            if(device.Count>0&&Native.Read(device[0],out var pad))log.Add($"Leitura real: botões {pad.Buttons}, analógicos {pad.LX}/{pad.LY}, {pad.RX}/{pad.RY}, gatilhos {pad.LT}/{pad.RT}");
            Check(Marshal.SizeOf<Pad>()==16,"Estrutura XInput");
            void Render(FrameworkElement root,string name,int w,int h){
                root.Measure(new Size(w,h));root.Arrange(new Rect(0,0,w,h));root.UpdateLayout();
                var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bmp.Render(root);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
                using var file=File.Create(Path.Combine(dir,name+".png"));png.Save(file);
            }
            using var run=new Runtime(new Storage(Path.Combine(dir,"ui")),true);
            var window=new Dashboard(run);
            if(device.Count>0)run.E.Tick(device.First(),default,0);
            Render((FrameworkElement)window.Content,"perfis",1080,728);
            window.Go(1);Render((FrameworkElement)window.Content,"macros",980,640);
            window.Go(2);Render((FrameworkElement)window.Content,"diagnostico",980,640);
            window.Go(3);Render((FrameworkElement)window.Content,"ajustes",980,660);
            var radial=new Radial(c);radial.Highlight(1);
            Render((FrameworkElement)radial.Content,"menu",490,490);
            Render((FrameworkElement)board.Content,"teclado",910,355);
            var editor=new StepEditor(c,new Step("Key","Ctrl+A"),false);
            Render(editor.View,"editar",480,140);
            Check(editor.Value.Data=="Ctrl+A","Editor visual e renderização de sete telas");
            var custom=new Config();
            var eng=new Engine(custom);
            List<Step> launched=[];
            eng.Run=launched.Add;
            eng.Tick(0,default,0);
            eng.Tick(0,new Pad{Buttons=1},10);eng.Tick(0,new Pad{Buttons=1},400);
            Check(launched.Count==2 && launched.All(s=>s.Kind=="Up"),"Repetição do volume");
            eng.Tick(0,new Pad{Buttons=32},500);eng.Tick(0,new Pad{Buttons=32,RX=-31000},510);
            eng.Tick(0,new Pad{RX=-31000},520);
            Check(eng.Mode==Layer.Game,"Entrar no Modo Jogo pelo radial");
            Check(Engine.Sector(0,32000,4)==0&&Engine.Sector(30000,0,4)==1&&Engine.Sector(0,-30000,4)==2&&Engine.Sector(-32000,0,4)==3,"Quatro direções do menu radial");
            var radialConfig=new Config();
            var selection=new Engine(radialConfig);
            selection.Tick(0,default,0);
            selection.Tick(0,new Pad{Buttons=32,RX=30000},10);
            selection.Tick(0,new Pad{RX=30000},20);
            Check(radialConfig.Current.Name=="YouTube","Seleção radial usa a posição ao soltar BACK");
            selection.Tick(0,default,30);
            selection.Tick(0,new Pad{Buttons=32,RX=-30000},40);
            selection.Tick(0,new Pad{Buttons=32,RX=-30000},50);
            selection.Tick(0,default,60);
            Check(!radialConfig.Game&&radialConfig.Current.Name=="YouTube","Retorno ao centro cancela mesmo com última seleção em Modo Jogo");
            Check(Actions.Error(new("Point","0,140"))==""&&Actions.Error(new("Wait","-2"))!=""&&Actions.Error(new("App","teste.txt"))!="","Restrições dos passos de macro");
            Check(Marshal.SizeOf(typeof(Native).GetNestedType("Input",System.Reflection.BindingFlags.NonPublic)!)==40,"Layout da entrada do Windows x64");
            window.Opacity=0;window.ShowActivated=false;window.ShowInTaskbar=false;
            window.Go(0);window.Show();
            var fg=Native.GetForegroundWindow();
            radial.Opacity=board.Opacity=0;
            Position(radial,.50);Position(board,.94);
            Check(radial.IsVisible&&board.IsVisible&&fg==Native.GetForegroundWindow(),"Janelas reais sem ativação inicial");
            radial.Close();board.Close();
            void Pump(){
                var frame=new DispatcherFrame();
                Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,()=>frame.Continue=false);
                Dispatcher.PushFrame(frame);
            }
            var input=(ComboBox)editor.View.Children[0];
            var picker=new Window{Opacity=0,ShowActivated=false,ShowInTaskbar=false,Content=editor.View,Width=450,Height=300};
            picker.Show();input.SelectedIndex=1;Pump();
            Check(editor.Value.Kind=="Key","Criação de controles de edição em janela");
            picker.Close();
            var recorder=new Recorder(window,false){Opacity=0,ShowActivated=false};
            recorder.Show();Pump();
            var src=PresentationSource.FromVisual(recorder)!;
            void Simulate(Key key){
                var evt=new KeyEventArgs(Keyboard.PrimaryDevice,src,Environment.TickCount,key){RoutedEvent=Keyboard.PreviewKeyDownEvent};
                recorder.RaiseEvent(evt);
            }
            Simulate(Key.Q);Simulate(Key.F5);
            Check(recorder.Log.Steps.Count==1&&recorder.Log.Steps[0]==new Step("Key","F5"),"Gravador em foco descarta letras e inclui atalhos");
            recorder.Close();window.Close();
            log.Add("Verificações concluídas. Nenhum evento de entrada foi enviado ao PC.");
            File.WriteAllLines(Path.Combine(dir,"resultado.txt"),log);return 0;
        }catch(Exception ex){log.Add(ex.ToString());File.WriteAllLines(Path.Combine(dir,"resultado.txt"),log);Console.Error.WriteLine(ex);return 1;}
    }
}
