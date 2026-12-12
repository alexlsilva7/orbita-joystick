using System.Windows.Markup;
using System.Windows.Shapes;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
namespace Orbita;

public static class Ui
{
    public const string Bg="#10131C",PanelBg="#1A1F2C",Line="#303749",Tile="#252C3F",Ink="#F1F3FC",
        Muted="#B0B9D0",Accent="#B1A1FF",Mint="#58E7C1",Dark="#141427",Danger="#FF9B9B";
    static readonly Dictionary<string,SolidColorBrush> brushes=new();
    public static SolidColorBrush ColorOf(string hex){
        if(!brushes.TryGetValue(hex,out var brush)){
            brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));brush.Freeze();brushes[hex]=brush;
        }
        return brush;
    }
    public static void Init(){
        Application.Current.Resources=(ResourceDictionary)XamlReader.Parse("""
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
 <Style TargetType="ScrollBar">
  <Setter Property="Width" Value="10"/>
  <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ScrollBar">
   <Grid Background="Transparent">
    <Track Name="PART_Track" IsDirectionReversed="True" Orientation="Vertical">
     <Track.DecreaseRepeatButton><RepeatButton Command="ScrollBar.PageUpCommand" Opacity="0"/></Track.DecreaseRepeatButton>
     <Track.Thumb><Thumb MinHeight="24" Cursor="Hand"><Thumb.Template><ControlTemplate TargetType="Thumb">
       <Border Background="#495570" CornerRadius="4" Margin="2,1"/>
     </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
     <Track.IncreaseRepeatButton><RepeatButton Command="ScrollBar.PageDownCommand" Opacity="0"/></Track.IncreaseRepeatButton>
    </Track>
   </Grid>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType="Button">
  <Setter Property="Cursor" Value="Hand"/>
  <Setter Property="Padding" Value="14,9"/>
  <Setter Property="FontSize" Value="14"/>
  <Setter Property="FontWeight" Value="SemiBold"/>
  <Setter Property="Template">
   <Setter.Value><ControlTemplate TargetType="Button">
    <Border x:Name="Shell" CornerRadius="8" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}">
     <ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="Center" RecognizesAccessKey="False"/>
    </Border>
    <ControlTemplate.Triggers>
      <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Shell" Property="Opacity" Value=".79"/></Trigger>
      <Trigger Property="IsPressed" Value="True"><Setter TargetName="Shell" Property="Opacity" Value=".55"/></Trigger>
      <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Shell" Property="BorderBrush" Value="#58E7C1"/></Trigger>
      <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Shell" Property="Opacity" Value=".45"/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate></Setter.Value>
  </Setter>
 </Style>
 <Style TargetType="TextBox">
  <Setter Property="FontSize" Value="15"/><Setter Property="Padding" Value="9,7"/>
  <Setter Property="Background" Value="#10131C"/><Setter Property="Foreground" Value="#F1F3FC"/>
  <Setter Property="BorderBrush" Value="#45506B"/><Setter Property="CaretBrush" Value="#58E7C1"/>
  <Setter Property="VerticalContentAlignment" Value="Center"/>
 </Style>
 <Style TargetType="ComboBox">
  <Setter Property="FontSize" Value="14"/><Setter Property="Foreground" Value="#F1F3FC"/>
  <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ComboBox">
   <Grid>
    <ToggleButton Focusable="False" IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}">
     <ToggleButton.Template><ControlTemplate TargetType="ToggleButton"><Border Background="#252C3F" BorderBrush="#414C66" BorderThickness="1" CornerRadius="7">
      <TextBlock HorizontalAlignment="Right" Margin="0,5,13,6" Foreground="#B1A1FF" FontSize="17" Text="⌄"/>
     </Border></ControlTemplate></ToggleButton.Template>
    </ToggleButton>
    <ContentPresenter IsHitTestVisible="False" Margin="11,9,30,9" Content="{TemplateBinding SelectionBoxItem}" VerticalAlignment="Center"/>
    <Popup Name="PART_Popup" Placement="Bottom" IsOpen="{TemplateBinding IsDropDownOpen}" AllowsTransparency="True" Focusable="False">
     <Border MinWidth="{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}" MaxHeight="315" Background="#202638" BorderBrush="#45506B" BorderThickness="1" CornerRadius="5" Padding="4">
       <ScrollViewer VerticalScrollBarVisibility="Auto"><ItemsPresenter/></ScrollViewer>
     </Border>
    </Popup>
   </Grid>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType="ComboBoxItem">
  <Setter Property="Foreground" Value="#F1F3FC"/>
  <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ComboBoxItem">
    <Border Name="Item" Padding="9,7" Background="Transparent" CornerRadius="4"><ContentPresenter/></Border>
    <ControlTemplate.Triggers><Trigger Property="IsHighlighted" Value="True"><Setter TargetName="Item" Property="Background" Value="#454063"/></Trigger>
    <Trigger Property="IsSelected" Value="True"><Setter TargetName="Item" Property="Background" Value="#494074"/></Trigger></ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
</ResourceDictionary>
""");
    }
    public static T Add<T>(this Panel panel,T element) where T:UIElement { panel.Children.Add(element);return element; }
    public static T Gap<T>(this T t,double l=0,double top=0,double r=0,double bottom=0) where T:FrameworkElement {t.Margin=new Thickness(l,top,r,bottom);return t;}
    public static TextBlock Txt(string text,double size=14,string color=Ink,bool bold=false)=>new(){
        Text=text,FontSize=size,Foreground=ColorOf(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    public static TextBlock Paragraph(string t,double size=14,string color=Muted){
        var b=Txt(t,size,color);b.TextWrapping=TextWrapping.Wrap;b.LineHeight=size*1.5;return b;
    }
    public static StackPanel Row(params UIElement[] kids){var p=new StackPanel{Orientation=Orientation.Horizontal};foreach(var i in kids)p.Add(i);return p;}
    public static StackPanel Col(params UIElement[] kids){var p=new StackPanel();foreach(var i in kids)p.Add(i);return p;}
    public static DockPanel Pair(UIElement left,UIElement right){
        var p=new DockPanel();DockPanel.SetDock(right,Dock.Right);p.Add(right);p.Add(left);return p;
    }
    public static Border Box(UIElement child,string color=PanelBg,int pad=16,int radius=12,string? border=null)=>new(){
        Child=child,Background=ColorOf(color),Padding=new Thickness(pad),CornerRadius=new CornerRadius(radius),
        BorderBrush=ColorOf(border??Line),BorderThickness=new Thickness(border==null?0:1)};
    public static Button Btn(string title,Action onClick,string color=Tile,string fg=Ink){
        var b=new Button{Content=title,Background=ColorOf(color),Foreground=ColorOf(fg),BorderBrush=Brushes.Transparent,
            BorderThickness=new Thickness(1),HorizontalContentAlignment=HorizontalAlignment.Center};
        b.Click+=(_,_)=>onClick();return b;
    }
    public static Button Primary(string title,Action action)=>Btn(title,action,Accent,Dark);
    public static TextBlock Cap(string s)=>Txt(s.ToUpperInvariant(),11,Muted,true);
    public static ComboBox Combo(IEnumerable<string> items,int current=0,Action<int>? change=null){
        var c=new ComboBox{ItemsSource=items.ToList(),SelectedIndex=current,MinWidth=110};
        c.SelectionChanged+=(_,_)=>{if(c.SelectedIndex>=0)change?.Invoke(c.SelectedIndex);};
        return c;
    }
    public static ScrollViewer ScrollBox(UIElement child)=>new(){Content=child,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    public static void After(int ms,Action a){
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
        timer.Tick+=(_,_)=>{timer.Stop();a();};timer.Start();
    }
    public static Window Dialog(Window owner,string title,int width,FrameworkElement body,int max=710){
        var w=new Window{Owner=owner,Title=title,Background=ColorOf(Bg),Foreground=ColorOf(Ink),FontFamily=new FontFamily("Segoe UI"),
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=width,MaxHeight=Math.Min(SystemParameters.WorkArea.Height-16,max),
            SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.CanResize,ShowInTaskbar=false,Content=ScrollBox(body.Gap(22,19,22,22))};
        w.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape&&e.OriginalSource is not ComboBox){e.Handled=true;w.Close();}};
        return w;
    }
    public static bool Confirm(Window w,string msg)=>MessageBox.Show(w,msg,"Órbita",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;
    public static void Alert(Window w,string msg)=>MessageBox.Show(w,msg,"Órbita",MessageBoxButton.OK,MessageBoxImage.Information);
    public static void Position(Window w,double vertical){
        var area=Forms.Screen.FromHandle(Native.GetForegroundWindow()).Bounds;
        var h=new WindowInteropHelper(w).EnsureHandle();
        var dpi=VisualTreeHelper.GetDpi(w);
        var scale=Math.Min(1,Math.Min((area.Width-16)/(w.Width*dpi.DpiScaleX),(area.Height-16)/(w.Height*dpi.DpiScaleY)));
        w.Width*=scale;w.Height*=scale;
        w.Left=(area.Left+(area.Width-w.Width*dpi.DpiScaleX)/2)/dpi.DpiScaleX;
        w.Top=(area.Top+(area.Height-w.Height*dpi.DpiScaleY)*vertical)/dpi.DpiScaleY;
        w.Show();
    }
}
