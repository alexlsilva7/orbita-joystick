using System.Text.Json;
using System.Text.Json.Serialization;

namespace Orbita;

public record Step(string Kind, string Data = "")
{
    [JsonIgnore] public string Label => Kind switch {
        "Key" => Data, "Wait" => Data+" ms", "Macro" => "Executar macro",
        "Point" => "Posição "+Data, "Text" => "Texto · "+Data.Length+" caracteres",
        "Url" or "App" => Data, _ => Actions.Names.GetValueOrDefault(Kind,Kind)
    };
}

public static class Actions
{
    public static readonly Dictionary<string,string> Names = new(){
        ["None"]="Sem ação",["Key"]="Tecla ou combinação",["Left"]="Clique esquerdo",["Right"]="Clique direito",
        ["Double"]="Clique duplo",["Middle"]="Clique central",["WheelUp"]="Rolar para cima",["WheelDown"]="Rolar para baixo",
        ["Play"]="Pausar / reproduzir",["Up"]="Aumentar volume",["Down"]="Diminuir volume",["Mute"]="Silenciar / ativar som",
        ["Next"]="Próxima faixa",["Prev"]="Faixa anterior",["Rewind"]="Voltar no vídeo",["Forward"]="Avançar no vídeo",
        ["Full"]="Tela cheia",["Captions"]="Legendas",["Theatre"]="Modo teatro",["Keyboard"]="Teclado virtual",
        ["Url"]="Abrir site",["App"]="Abrir programa",["Macro"]="Executar macro",["Wait"]="Aguardar (ms)",
        ["Text"]="Digitar texto",["Point"]="Posição do mouse (x,y)"
    };
    public static readonly string[] Buttons=["A","B","X","Y","LB","RB","LT","RT","L3","R3","↑","↓","←","→"];
    public static readonly string[] Gestures=["Toque","Duplo","Segurar"];
    public static readonly string[] Axes=["Ponteiro","Rolagem","Volume","Desligado"];
    public static readonly Dictionary<string,KeyCode> Media=new(){
        ["Play"]=KeyCode.MediaPlayPause,["Up"]=KeyCode.VolumeUp,["Down"]=KeyCode.VolumeDown,
        ["Mute"]=KeyCode.VolumeMute,["Prev"]=KeyCode.MediaPreviousTrack,["Next"]=KeyCode.MediaNextTrack};
    public static readonly Dictionary<string,KeyCode> Player=new(){
        ["Rewind"]=KeyCode.Left,["Forward"]=KeyCode.Right,["Full"]=KeyCode.F,["Captions"]=KeyCode.C,["Theatre"]=KeyCode.T};
    public static readonly string[][] Returns=[["L3","R3"],["LB","RB","BACK"],["LB","RB","Y"],["BACK"]];
    public static string Error(Step s,bool macro=false){
        var val=s.Data;
        if(!Names.ContainsKey(s.Kind)||val==null|| (macro && s.Kind=="Macro"))return "Ação inválida.";
        return s.Kind switch {
            "Wait" when !int.TryParse(val,out int ms)||ms<1||ms>600000 => "Informe de 1 a 600000 ms.",
            "Key" when Native.ParseKeys(val).Length==0 => "Exemplo de atalho válido: Ctrl+Shift+T",
            "Url" when !Uri.TryCreate(val,UriKind.Absolute,out var uri)||uri.Scheme is not ("https" or "http") || string.IsNullOrEmpty(uri.Host) => "Use um endereço com https:// ou http://.",
            "App" when !Path.IsPathFullyQualified(val)||!val.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) => "Escolha o caminho de um arquivo .exe.",
            "Point" when !Coords(val,out _,out _) => "Informe a posição como 320,450.",
            "Text" or "Macro" when val.Length==0 => "Preencha o valor da ação.",
            _=>""
        };
    }
    public static bool Coords(string value,out int x,out int y){
        x=y=0;var t=value.Split(',');
        return t.Length==2 && int.TryParse(t[0],out x) && int.TryParse(t[1],out y);
    }
}
public class Profile
{
    public string Id {get;set;}=Guid.NewGuid().ToString("N");
    public string Name {get;set;}="Desktop";
    public string Layout {get;set;}="Desktop";
    public string LeftAxis {get;set;}="Ponteiro";
    public string RightAxis {get;set;}="Rolagem";
    public Dictionary<string,Step> Map {get;set;}=new();
    public Step Get(string button,int gesture=0)=>Map.GetValueOrDefault(button+gesture,new Step("None"));
    public void Bind(string button,int gesture,Step step)=>Map[button+gesture]=step;
    public static Profile Default(string name){
        var p=new Profile{Name=name,Layout=name};
        void Set(string b,string kind,string data="")=>p.Bind(b,0,new(kind,data));
        Set("RT","Left");Set("LT","Right");Set("↑","Up");Set("↓","Down");
        Set("B","Key","Esc");Set("R3","Middle");Set("L3","Mute");
        if(name=="Desktop"){
            Set("A","Key","Enter");Set("X","Double");Set("Y","Key","Ctrl+T");
            Set("LB","Key","Ctrl+Shift+Tab");Set("RB","Key","Ctrl+Tab");
            Set("←","Key","Alt+Left");Set("→","Key","Alt+Right");
        }else{
            Set("A","Play"); Set("X","Full");Set("←","Rewind");Set("→","Forward");
            Set("Y",name=="YouTube"?"Captions":"Theatre");
            Set("LB","Key","Ctrl+Shift+Tab");Set("RB","Key","Ctrl+Tab");
        }
        return p;
    }
}
public class Sequence
{
    public string Id {get;set;}=Guid.NewGuid().ToString("N");
    public string Name {get;set;}="Nova macro";
    public List<Step> Steps {get;set;}=new();
}
public class Config
{
    public int Version {get;set;}=1;
    public List<Profile> Profiles {get;set;}=new[]{"Desktop","YouTube","Twitch"}.Select(Profile.Default).ToList();
    public List<Sequence> Macros {get;set;}=new();
    public int Selected {get;set;}
    public int Slot {get;set;}=-1;
    public int ReturnCombo {get;set;}
    public int Speed {get;set;}=1150;
    public int Scroll {get;set;}=12;
    public int Dead {get;set;}=18;
    public int DoubleMs {get;set;}=280;
    public int HoldMs {get;set;}=550;
    public bool Game {get;set;}
    [JsonIgnore] public Profile Current=>Profiles[Selected];
    public string Describe(Step step)=>step.Kind=="Macro" ? Macros.FirstOrDefault(m=>m.Id==step.Data)?.Name??"Macro ausente" : step.Label;
    public bool Valid()=>Version==1 && Profiles is {Count:>0 and <=11} && Selected>=0 && Selected<Profiles.Count &&
        Slot is >=-1 and <=3 && ReturnCombo>=0 && ReturnCombo<Actions.Returns.Length && Speed is >=100 and <=4000 &&
        Scroll is >=1 and <=50 && Dead is >=5 and <=45 && DoubleMs is >=150 and <=600 && HoldMs is >=300 and <=1500 &&
        Macros!=null && Macros.All(m=>m.Steps.All(s=>Actions.Error(s,true)=="")&&!string.IsNullOrWhiteSpace(m.Name)) &&
        Profiles.All(p=>!string.IsNullOrWhiteSpace(p.Name)&&Actions.Axes.Contains(p.LeftAxis)&&Actions.Axes.Contains(p.RightAxis)&&
            p.Map.Values.All(s=>Actions.Error(s)=="" && (s.Kind!="Macro"||Macros.Any(m=>m.Id==s.Data))));
}
public class Storage(string dir)
{
    public string FilePath=>Path.Combine(dir,"perfis.json");
    public string Notice="";
    static readonly JsonSerializerOptions Options=new(){WriteIndented=true};
    public Config Load(){
        foreach(string file in new[]{FilePath,FilePath+".bak"}){
            if(!File.Exists(file))continue;
            try{
                var cfg=JsonSerializer.Deserialize<Config>(File.ReadAllText(file));
                if(cfg!=null&&cfg.Valid()){
                    if(file!=FilePath) Notice="Cópia de recuperação carregada.";
                    return cfg;
                }
            }catch(Exception){ }
            if(file==FilePath){
                Notice="Arquivo inválido. Usando configurações de recuperação.";
                try{File.Move(file,file+".invalido-"+DateTime.UtcNow.Ticks);}catch(IOException){}
            }
        }
        return new Config();
    }
    public void Save(Config c){
        if(!c.Valid())throw new InvalidDataException("Configuração inválida.");
        Directory.CreateDirectory(dir);
        string temp=FilePath+".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(c,Options));
        if(File.Exists(FilePath)) File.Replace(temp,FilePath,FilePath+".bak");
        else File.Move(temp,FilePath);
    }
}
