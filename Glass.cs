using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Interop;
using System.Runtime.InteropServices;
namespace YarasaCursor {
 public partial class ControlWindow {
  private Border _rail;
  private Grid _layout;
  private System.Windows.Controls.Primitives.UniformGrid _nav;
  private readonly TextBlock[] _glyphs=new TextBlock[7];
  private Brush _rim,_active,_iconSelected,_iconEdge;
  private bool? _glassTheme;
  private TextBlock _heroName;
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int key,ref int val,int size);
  private void CaptionGlass(){
    var h=new WindowInteropHelper(this).Handle;
    if(h==IntPtr.Zero)return;
int dark=_ctrl.Settings.DarkTheme?1:0,tint=dark==1?0x1B1716:0xF7F3F3;
    DwmSetWindowAttribute(h,20,ref dark,4);DwmSetWindowAttribute(h,35,ref tint,4);
  }
  private static Color Ink(string value){return (Color)ColorConverter.ConvertFromString(value);}
  private static LinearGradientBrush Wash(double angle,params string[] colors){
    var b=new LinearGradientBrush(Ink(colors[0]),Ink(colors[colors.Length-1]),angle);
    for(int i=1;i<colors.Length-1;i++)b.GradientStops.Add(new GradientStop(Ink(colors[i]),(double)i/(colors.Length-1)));
    b.Freeze();return b;
  }
  private void ApplyGlass(bool dark){
    if(_glassTheme!=dark){
      _glassTheme=dark;
Background=dark?Wash(75,"#16171B","#1B1A23"):Wash(75,"#F3F3F7","#ECEBF4");
_rim=_borderSoft;
    _iconSelected=BrushFromHex(dark?"#8ADAF6":"#277896");
    _iconEdge=BrushFromHex(dark?"#526D879C":"#547595AC");
_active=_bgAccent;
foreach(var card in new[]{_leftCard,_rightCard}){
    card.BorderThickness=new Thickness(1);card.Background=_bgCard;card.BorderBrush=_rim;card.CornerRadius=new CornerRadius(18);
}
foreach(var card in new[]{_headerCard,_rail}){
    card.Background=Brushes.Transparent;card.BorderThickness=new Thickness(0);
}
_indicator.Background=BrushFromHex(dark?"#393550":"#DDD9F7");
_stageBorder.BorderThickness=new Thickness(0);
_statusPill.BorderThickness=new Thickness(0);
      CaptionGlass();
    }
    foreach(var cb in new[]{_demo,_weather}){
      cb.Foreground=_fgText;cb.Background=_bgPill;cb.BorderBrush=_borderSoft;
    }
  }
  private void FlowNavigation(){
    bool compact=ActualWidth<1020||ActualHeight<680;
    _layout.ColumnDefinitions[0].Width=new GridLength(compact?0:102);
    _layout.RowDefinitions[0].Height=new GridLength(compact?62:0);
    Grid.SetRow(_rail,compact?0:1);Grid.SetColumn(_rail,compact?1:0);
    _rail.Margin=compact?new Thickness(0,0,0,12):new Thickness(0,0,14,0);
    _rail.VerticalAlignment=compact?VerticalAlignment.Stretch:VerticalAlignment.Top;
    _rail.Height=compact?double.NaN:7*76+4;
    _nav.Rows=compact?1:7;_nav.Columns=compact?7:1;
    for(int i=0;i<7;i++){
      _glyphs[i].Visibility=compact?Visibility.Collapsed:Visibility.Visible;
      _tabs[i].Height=compact?34:72;
    }
  }
  private void MountGlass(Grid main,Grid root){
    _layout=new Grid();
    _layout.ColumnDefinitions.Add(new ColumnDefinition());_layout.ColumnDefinitions.Add(new ColumnDefinition());
    _layout.RowDefinitions.Add(new RowDefinition());_layout.RowDefinitions.Add(new RowDefinition());
    Grid.SetRow(_layout,1);Grid.SetRow(main,1);Grid.SetColumn(main,1);
    _layout.Children.Add(main);root.Children.Add(_layout);
var layers=new Grid();
layers.Children.Add(_indicator);
layers.Children.Add(_nav);
_rail=Card(layers,new Thickness(2));_layout.Children.Add(_rail);
_nav.SizeChanged+=delegate{MoveIndicator(false);};
    SizeChanged+=delegate{FlowNavigation();};SourceInitialized+=delegate{CaptionGlass();};
    FlowNavigation();
  }
  private static ControlTemplate GlassTemplate(string body){
    return (ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' "+body+"</ControlTemplate>");
  }
private CheckBox _motion;
private bool MotionAllowed {get{return _ctrl.Settings.PanelMotion && !SystemParameters.HighContrast;}}
private readonly Border _indicator=new Border{CornerRadius=new CornerRadius(11),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,IsHitTestVisible=false,RenderTransform=new TranslateTransform()};
private void MoveIndicator(bool animate){
    if(_nav.ActualWidth<=0||_nav.ActualHeight<=0)return;
    double w=_nav.ActualWidth/_nav.Columns,h=_nav.ActualHeight/_nav.Rows;
    bool row=_nav.Rows==1;
    _indicator.Width=w;_indicator.Height=Math.Min(h,row?34:72);
    int slot=_nav.Children.IndexOf(_tabs[_page]);
    double x=row?w*slot:0,y=(row?0:h*slot)+(h-_indicator.Height)/2;
    var t=(TranslateTransform)_indicator.RenderTransform;
    double ox=t.X,oy=t.Y;
    t.BeginAnimation(TranslateTransform.XProperty,null);
    t.BeginAnimation(TranslateTransform.YProperty,null);
    t.X=x;t.Y=y;
    if(!animate||!MotionAllowed||!IsLoaded)return;
    if(ox!=x)t.BeginAnimation(TranslateTransform.XProperty,Ease(ox,x,315));
    if(oy!=y)t.BeginAnimation(TranslateTransform.YProperty,Ease(oy,y,315));
}
internal static void RevealMenu(ContextMenu menu){
    menu.ApplyTemplate();
    if(VisualTreeHelper.GetChildrenCount(menu)>0)
        Reveal(VisualTreeHelper.GetChild(menu,0) as FrameworkElement,10);
}
  private static DoubleAnimation Ease(double from,double to,int time,bool spring=false){
    var a=new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(time)){FillBehavior=FillBehavior.Stop};
    a.EasingFunction=spring?(IEasingFunction)new BackEase{Amplitude=.62,EasingMode=EasingMode.EaseOut}:new CubicEase{EasingMode=EasingMode.EaseOut};
return a;
  }
private void EnterGlass(FrameworkElement part,double distance){
    if(MotionAllowed && IsLoaded)Reveal(part,distance);
}
private static void Reveal(FrameworkElement part,double distance){
    if(part==null)return;
    var tr=new TranslateTransform();
    part.RenderTransform=tr;
tr.BeginAnimation(TranslateTransform.YProperty,Ease(distance,0,320));
part.BeginAnimation(UIElement.OpacityProperty,Ease(.15,1,255));
}
private void AnimatePill(Button button){
    var scale=new ScaleTransform(1,1);
    button.RenderTransformOrigin=new Point(.5,.5);button.RenderTransform=scale;
    Action<bool> press=delegate(bool down){
if(!MotionAllowed){scale.BeginAnimation(ScaleTransform.ScaleXProperty,null);scale.BeginAnimation(ScaleTransform.ScaleYProperty,null);scale.ScaleX=scale.ScaleY=1;return;}

      double x=scale.ScaleX,y=scale.ScaleY;
      scale.BeginAnimation(ScaleTransform.ScaleXProperty,null);
      scale.BeginAnimation(ScaleTransform.ScaleYProperty,null);
      scale.ScaleX=down?.96:1;scale.ScaleY=down?.91:1;
      scale.BeginAnimation(ScaleTransform.ScaleXProperty,Ease(x,scale.ScaleX,down?85:250,!down));
      scale.BeginAnimation(ScaleTransform.ScaleYProperty,Ease(y,scale.ScaleY,down?85:250,!down));
    };
    button.MouseEnter+=delegate{
        if(!MotionAllowed)return;
        scale.BeginAnimation(ScaleTransform.ScaleXProperty,Ease(.965,1,185));
        scale.BeginAnimation(ScaleTransform.ScaleYProperty,Ease(.955,1,185));
    };
    button.PreviewMouseLeftButtonDown+=delegate{press(true);};
    button.PreviewMouseLeftButtonUp+=delegate{press(false);};
    button.LostMouseCapture+=delegate{press(false);};
  }
  private void ShiftSwitch(object sender,RoutedEventArgs e){
    var cb=(CheckBox)sender;
    if(_updatingUI||!cb.IsVisible||!MotionAllowed)return;
    var lens=cb.Template.FindName("lens",cb) as Border;
    if(lens==null)return;
    var move=new TranslateTransform();lens.RenderTransform=move;
    move.BeginAnimation(TranslateTransform.XProperty,Ease(cb.IsChecked==true?-20:20,0,290,true));
  }
  private static readonly ControlTemplate GlassButton=GlassTemplate(@"TargetType='Button'>
   <Grid>
<Border x:Name='base' BorderBrush='{TemplateBinding BorderBrush}' CornerRadius='10' Background='{TemplateBinding Background}' BorderThickness='1'/>
<Border x:Name='shine' CornerRadius='10' Background='Transparent'/>
    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' Margin='{TemplateBinding Padding}'/>
   </Grid>
   <ControlTemplate.Triggers>
<Trigger Property='IsMouseOver' Value='True'><Setter TargetName='shine' Property='Background' Value='#248F87C9'/><Setter TargetName='base' Property='BorderBrush' Value='#86D9FA'/></Trigger>
    <Trigger Property='IsPressed' Value='True'><Setter TargetName='shine' Property='Background' Value='#32123C81'/></Trigger>
    <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='base' Property='BorderBrush' Value='#77EAFF'/></Trigger>
    <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.5'/></Trigger>
   </ControlTemplate.Triggers>");
  private static readonly ControlTemplate GlassScroll=GlassTemplate(@"TargetType='ScrollBar'>
   <Grid Background='Transparent' Width='10'>
    <Track x:Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical' Focusable='False'>
     <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton>
     <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Margin='2,1' Background='#9B819FC7' CornerRadius='4' MinHeight='20'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
     <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton>
    </Track>
   </Grid>");
  private static readonly ControlTemplate GlassChoice=GlassTemplate(@"TargetType='ComboBoxItem'>
    <Border Name='chip' Padding='12,7' Background='Transparent' CornerRadius='9'><ContentPresenter/></Border>
    <ControlTemplate.Triggers><Trigger Property='IsSelected' Value='True'><Setter TargetName='chip' Property='Background' Value='#4262C0'/></Trigger>
    <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='chip' Property='Background' Value='#39699E'/></Trigger></ControlTemplate.Triggers>");
  private void StyleScroll(){
    var bar=new Style(typeof(ScrollBar));
    var vertical=new Trigger{Property=ScrollBar.OrientationProperty,Value=Orientation.Vertical};
    vertical.Setters.Add(new Setter(ScrollBar.WidthProperty,10.0));
    vertical.Setters.Add(new Setter(ScrollBar.TemplateProperty,GlassScroll));
    bar.Triggers.Add(vertical);Resources[typeof(ScrollBar)]=bar;
  }
  private static readonly ControlTemplate GlassInput=GlassTemplate(@"TargetType='TextBox'>
   <Border x:Name='edge' BorderThickness='1' CornerRadius='14' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}'><ScrollViewer x:Name='PART_ContentHost'/></Border>
   <ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='edge' Property='BorderBrush' Value='#61BBFF'/></Trigger></ControlTemplate.Triggers>");
  private static readonly ControlTemplate GlassSelect=GlassTemplate(@"TargetType='ComboBox'>
   <Grid>
    <ToggleButton Background='{TemplateBinding Background}' Focusable='False' IsChecked='{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}'>
     <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border CornerRadius='13' Background='{TemplateBinding Background}' BorderThickness='1' BorderBrush='#68C1D9EE'/></ControlTemplate></ToggleButton.Template>
    </ToggleButton>
    <ContentPresenter Content='{TemplateBinding SelectionBoxItem}' Margin='12,9,30,9' IsHitTestVisible='False'/>
    <Path Stroke='{TemplateBinding Foreground}' Data='M0 0 L5 5 10 0' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,13,0' StrokeThickness='1.6' IsHitTestVisible='False'/>
    <Popup x:Name='PART_Popup' Placement='Bottom' AllowsTransparency='True' IsOpen='{TemplateBinding IsDropDownOpen}'><Border CornerRadius='14' Padding='7' Background='#F519294A' MinWidth='{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}'><ScrollViewer MaxHeight='290'><ItemsPresenter/></ScrollViewer></Border></Popup>
   </Grid>");
 }
}
