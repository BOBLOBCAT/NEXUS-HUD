using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace Nexus.Radial;
internal static class Program
{
    [STAThread] public static void Main()
    {
        using var mutex=new Mutex(true,"Local\\NexusRadial.SingleInstance",out bool first);
        if(!first){MessageBox.Show("NEXUS ya está abierto. Busca el círculo o el icono de la bandeja.","NEXUS");return;}
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        app.DispatcherUnhandledException+=(s,e)=>{MessageBox.Show(e.Exception.Message,"NEXUS — Error");e.Handled=true;};
        try{var controller=new Controller();app.Exit+=(s,e)=>controller.Dispose();app.Run();}
        catch(Exception e){MessageBox.Show(e.Message,"NEXUS — Inicio");}
    }
}
internal sealed class Controller : IDisposable
{
    internal Config Config {get;private set;}
    internal Launcher Launcher {get;}=new();
    private readonly Window orb;
    private readonly HudView orbView;
    private Window? overlay;
    private HudView? menuView;
    private SettingsWindow? settings;
    private readonly Forms.NotifyIcon tray;
    private readonly Forms.ToolStripMenuItem modeItem;
    private IntPtr hotkeyHandle;
    private bool registered;
    private bool closing;
    private readonly Drawing.Icon trayIcon;
    private const int HOTKEY=0x441;
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mod,uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    internal Controller()
    {
        try{Config=Nexus.Radial.Config.Load();}catch(Exception e){MessageBox.Show("Configuración inválida; se usarán los valores de fábrica. El archivo original no se modifica hasta guardar.\n"+e.Message,"NEXUS");Config=Nexus.Radial.Config.Defaults();}
        orb=MakeWindow();orb.Width=76;orb.Height=76;orb.ShowActivated=false;
        orbView=new HudView(this,true);orb.Content=orbView;
        orbView.MouseLeftButtonUp+=(s,e)=>Toggle();
        orbView.MouseEnter+=(s,e)=>orbView.InvalidateVisual();orbView.MouseLeave+=(s,e)=>orbView.InvalidateVisual();
        var cm=new ContextMenu(); Add(cm,"Abrir / cerrar",Toggle);Add(cm,"Cambiar modo",SwitchMode);Add(cm,"Configuración",OpenSettings);Add(cm,"Salir",Exit);orbView.ContextMenu=cm;
        orb.SourceInitialized+=(s,e)=>{var source=(HwndSource)PresentationSource.FromVisual(orb)!;source.AddHook(WndProc);hotkeyHandle=source.Handle;Register();};
        PlaceOrb();orb.Show();
        trayIcon=MakeIcon();tray=new Forms.NotifyIcon{Icon=trayIcon,Text="NEXUS Radial",Visible=true};
        var t=new Forms.ContextMenuStrip();t.Items.Add("Abrir / cerrar",null,(s,e)=>Toggle());modeItem=new Forms.ToolStripMenuItem("Cambiar a modo central",null,(s,e)=>SwitchMode());t.Items.Add(modeItem);t.Items.Add("Configuración",null,(s,e)=>OpenSettings());t.Items.Add("Detectar aplicaciones",null,(s,e)=>{Launcher.Refresh();Notify("Catálogo","Actualizando aplicaciones del menú Inicio.");});t.Items.Add(new Forms.ToolStripSeparator());t.Items.Add("Salir",null,(s,e)=>Exit());tray.ContextMenuStrip=t;tray.DoubleClick+=(s,e)=>Toggle();
        UpdateModeLabel();Launcher.Refresh();
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=DisplayChanged;
    }
    private static Drawing.Icon MakeIcon(){using var b=new Drawing.Bitmap(32,32);using var g=Drawing.Graphics.FromImage(b);g.SmoothingMode=Drawing.Drawing2D.SmoothingMode.AntiAlias;g.Clear(Drawing.Color.Transparent);using var pen=new Drawing.Pen(Drawing.Color.Cyan,2);using var dark=new Drawing.SolidBrush(Drawing.Color.FromArgb(230,12,25,42));g.FillEllipse(dark,2,2,28,28);g.DrawEllipse(pen,3,3,26,26);g.DrawPolygon(pen,new[]{new Drawing.Point(16,6),new Drawing.Point(22,16),new Drawing.Point(16,26),new Drawing.Point(10,16)});IntPtr h=b.GetHicon();try{return (Drawing.Icon)Drawing.Icon.FromHandle(h).Clone();}finally{DestroyIcon(h);}}
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr h);
    private void DisplayChanged(object? s,EventArgs e)=>Application.Current.Dispatcher.BeginInvoke(new Action(()=>{Close(false);PlaceOrb();}));
    private static void Add(ContextMenu menu,string label,Action action){var i=new MenuItem{Header=label};i.Click+=(s,e)=>action();menu.Items.Add(i);}
    private static Window MakeWindow()=>new(){WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false,Topmost=true,WindowStartupLocation=WindowStartupLocation.Manual};
    private void PlaceOrb(){var r=SystemParameters.WorkArea;orb.Left=r.Left+10;orb.Top=r.Bottom-orb.Height-10;}
    internal Point OrbCenter=>new(orb.Left+orb.Width/2-SystemParameters.WorkArea.Left,orb.Top+orb.Height/2-SystemParameters.WorkArea.Top);
    private IntPtr WndProc(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled){if(msg==0x312&&wp.ToInt32()==HOTKEY){handled=true;Toggle();}return IntPtr.Zero;}
    private void Register(){if(hotkeyHandle==IntPtr.Zero)return;if(registered)UnregisterHotKey(hotkeyHandle,HOTKEY);registered=false;if(Config.Hotkey)registered=RegisterHotKey(hotkeyHandle,HOTKEY,0x4003,0x20);}
    internal void Toggle(){if(closing)return;if(overlay!=null){Close();return;}Open();}
    private void Open()
    {
        var area=SystemParameters.WorkArea;overlay=MakeWindow();overlay.Left=area.Left;overlay.Top=area.Top;overlay.Width=area.Width;overlay.Height=area.Height;
        var win=overlay;menuView=new HudView(this,false);win.Content=menuView;
        win.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){Close();e.Handled=true;}else if(e.Key==Key.Tab){SwitchMode();e.Handled=true;}else if(e.Key==Key.Back){menuView?.ClearSelection();e.Handled=true;}};
        win.Deactivated+=(s,e)=>{if(overlay==win&&!closing)Close(false);};
        orbView.Opacity=0;win.Show();win.Activate();menuView.Focus();menuView.BeginOpen();
    }
    internal void Close(bool animate=true)
    {
        if(overlay==null)return;if(closing&&animate)return;
        closing=true;var win=overlay;
        void Finish(){if(overlay!=win)return;overlay=null;menuView?.Stop();menuView=null;win.Close();orbView.Opacity=1;closing=false;}
        if(animate&&menuView!=null)menuView.BeginClose(Finish);else Finish();
    }
    internal void SwitchMode(){bool reopen=overlay!=null&&!closing;Close(false);Config.Mode=Config.Mode=="corner"?"center":"corner";try{Config.Save();}catch(Exception e){Notify("No se pudo guardar",e.Message);}UpdateModeLabel();if(reopen)Open();}
    private void UpdateModeLabel()=>modeItem.Text=Config.Mode=="corner"?"Cambiar a modo central":"Cambiar a modo esquina";
    internal async void Launch(AppItem item){Close();var err=await Launcher.Launch(item);if(err!=null)Notify("No se pudo abrir "+item.Name,err);}
    private void Notify(string title,string text)=>tray.ShowBalloonTip(3500,title,text,Forms.ToolTipIcon.Info);
    internal void OpenSettings(){Close(false);if(settings!=null){settings.Activate();return;}settings=new SettingsWindow(this);settings.Closed+=(s,e)=>settings=null;settings.Show();settings.Activate();}
    internal void Apply(Config cfg){cfg.Save();Config=cfg;Register();UpdateModeLabel();orbView.InvalidateVisual();}
    private void Exit()=>Application.Current.Shutdown();
    public void Dispose(){Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=DisplayChanged;if(registered)UnregisterHotKey(hotkeyHandle,HOTKEY);menuView?.Stop();tray.Visible=false;tray.Dispose();trayIcon.Dispose();}
}
