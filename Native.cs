using System.Windows.Interop;
using System.Windows.Automation;

namespace Orbita;

[StructLayout(LayoutKind.Sequential)]
public struct Pad
{
    public uint Packet;
    public ushort Buttons;
    public byte LT,RT;
    public short LX,LY,RX,RY;
    public bool Down(string b,bool held=false) => b switch {
        "LT"=>LT>(held?55:95),"RT"=>RT>(held?55:95),
        _=>(Buttons & Mask.GetValueOrDefault(b))!=0
    };
    public static readonly Dictionary<string,int> Mask=new(){
        ["↑"]=1,["↓"]=2,["←"]=4,["→"]=8,["START"]=16,["BACK"]=32,["L3"]=64,["R3"]=128,
        ["LB"]=256,["RB"]=512,["A"]=4096,["B"]=8192,["X"]=16384,["Y"]=32768};
    public bool Neutral(int dead)=>Buttons==0&&LT<55&&RT<55&&Math.Max(Radius(LX,LY),Radius(RX,RY))<dead/100.0;
    public static double Radius(double x,double y)=>Math.Sqrt(x*x+y*y)/32768.0;
}

public static class Native
{
    [DllImport("xinput1_4.dll",EntryPoint="XInputGetState")] static extern uint GetState(int id,out Pad p);
    public static bool Read(int id,out Pad p)=>GetState(id,out p)==0;
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")] static extern uint SendInput(uint count,Input[] inputs,int size);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out System.Drawing.Point point);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] static extern nint GetStyle(nint h,int n);
    [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")] static extern nint SetStyle(nint h,int n,nint style);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint h,nint after,int x,int y,int cx,int cy,uint flags);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(nint h);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(nint h,int id,uint mods,uint key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(nint h,int id);
    [StructLayout(LayoutKind.Explicit,Size=40)]
    struct Input {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public ushort Key;
        [FieldOffset(10)] public ushort Scan;
        [FieldOffset(12)] public uint KeyFlags;
        [FieldOffset(16)] public int MouseData;
        [FieldOffset(20)] public uint MouseFlags;
    }
    public static void Floating(Window w,bool clickThrough=false){
        w.ShowActivated=false;w.ShowInTaskbar=false;w.Topmost=true;
        w.SourceInitialized+=(_,_)=>{
            nint h=new WindowInteropHelper(w).Handle;
            SetStyle(h,-20,GetStyle(h,-20)|0x08000080|(clickThrough?32:0));
            SetWindowPos(h,-1,0,0,0,0,0x13);
            HwndSource.FromHwnd(h)?.AddHook(NoFocus);
        };
    }
    static nint NoFocus(nint h,int msg,nint wp,nint lp,ref bool handled){
        if(msg==0x21){handled=true;return 3;}
        return 0;
    }
    static void Send(params Input[] items){
        if(items.Length>0 && SendInput((uint)items.Length,items,40)!=items.Length)
            throw new InvalidOperationException("O Windows recusou o comando. Verifique a janela ativa.");
    }
    public static void Mouse(string kind,bool down){
        var flags=kind switch{"Left"=>2,"Right"=>8,"Middle"=>32,_=>throw new ArgumentException()};
        Send(new Input{MouseFlags=(uint)(down?flags:flags*2)});
    }
    public static void Wheel(int delta)=>Send(new Input{MouseFlags=0x800,MouseData=delta});
    public static KeyCode[] ParseKeys(string keys){
        List<KeyCode> result=[];
        foreach(var part in keys.Split('+',StringSplitOptions.TrimEntries)){
            var name=part.ToUpperInvariant() switch{"CTRL"=>"ControlKey","ALT"=>"Menu","SHIFT"=>"ShiftKey","ESC"=>"Escape",
                "WIN"=>"LWin","SPACE"=>"Space","BACKSPACE"=>"Back","/"=>"OemQuestion",_=>part};
            if(name.Length==1&&char.IsAsciiDigit(name[0]))name="D"+name;
            if(!Enum.TryParse<KeyCode>(name,true,out var key)||!Enum.IsDefined(key)||(int)key is <8 or >254||
               result.Contains(key)||name.Contains(',')||int.TryParse(name,out _))return [];
            result.Add(key);
        }
        return result.ToArray();
    }
    static Input KeyInput(KeyCode k,bool up)=>new(){Type=1,Key=(ushort)k,KeyFlags=(up?2u:0u)|
        ((int)k is >=33 and <=46 or >=91 and <=93 or >=166 and <=183 ? 1u:0u)};
    public static void Chord(params KeyCode[] keys){
        if(keys.Length==0)throw new InvalidDataException("Atalho inválido.");
        var events=keys.Select(k=>KeyInput(k,false)).Concat(keys.Reverse().Select(k=>KeyInput(k,true))).ToArray();
        try{Send(events);}catch{foreach(var k in keys.Reverse())try{Send(KeyInput(k,true));}catch{}throw;}
    }
    public static void TypeText(string text){
        foreach(char c in text)Send(new Input{Type=1,Scan=c,KeyFlags=4},new Input{Type=1,Scan=c,KeyFlags=6});
    }
    public static string ProcessName(nint hwnd){
        try{GetWindowThreadProcessId(hwnd,out uint id); using var p=Process.GetProcessById((int)id);return p.ProcessName.ToLowerInvariant();}catch{return "";}
    }
    public static bool IsBrowser(nint h)=>ProcessName(h) is "chrome" or "msedge" or "firefox" or "brave" or "opera" or "opera_gx" or "vivaldi" or "arc" or "zen";
    public static bool PlayerFocused(nint h,string layout){
        try{
            if(!IsBrowser(h))return false;
            var window=AutomationElement.FromHandle(h);
            var title=window.Current.Name;
            if(layout is "YouTube" or "Twitch" && !title.Contains(layout,StringComparison.OrdinalIgnoreCase))return false;
            var el=AutomationElement.FocusedElement;
            if(el==null||el.Current.IsPassword||el.Current.ControlType==ControlType.Edit||el.Current.ControlType==ControlType.ComboBox)return false;
            if(el.TryGetCurrentPattern(ValuePattern.Pattern,out var value)&&!((ValuePattern)value).Current.IsReadOnly)return false;
            return GetForegroundWindow()==h;
        }catch{return false;}
    }
}

public sealed class PadReader:IDisposable
{
    readonly CancellationTokenSource cancel=new();
    readonly System.Collections.Concurrent.ConcurrentQueue<(int Id,Pad State,long Time)> queue=new();
    public volatile int Slot=-1;
    public void Start(){
        Task.Factory.StartNew(()=>{
            int current=-1;
            while(!cancel.IsCancellationRequested){
                int slot=Slot, next=-1;
                Pad value=default;
                if(current>=0&&(slot<0||slot==current)&&Native.Read(current,out value))next=current;
                else for(int i=0;i<4;i++)if((slot<0||i==slot)&&Native.Read(i,out value)){next=i;break;}
                current=next;
                if(queue.Count<80)queue.Enqueue((current,value,Environment.TickCount64));
                Thread.Sleep(current<0?700:8);
            }
        },TaskCreationOptions.LongRunning);
    }
    public void Drain(Action<int,Pad,long> tick){
        while(queue.TryDequeue(out var sample)){
            if(Environment.TickCount64-sample.Time<350)tick(sample.Id,sample.State,sample.Time);
        }
    }
    public void Dispose()=>cancel.Cancel();
}
