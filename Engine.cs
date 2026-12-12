namespace Orbita;

public enum Layer { Profile, Radial, Keyboard, Game, Offline }
public class Gesture
{
    public bool Pressed,Consumed,Second;
    public long Since,RepeatAt;
    public long Pending=-1;
    public string Held="";
    public void Clear(){
        Pressed=Consumed=Second=false; Pending=-1; Held="";
    }
}

public class Engine(Config config)
{
    readonly Dictionary<string,Gesture> keys=Actions.Buttons.ToDictionary(k=>k,_=>new Gesture());
    long last,comboAt=-1,keyRepeat;
    double fx,fy,scroll;
    bool returning,lockInput=true;
    string? repeating;
    Pad previous;
    public int Controller {get;private set;}=-1;
    public Pad Latest {get;private set;}
    public int Choice {get;private set;}=-1;
    public bool Paused;
    public Layer Mode {get;private set;}=Layer.Offline;
    public bool Waiting=>lockInput;
    public Action<Step> Run=_=>{};
    public Action<string,bool> Click=(_,_)=>{};
    public Action<int,int> Move=(_,_)=>{};
    public Action<int> Scroll=_=>{};
    public Action<string> Key=_=>{};
    public Action Changed=()=>{};
    public Action<int> Select=_=>{};
    public Action Cancel=()=>{};
    public Action<string> Notify=_=>{};
    public Action Persist=()=>{};
    public void Release(){
        foreach(var k in keys.Values){
            if(k.Held!="")Click(k.Held,false);
            k.Clear();
        }
        fx=fy=scroll=0; comboAt=-1;returning=false;repeating=null;
        lockInput=true;Choice=-1;
    }
    public void Reset(){
        Cancel();Release();Mode=Controller<0?Layer.Offline:config.Game?Layer.Game:Layer.Profile;Changed();
    }
    public void Switch(int index){
        if(index<0){Reset();return;}
        config.Game=index==config.Profiles.Count;
        if(!config.Game) config.Selected=index;
        Reset();Persist();Notify(config.Game?"Modo Jogo  ·  "+string.Join(" + ",Actions.Returns[config.ReturnCombo]):config.Current.Name);
    }
    public void OpenKeyboard(){
        if(config.Game||Controller<0||Mode==Layer.Keyboard)return;
        Release();Mode=Layer.Keyboard;Changed();
    }
    public static int Sector(short x,short y,int count){
        if(Pad.Radius(x,y)<0.43)return -1;
        return ((int)Math.Floor(Math.Atan2(x,y)*count/(2*Math.PI)+0.5)+count)%count;
    }
    public void Tick(int id,Pad pad,long now){
        Latest=pad;
        if(id!=Controller){
            Controller=id;Reset();previous=pad;last=now;
        }
        if(id<0||Paused)return;
        var dt=Math.Clamp(now-last,0,40)/1000.0;
        last=now;
        if(lockInput){
            previous=pad;
            if(pad.Neutral(config.Dead))lockInput=false;
            return;
        }
        bool Edge(string key)=>pad.Down(key)&&!previous.Down(key);
        try{
            if(Mode==Layer.Game){
                var combo=Actions.Returns[config.ReturnCombo];
                if(returning){
                    if(combo.All(k=>!pad.Down(k)))Switch(config.Selected);
                }else if(combo.All(k=>pad.Down(k))){
                    if(comboAt<0)comboAt=now;
                    if(now-comboAt>=2000)returning=true;
                }else comboAt=-1;
                return;
            }
            if(Mode==Layer.Radial){
                int next=Sector(pad.RX,pad.RY,config.Profiles.Count+1);
                if(!pad.Down("BACK")){Switch(next);return;}
                if(next!=Choice){Choice=next;Select(Choice);}
                return;
            }
            if(Mode==Layer.Keyboard){
                if(Edge("B")||Edge("START")){Reset();return;}
                Axis(pad.LX,pad.LY,"Ponteiro",dt,now);
                if(Edge("A")) Key("Confirm");
                else if(Edge("RT"))Key("Cursor");
                else if(Edge("X"))Key("⌫");
                else if(Edge("Y"))Key("Espaço");
                else if(Edge("LB"))Key("⇧");
                else if(Edge("RB"))Key("123");
                else{
                    string? nav=new[]{"←","→","↑","↓"}.FirstOrDefault(k=>pad.Down(k));
                    if(nav!=null&&(nav!=repeating||now>=keyRepeat)){Key(nav);keyRepeat=now+(repeating==nav?105:380);}
                    repeating=nav;
                }
                return;
            }
            if(Edge("BACK")){
                Cancel();Release();lockInput=false;Mode=Layer.Radial;Changed();return;
            }
            if(Edge("START")){Cancel();OpenKeyboard();return;}
            var p=config.Current;
            Axis(pad.LX,pad.LY,p.LeftAxis,dt,now);
            Axis(pad.RX,pad.RY,p.RightAxis,dt,now);
            foreach(var (b,k) in keys){
                Handle(b,k,p,pad.Down(b,k.Pressed),now);
                if(lockInput||Mode!=Layer.Profile)break;
            }
        }finally{previous=pad;}
    }
    static bool Repeatable(string kind)=>kind is "Up" or "Down" or "WheelUp" or "WheelDown" or "Rewind" or "Forward";
    void Handle(string b,Gesture k,Profile p,bool down,long now){
        if(!down&&!k.Pressed&&k.Pending<0)return;
        Step one=p.Get(b),two=p.Get(b,1),hold=p.Get(b,2);
        bool hasTwo=two.Kind!="None",hasHold=hold.Kind!="None";
        if(k.Pending>=0&&now>=k.Pending){
            k.Pending=-1;Run(one);if(lockInput)return;
        }
        if(down&&!k.Pressed){
            k.Pressed=true;k.Since=now;k.Consumed=false;k.Second=k.Pending>=0;k.Pending=-1;
            k.RepeatAt=now+380;
            if(!hasHold&&!hasTwo){
                k.Consumed=true;
                if(one.Kind is "Left" or "Right" or "Middle"){k.Held=one.Kind;Click(one.Kind,true);}
                else Run(one);
            }
        }else if(down){
            if(!k.Consumed&&hasHold&&now-k.Since>=config.HoldMs){k.Consumed=true;Run(hold);}
            else if(!hasHold&&!hasTwo&&Repeatable(one.Kind)&&now>=k.RepeatAt){
                k.RepeatAt=now+(one.Kind is "Forward" or "Rewind"?350:95);Run(one);
            }
        }else if(k.Pressed){
            k.Pressed=false;
            if(k.Held!=""){Click(k.Held,false);k.Held="";}
            if(!k.Consumed){
                if(k.Second)Run(two);
                else if(hasTwo)k.Pending=now+config.DoubleMs;
                else Run(one);
            }
        }
    }
    long volumeAt;
    void Axis(short x,short y,string kind,double dt,long now){
        double r=Pad.Radius(x,y),dead=config.Dead/100.0;
        if(r<=dead)return;
        var amount=Math.Pow(Math.Min(1,(r-dead)/(1-dead)),1.65);
        if(kind=="Ponteiro"){
            fx+=x/32768.0/r*amount*config.Speed*dt;
            fy-=y/32768.0/r*amount*config.Speed*dt;
            int dx=(int)fx,dy=(int)fy;
            fx-=dx;fy-=dy;
            if(dx!=0||dy!=0) Move(dx,dy);
        }else if(kind=="Rolagem"&&Math.Abs((int)y)>32768*dead){
            scroll+=y/32768.0/r*amount*config.Scroll*dt;
            int n=(int)scroll;
            if(n!=0){scroll-=n;Scroll(n*120);}
        }else if(kind=="Volume"&&now>=volumeAt&&Math.Abs((int)y)>12000){
            volumeAt=now+125;Run(new(y>0?"Up":"Down"));
        }
    }
}
