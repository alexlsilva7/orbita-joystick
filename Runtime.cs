using System.Windows.Interop;
using Microsoft.Win32;
namespace Orbita;

public class Runtime : IDisposable
{
    public readonly Config C;
    public readonly Storage Store;
    public readonly Engine E;
    public readonly PadReader Reader=new();
    public readonly Popups Popup=new();
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(10)};
    CancellationTokenSource? macro;
    int generation;
    bool locked,disposed,busy;
    long lastWarn;
    public bool Testing {get;}
    public bool Running=>macro!=null;
    public bool Recording;
    public bool UserPaused {get;private set;}
    public Action Refresh=()=>{};
    public Action Changed=()=>{};
    public Runtime(Storage storage,bool testing=false){
        Testing=testing;Store=storage;C=Store.Load();E=new(C);
        E.Move=(dx,dy)=>{if(Native.GetCursorPos(out var point))Native.SetCursorPos(point.X+dx,point.Y+dy);};
        E.Click=(kind,down)=>{try{Native.Mouse(kind,down);}catch(Exception ex){Warn(ex.Message);}};
        E.Scroll=Native.Wheel; E.Run=Do; E.Cancel=Abort;
        E.Notify=Popup.Toast;E.Persist=Save;
        E.Changed=()=>{Popup.Update(E,C);Changed();};
        E.Key=Popup.Navigate;E.Select=Popup.Select;
        timer.Tick+=(_,_)=>{
            if(busy)return;
            busy=true;
            try{Reader.Drain(E.Tick);}
            catch(Exception ex){E.Reset();Warn(ex.Message);}
            finally{busy=false;}
        };
    }
    public void Start(){
        Reader.Slot=C.Slot;Reader.Start();timer.Start();SystemEvents.SessionSwitch+=Session;
    }
    void Session(object sender,SessionSwitchEventArgs e){
        if(e.Reason is not (SessionSwitchReason.SessionLock or SessionSwitchReason.SessionUnlock))return;
        Application.Current?.Dispatcher.BeginInvoke(()=>{
            locked=e.Reason==SessionSwitchReason.SessionLock;
            E.Paused=locked||UserPaused||Recording;E.Reset();
        });
    }
    public void SetPaused(bool paused){
        UserPaused=paused;
        E.Paused=locked||UserPaused||Recording;
        E.Reset();
        Popup.Toast(paused?"Controle do PC pausado":"Controle do PC retomado");
        Refresh();
    }
    public void Warn(string message){
        if(Environment.TickCount64-lastWarn<900)return;
        lastWarn=Environment.TickCount64;Popup.Toast(message);
    }
    public void Save(){
        try{Store.Save(C);}
        catch(Exception ex){Alert(Application.Current.MainWindow,"Não foi possível salvar. "+ex.Message);}
        Refresh();
    }
    public void Abort(){generation++;macro?.Cancel();}
    public void Stop(){
        Abort();E.Reset();Popup.Toast("Comandos interrompidos");
    }
    public void Dispose(){
        if(disposed)return;
        disposed=true;
        if(!Testing)SystemEvents.SessionSwitch-=Session;
        timer.Stop();Reader.Dispose();Abort();E.Release();Popup.Close();
    }
    public async void Do(Step step){
        if(Running||disposed||locked||Recording)return;
        try{
            if(step.Kind=="Macro"){
                var seq=C.Macros.FirstOrDefault(m=>m.Id==step.Data);
                if(seq!=null)await Play(seq);
            }else await Execute(step,CancellationToken.None);
        }catch(OperationCanceledException){}
        catch(Exception ex){Warn(ex.Message);}
    }
    public async Task Play(Sequence seq,int delay=0){
        if(Running||Recording||C.Game||locked||Testing||disposed)return;
        using var source=new CancellationTokenSource();
        macro=source;
        try{
            Popup.Toast(delay>0?"Macro em 3 s  ·  Ctrl+Alt+F8 cancela":"Macro  ·  "+seq.Name);
            var list=seq.Steps.ToArray();
            await Task.Delay(delay,source.Token);
            foreach(var step in list){
                source.Token.ThrowIfCancellationRequested();
                await Execute(step,source.Token);
                await Task.Delay(12,source.Token);
            }
        }catch(OperationCanceledException){}
        catch(Exception ex){Warn("Macro interrompida. "+ex.Message);}
        finally{macro=null;}
    }
    async Task Execute(Step s,CancellationToken token){
        if(Testing||C.Game||locked||disposed||Recording)return;
        var error=Actions.Error(s);
        if(error!="")throw new InvalidDataException(error);
        if(Actions.Media.TryGetValue(s.Kind,out var media)){Native.Chord(media);return;}
        if(Actions.Player.TryGetValue(s.Kind,out var key)){
            var h=Native.GetForegroundWindow();
            var layout=C.Current.Layout;
            int ticket=generation;
            bool ok=await Task.Run(()=>Native.PlayerFocused(h,layout),token);
            token.ThrowIfCancellationRequested();
            if(ticket!=generation||disposed||locked||C.Game||Recording||E.Mode==Layer.Radial)return;
            if(!ok||Native.GetForegroundWindow()!=h)throw new InvalidOperationException("Selecione o vídeo e confira o perfil.");
            if(layout=="YouTube" && s.Kind is "Rewind" or "Forward")key=s.Kind=="Rewind"?KeyCode.J:KeyCode.L;
            if(s.Kind=="Theatre"&&layout=="Twitch")Native.Chord(KeyCode.Menu,KeyCode.T);
            else Native.Chord(key);
            return;
        }
        switch(s.Kind){
            case "None":return;
            case "Keyboard":E.OpenKeyboard();break;
            case "Key":Native.Chord(Native.ParseKeys(s.Data));break;
            case "Text":Native.TypeText(s.Data);break;
            case "Left":case "Middle":case "Right":case "Double":
                var button=s.Kind=="Double"?"Left":s.Kind;
                for(int i=0;i<(s.Kind=="Double"?2:1);i++){
                    Native.Mouse(button,true);Native.Mouse(button,false);
                }break;
            case "WheelDown":case "WheelUp":Native.Wheel(s.Kind=="WheelUp"?120:-120);break;
            case "Wait":await Task.Delay(int.Parse(s.Data),token);break;
            case "Point":
                if(!Actions.Coords(s.Data,out int x,out int y)||!Forms.Screen.AllScreens.Any(sc=>sc.Bounds.Contains(x,y))||!Native.SetCursorPos(x,y))
                    throw new InvalidOperationException("Posição de tela indisponível.");
                break;
            case "App":
                if(!File.Exists(s.Data))throw new FileNotFoundException("Programa não encontrado.");
                Process.Start(new ProcessStartInfo(s.Data){UseShellExecute=false});break;
            case "Url":Process.Start(new ProcessStartInfo(s.Data){UseShellExecute=true});break;
        }
    }
}

public static class Program
{
    public const string AppName="Órbita";
    public static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitaX05");
    public static readonly string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool Startup{
        get{using var key=Registry.CurrentUser.OpenSubKey(RunKey);return key?.GetValue("OrbitaX05") is string;}
    }
    public static void SetStartup(bool enabled){
        using var key=Registry.CurrentUser.CreateSubKey(RunKey);
        if(enabled)key.SetValue("OrbitaX05","\""+Environment.ProcessPath+"\" --tray");
        else key.DeleteValue("OrbitaX05",false);
    }
    [STAThread]
    public static int Main(string[] args){
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        Init();
        if(args.Length>1&&args[0]=="--test")return Checks.Run(args[1]);
        bool smoke=args.Contains("--smoke");
        using var single=new Mutex(true,@"Local\OrbitaX05_Single",out bool first);
        using var activate=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\OrbitaX05_Open");
        if(!first){if(smoke)return 2;activate.Set();return 0;}
        try{
            using var run=new Runtime(new Storage(smoke?Path.Combine(Path.GetTempPath(),"X05-Smoke"):Folder));
            run.E.Paused=smoke;
            var window=new Dashboard(run);
            app.MainWindow=window;
            using var tray=new Forms.NotifyIcon{
                Text="Órbita  ·  Controle do PC",Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!)??System.Drawing.SystemIcons.Application,
                Visible=true,ContextMenuStrip=new Forms.ContextMenuStrip()
            };
            void Show(){window.Show();window.WindowState=WindowState.Normal;window.Activate();}
            bool exiting=false;
            void Quit(){exiting=true;tray.Visible=false;run.Dispose();app.Shutdown();}
            var menu=tray.ContextMenuStrip.Items;
            tray.DoubleClick+=(_,_)=>Show();
            menu.Add("Abrir Órbita",null,(_,_)=>Show());
            menu.Add("Interromper macro",null,(_,_)=>run.Stop());
            var pause=menu.Add("Pausar controle do PC",null,(_,_)=>run.SetPaused(!run.UserPaused));
            tray.ContextMenuStrip.Opening+=(_,_)=>pause.Text=run.UserPaused?"Retomar controle do PC":"Pausar controle do PC";
            menu.Add("Alternar Modo Jogo",null,(_,_)=>run.E.Switch(run.C.Game?run.C.Selected:run.C.Profiles.Count));
            menu.Add("Sair",null,(_,_)=>Quit());
            window.Quit=Quit;
            window.Closing+=(_,e)=>{if(!exiting){e.Cancel=true;window.Hide();}};
            app.SessionEnding+=(_,_)=>exiting=true;
            var handle=new WindowInteropHelper(window).EnsureHandle();
            var source=HwndSource.FromHwnd(handle)!;
            source.AddHook((nint h,int msg,nint wp,nint lp,ref bool handled)=>{
                if(msg==0x312&&wp==8){run.Stop();handled=true;}return 0;
            });
            if(!Native.RegisterHotKey(handle,8,0x4003,(uint)KeyCode.F8))run.Store.Notice="Ctrl+Alt+F8 indisponível. Use o ícone da bandeja para parar macros.";
            var registration=ThreadPool.RegisterWaitForSingleObject(activate,(_,_)=>app.Dispatcher.BeginInvoke(Show),null,-1,false);
            app.DispatcherUnhandledException+=(_,e)=>{
                e.Handled=true;run.Abort();run.E.Release();Alert(window,"A operação foi interrompida. "+e.Exception.Message);
            };
            if(smoke){
                window.ShowActivated=false;window.Opacity=0;window.ShowInTaskbar=false;
                window.Show();
                After(750,()=>{
                    if(!tray.Visible||!window.IsLoaded||!window.IsVisible){app.Shutdown(3);return;}
                    window.Hide();
                    After(250,Quit);
                });
            }else if(!args.Contains("--tray"))Show();
            run.Start();
            if(run.Store.Notice!="")run.Popup.Toast(run.Store.Notice);
            var code=app.Run();registration.Unregister(null);Native.UnregisterHotKey(handle,8);return code;
        }catch(Exception ex){if(smoke)Console.Error.WriteLine(ex);else MessageBox.Show(ex.Message,AppName);return 1;}
    }
}
