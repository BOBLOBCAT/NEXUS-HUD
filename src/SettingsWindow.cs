using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;

namespace Nexus.Radial;
internal sealed class SettingsWindow : Window
{
    readonly Controller owner;
    readonly ComboBox mode,theme;
    readonly Slider scale,opacity,dim,duration;
    readonly CheckBox hotkey;
    readonly TextBox json;
    readonly TextBlock status;
    static Brush Brush(string c)=>(Brush)new BrushConverter().ConvertFromString(c)!;
    static readonly Brush Bg=Brush("#0B1220"),Panel=Brush("#111E30"),Text=Brush("#E3F3FF"),Soft=Brush("#91ABC2"),Accent=Brush("#64DFF8");
    public SettingsWindow(Controller controller)
    {
        owner=controller;Title="NEXUS / Configuración";Width=790;Height=690;MinWidth=650;MinHeight=530;WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=Bg;Foreground=Text;FontFamily=new FontFamily("Segoe UI");
        var root=new Grid{Margin=new Thickness(25)};root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});Content=root;
        var head=new StackPanel{Margin=new Thickness(0,0,0,18)};head.Children.Add(new TextBlock{Text="N E X U S   /   R A D I A L",Foreground=Accent,FontSize=23,FontWeight=FontWeights.SemiBold});head.Children.Add(new TextBlock{Text="CONFIGURACIÓN DE INTERFAZ  •  v1.0",Foreground=Soft,FontSize=11,Margin=new Thickness(0,5,0,0)});root.Children.Add(head);
        var tabs=new TabControl{Background=Panel,Foreground=Text,BorderBrush=Brush("#31465A")};Grid.SetRow(tabs,1);root.Children.Add(tabs);
        var general=new StackPanel{Margin=new Thickness(18)};tabs.Items.Add(new TabItem{Header="  Interfaz  ",Content=new ScrollViewer{Content=general,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},Foreground=Brush("#122137")});
        mode=Combo(general,"Modo de apertura",new[]{"Esquina — abanico alrededor del botón","Centro — círculo completo"},owner.Config.Mode=="corner"?0:1);
        theme=Combo(general,"Identidad visual",new[]{"Prism — colores por categoría","Cyan — azul holográfico","Ember — naranja tecnológico"},owner.Config.Theme=="cyan"?1:owner.Config.Theme=="ember"?2:0);
        scale=SliderRow(general,"Tamaño del menú",.65,1.3,owner.Config.Scale,.05,v=>$"{v:P0}");
        opacity=SliderRow(general,"Opacidad del botón",.25,1,owner.Config.OrbOpacity,.05,v=>$"{v:P0}");
        dim=SliderRow(general,"Oscurecimiento del fondo",0,.65,owner.Config.Dim,.05,v=>$"{v:P0}");
        duration=SliderRow(general,"Duración de animación",100,650,owner.Config.AnimationMs,10,v=>$"{v:0} ms");
        hotkey=new CheckBox{Content="Habilitar Ctrl + Alt + Espacio",IsChecked=owner.Config.Hotkey,Foreground=Text,Margin=new Thickness(0,16,0,5)};general.Children.Add(hotkey);
        general.Children.Add(new TextBlock{Text="Esc cierra el menú. Tab cambia el modo mientras está abierto. Retroceso vuelve a categorías.",Foreground=Soft,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)});
        var editor=new DockPanel{Margin=new Thickness(16)};tabs.Items.Add(new TabItem{Header="  Aplicaciones / JSON  ",Content=editor,Foreground=Brush("#122137")});
        var explain=new TextBlock{Text="Edita las categorías y accesos (1–8 por grupo). Los tipos son start, url, path y exe. Para start, target es el nombre del menú Inicio. Los ajustes de la primera pestaña prevalecen al guardar.",TextWrapping=TextWrapping.Wrap,Foreground=Soft,Margin=new Thickness(0,0,0,12)};DockPanel.SetDock(explain,Dock.Top);editor.Children.Add(explain);
        var links=new WrapPanel{Margin=new Thickness(0,8,0,0)};DockPanel.SetDock(links,Dock.Bottom);editor.Children.Add(links);
        AddButton(links,"Abrir carpeta de configuración",()=>Process.Start(new ProcessStartInfo(Config.Folder){UseShellExecute=true}));AddButton(links,"Restaurar aplicaciones de fábrica",()=>{if(MessageBox.Show("¿Restaurar la lista de accesos?","NEXUS",MessageBoxButton.YesNo)==MessageBoxResult.Yes)json!.Text=Config.Defaults().Serialize();});
        json=new TextBox{Text=owner.Config.Serialize(),AcceptsReturn=true,AcceptsTab=true,FontFamily=new FontFamily("Consolas"),FontSize=12,Background=Bg,Foreground=Text,BorderBrush=Brush("#31465A"),Padding=new Thickness(12),HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};editor.Children.Add(json);
        var foot=new StackPanel{Margin=new Thickness(0,15,0,0)};Grid.SetRow(foot,2);root.Children.Add(foot);status=new TextBlock{Foreground=Soft,Text="Los cambios se aplican al guardar.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};foot.Children.Add(status);
        var buttons=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};foot.Children.Add(buttons);AddButton(buttons,"Cancelar",Close);AddButton(buttons,"Guardar y aplicar",Save,true);
    }
    void Save(){try{var c=Config.Parse(json.Text);c.Mode=mode.SelectedIndex==1?"center":"corner";c.Theme=new[]{"prism","cyan","ember"}[Math.Max(0,theme.SelectedIndex)];c.Scale=scale.Value;c.OrbOpacity=opacity.Value;c.Dim=dim.Value;c.AnimationMs=(int)duration.Value;c.Hotkey=hotkey.IsChecked==true;owner.Apply(c);Close();}catch(Exception e){status.Foreground=Brush("#FF94A2");status.Text=e.Message;}}
    static void Label(StackPanel p,string s)=>p.Children.Add(new TextBlock{Text=s,Foreground=Text,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,12,0,5)});
    static ComboBox Combo(StackPanel p,string label,string[] values,int chosen){Label(p,label);var c=new ComboBox{ItemsSource=values,SelectedIndex=chosen,Padding=new Thickness(8,4,8,4)};p.Children.Add(c);return c;}
    static Slider SliderRow(StackPanel p,string label,double min,double max,double value,double step,Func<double,string> display){var row=new DockPanel{Margin=new Thickness(0,12,0,3)};var val=new TextBlock{Text=display(value),Foreground=Accent,HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(val,Dock.Right);row.Children.Add(val);row.Children.Add(new TextBlock{Text=label,Foreground=Text,FontWeight=FontWeights.SemiBold});p.Children.Add(row);var slider=new Slider{Minimum=min,Maximum=max,Value=value,TickFrequency=step,IsSnapToTickEnabled=true};slider.ValueChanged+=(s,e)=>val.Text=display(e.NewValue);p.Children.Add(slider);return slider;}
    static void AddButton(Panel panel,string label,Action action,bool primary=false){var b=new Button{Content=label,Padding=new Thickness(12,7,12,7),Margin=new Thickness(0,0,8,3),Background=primary?Accent:Brush("#20354A"),Foreground=primary?Bg:Text,BorderBrush=Brush("#3A6176")};b.Click+=(s,e)=>action();panel.Children.Add(b);}
}
