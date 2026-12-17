using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Nexus.Radial;
internal sealed class HudView : FrameworkElement
{
    readonly Controller owner;
    readonly bool orbOnly;
    readonly Stopwatch clock=new();
    bool ticking, shutting;
    double progress=1,from,to,sub=1;
    long start,subStart;
    int selected=-1,hoverCat=-1,hoverApp=-1;
    bool hoverOrb;
    Action? completion;
    const double PI=Math.PI;
    static readonly Color Ink=Color.FromRgb(8,15,28), White=Color.FromRgb(231,245,255), Muted=Color.FromRgb(123,158,181);
    static readonly Typeface Face=new(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);
    static readonly Typeface Mono=new(new FontFamily("Consolas"),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
    Config C=>owner.Config;
    bool Corner=>C.Mode=="corner";
    public HudView(Controller controller,bool only)
    {
        owner=controller;orbOnly=only;Focusable=!only;ClipToBounds=true;
        if(!only){MouseMove+=Move;MouseLeave+=(s,e)=>{hoverCat=hoverApp=-1;hoverOrb=false;InvalidateVisual();};MouseLeftButtonUp+=Click;}
        else{MouseEnter+=(s,e)=>InvalidateVisual();MouseLeave+=(s,e)=>InvalidateVisual();}
    }
    void StartTick(){if(ticking)return;clock.Start();CompositionTarget.Rendering+=Frame;ticking=true;}
    public void Stop(){if(ticking){CompositionTarget.Rendering-=Frame;ticking=false;}clock.Stop();}
    public void BeginOpen(){shutting=false;progress=0;Animate(1,null);}
    public void BeginClose(Action done){shutting=true;Animate(0,done);}
    void Animate(double target,Action? done){from=progress;to=target;completion=done;StartTick();start=clock.ElapsedMilliseconds;InvalidateVisual();}
    static double Ease(double x)=>1-Math.Pow(1-x,3);
    void Frame(object? s,EventArgs e)
    {
        double t=Math.Clamp((clock.ElapsedMilliseconds-start)/(double)C.AnimationMs,0,1);
        progress=from+(to-from)*Ease(t);
        if(sub<1)sub=Ease(Math.Clamp((clock.ElapsedMilliseconds-subStart)/180.0,0,1));
        InvalidateVisual();
        if(t>=1&&sub>=1){Stop();var cb=completion;completion=null;cb?.Invoke();}
    }
    void Select(int i){if(selected==i)return;selected=i;hoverApp=-1;sub=0;StartTick();subStart=clock.ElapsedMilliseconds;InvalidateVisual();}
    public void ClearSelection(){selected=-1;hoverApp=-1;sub=1;InvalidateVisual();}
    readonly record struct Layout(Point Center,double Scale,double Inner,double Outer,double AppInner,double AppOuter,double Start,double Sweep);
    Layout GetLayout()
    {
        var center=Corner?owner.OrbCenter:new Point(ActualWidth/2,ActualHeight/2);
        double max=Corner?Math.Min(ActualWidth-center.X-12,center.Y-12):Math.Min(ActualWidth,ActualHeight)/2-18;
        double s=Math.Max(.15,Math.Min(C.Scale,max/(Corner?447:313)));
        return Corner?new(center,s,143,261,276,410,-90,90):new(center,s,87,176,191,279,-112.5,360);
    }
    Color Accent(int i){if(C.Theme=="cyan")return Color.FromRgb(74,219,249);if(C.Theme=="ember")return Color.FromRgb(255,157,94);return (Color)ColorConverter.ConvertFromString(C.Categories[i].Color);}
    Color Primary=>C.Theme=="ember"?Color.FromRgb(255,157,94):Color.FromRgb(93,220,250);
    static SolidColorBrush B(Color color,double opacity=1){var b=new SolidColorBrush(Color.FromArgb((byte)Math.Clamp(Math.Round(color.A*opacity),0,255),color.R,color.G,color.B));b.Freeze();return b;}
    static Pen P(Color color,double width=1,double opacity=1){var p=new Pen(B(color,opacity),width);p.Freeze();return p;}
    static Point Pt(double r,double angle)=>new(r*Math.Cos(angle*PI/180),r*Math.Sin(angle*PI/180));
    static Geometry Ring(double r1,double r2,double a,double b)
    {
        var geo=new StreamGeometry();using(var x=geo.Open()){x.BeginFigure(Pt(r2,a),true,true);x.ArcTo(Pt(r2,b),new Size(r2,r2),0,b-a>180,SweepDirection.Clockwise,true,false);x.LineTo(Pt(r1,b),true,false);x.ArcTo(Pt(r1,a),new Size(r1,r1),0,b-a>180,SweepDirection.Counterclockwise,true,false);}geo.Freeze();return geo;
    }
    static void Arc(DrawingContext dc,double r,double a,double b,Color c,double width=1,double opacity=1)
    {
        if(b-a>=359.99){dc.DrawEllipse(null,P(c,width,opacity),new Point(0,0),r,r);return;}
        var geo=new StreamGeometry();using(var x=geo.Open()){x.BeginFigure(Pt(r,a),false,false);x.ArcTo(Pt(r,b),new Size(r,r),0,b-a>180,SweepDirection.Clockwise,true,false);}geo.Freeze();dc.DrawGeometry(null,P(c,width,opacity),geo);
    }
    void Text(DrawingContext dc,string text,Point center,double size,Color color,bool mono=false,double max=180)
    {
        if(string.IsNullOrEmpty(text))return;
        var f=new FormattedText(text,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,mono?Mono:Face,size,B(color),VisualTreeHelper.GetDpi(this).PixelsPerDip){MaxTextWidth=Math.Max(4,max),MaxLineCount=1,Trimming=TextTrimming.CharacterEllipsis,TextAlignment=TextAlignment.Center};
        dc.DrawText(f,new Point(center.X-max/2,center.Y-f.Height/2));
    }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if(orbOnly){dc.PushTransform(new TranslateTransform(ActualWidth/2,ActualHeight/2));DrawOrb(dc,IsMouseOver,false);dc.Pop();return;}
        if(ActualWidth<=0||ActualHeight<=0)return;
        var l=GetLayout();var orb=owner.OrbCenter;
        // Nearly transparent surface deliberately captures outside-clicks when expanded.
        dc.DrawRectangle(B(Ink,Math.Max(1.0/255,C.Dim*progress*(Corner?.48:1))),null,new Rect(0,0,ActualWidth,ActualHeight));
        if(progress>.001){
            dc.PushOpacity(progress);
            var center=Corner?l.Center:new Point(orb.X+(l.Center.X-orb.X)*progress,orb.Y+(l.Center.Y-orb.Y)*progress);
            dc.PushTransform(new TranslateTransform(center.X,center.Y));
            double expansion=Corner?.35+.65*progress:.22+.78*progress;
            dc.PushTransform(new ScaleTransform(l.Scale*expansion,l.Scale*expansion));
            DrawMenu(dc,l);dc.Pop();dc.Pop();dc.Pop();
        }
        dc.PushTransform(new TranslateTransform(orb.X,orb.Y));DrawOrb(dc,hoverOrb,true);dc.Pop();
    }
    void DrawOrb(DrawingContext d,bool hover,bool opened)
    {
        var c=Primary;d.PushOpacity(hover?1:C.OrbOpacity);
        var center=new Point();
        // Layered soft rings, without an always-running blur or particle timer.
        for(int i=6;i>=1;i--)d.DrawEllipse(null,P(c,1.3,hover?.06:.025),center,29+i,29+i);
        var brush=new RadialGradientBrush(B(c,.28).Color,Color.FromArgb(230,6,13,25)){GradientOrigin=new Point(.38,.28)};brush.Freeze();
        d.DrawEllipse(brush,P(c,1.25,hover?.98:.75),center,29,29);
        d.DrawEllipse(null,P(c,.55,.44),center,24,24);
        for(int i=0;i<32;i++){double a=i*11.25;d.DrawLine(P(c,i%4==0?1.4:.65,i%4==0?.9:.35),Pt(i%4==0?31:33,a),Pt(35,a));}
        Arc(d,27,-92,-10,c,2,1);Arc(d,27,90,168,c,2,.75);
        if(opened){d.DrawLine(P(White,1.9),new Point(-7,-7),new Point(7,7));d.DrawLine(P(White,1.9),new Point(-7,7),new Point(7,-7));}
        else{Glyph(d,"ai",new Point(0,-2),19,White);Text(d,"NX",new Point(0,16),7,c,true,28);}
        d.Pop();
    }
    void DrawMenu(DrawingContext d,Layout l)
    {
        int count=C.Categories.Count;var a=selected>=0?Accent(selected):Primary;
        double edge=l.AppOuter+24;
        // Graduated measuring ring and decorative data tracks.
        Arc(d,l.Inner-8,l.Start,l.Start+l.Sweep,a,.8,.42);
        Arc(d,l.Outer+7,l.Start,l.Start+l.Sweep,a,1,.48);
        Arc(d,edge,l.Start,l.Start+l.Sweep,a,.65,.32);
        int ticks=Corner?42:144;
        for(int i=0;i<=ticks;i++){
            double angle=l.Start+l.Sweep*i/ticks;double len=i%6==0?9:i%3==0?5:2.5;
            d.DrawLine(P(a,i%6==0?1.15:.6,i%6==0?.85:.30),Pt(edge-len,angle),Pt(edge,angle));
        }
        Arc(d,edge+4,l.Start+1,l.Start+l.Sweep-1,a,.55,.18);
        double catStep=l.Sweep/count;
        for(int i=0;i<count;i++){
            double start=l.Start+i*catStep,end=start+catStep,mid=(start+end)/2;var c=Accent(i);bool active=selected==i,hover=hoverCat==i;
            Sector(d,l.Inner,l.Outer,start,end,c,active,hover);
            Point pos=Pt((l.Inner+l.Outer)/2,mid);double labelMax=Corner?Math.Clamp(2*PI*((l.Inner+l.Outer)/2)*catStep/360-9,28,95):Math.Clamp(2*PI*((l.Inner+l.Outer)/2)*catStep/360-13,45,115);
            Glyph(d,C.Categories[i].Icon,new Point(pos.X,pos.Y-9),Corner?22:25,active||hover?White:c);
            Text(d,C.Categories[i].Name.ToUpperInvariant(),new Point(pos.X,pos.Y+13),Corner?9.3:10,active||hover?White:Muted,false,labelMax);
            if(!Corner)Text(d,$"{i+1:00}",Pt(l.Outer-9,mid),6.5,c,true,26);
        }
        if(selected>=0){
            var apps=C.Categories[selected].Apps;double sweep=Corner?90:Math.Min(300,apps.Count*45.0);double catMid=l.Start+(selected+.5)*catStep;
            double start=Corner?l.Start:catMid-sweep/2;double step=sweep/apps.Count;
            d.PushOpacity(sub);
            for(int i=0;i<apps.Count;i++){
                double aa=start+i*step,bb=aa+step,mid=(aa+bb)/2;bool hovered=hoverApp==i;
                Sector(d,l.AppInner,l.AppOuter,aa,bb,a,false,hovered);
                Point pos=Pt((l.AppInner+l.AppOuter)/2,mid);double max=Math.Clamp(2*PI*((l.AppInner+l.AppOuter)/2)*step/360-15,34,132);
                Glyph(d,apps[i].Kind=="url"?"web":apps[i].Kind=="path"?"folder":C.Categories[selected].Icon,new Point(pos.X,pos.Y-11),25,hovered?White:a);
                Text(d,apps[i].Name,new Point(pos.X,pos.Y+12),Corner?11:12,hovered?White:Color.FromRgb(199,224,242),false,max);
                if(!Corner||apps.Count<=5)Text(d,$"/ {i+1:00}",new Point(pos.X,pos.Y+27),7,Muted,true,max);
            }
            Arc(d,l.AppOuter+5,start,start+sweep,a,1.4,.8);d.Pop();
            Arc(d,l.Outer+12,l.Start+selected*catStep+1.5,l.Start+(selected+1)*catStep-1.5,a,2.1,1);
        }else{
            Arc(d,l.AppInner+8,l.Start+2,l.Start+l.Sweep-2,a,.55,.18);
            // Subtle empty rail, ready for the second ring.
            for(int i=0;i<6;i++)Arc(d,l.AppOuter-9,l.Start+i*l.Sweep/6+1,l.Start+(i+1)*l.Sweep/6-1,a,1.1,.13);
        }
        if(Corner){
            var pos=Pt(93,-45);Glyph(d,selected>=0?C.Categories[selected].Icon:"ai",new Point(pos.X,pos.Y-13),21,a);
            Text(d,selected>=0?C.Categories[selected].Name:"NEXUS",new Point(pos.X,pos.Y+7),11,White,false,85);
            Text(d,selected>=0?"SELECT APP":"QUICK ACCESS",new Point(pos.X,pos.Y+22),7,Muted,true,85);
            Arc(d,132,-88,-2,a,1,.58);Arc(d,124,-80,-10,a,.6,.35);
            if(selected>=0)Text(d,"// "+C.Categories[selected].Apps.Count.ToString("00")+" ACCESOS",new Point(210,24),9,a,true,170);
            else Text(d,"// SISTEMA DE ACCESO",new Point(210,24),9,Muted,true,170);
        }else{
            var g=new RadialGradientBrush(B(a,.22).Color,B(Ink,.97).Color);d.DrawEllipse(g,P(a,1,.8),new Point(),72,72);
            Arc(d,66,-92,2,a,2.2);Arc(d,66,50,151,a,1.2,.65);Arc(d,61,0,360,a,.55,.48);
            Text(d,"N E X U S",new Point(0,-26),11,a,true,114);
            Text(d,selected>=0?C.Categories[selected].Name:DateTime.Now.ToString("HH:mm"),new Point(0,1),selected>=0?18:28,White,false,119);
            Text(d,selected>=0?"SELECT APP":"RADIAL ACCESS",new Point(0,27),8,Muted,true,115);
        }
    }
    static void Sector(DrawingContext d,double r1,double r2,double start,double end,Color c,bool active,bool hover)
    {
        double gap=Math.Min(1.05,(end-start)*.09);double a=start+gap,b=end-gap;
        var geo=Ring(r1,r2,a,b);bool bright=active||hover;
        var grad=new LinearGradientBrush();grad.StartPoint=new Point(.12,.06);grad.EndPoint=new Point(.92,.98);
        grad.GradientStops.Add(new GradientStop(B(c,bright?.42:.15).Color,0));grad.GradientStops.Add(new GradientStop(B(Ink,.97).Color,.7));grad.GradientStops.Add(new GradientStop(B(c,bright?.25:.08).Color,1));grad.Freeze();
        if(bright){for(int i=4;i>=1;i--)d.DrawGeometry(null,P(c,i*2,.045),geo);}
        d.DrawGeometry(grad,P(c,bright?1.5:.85,bright?.98:.46),geo);
        Arc(d,r2-3,a+Math.Min(.5,(b-a)/4),b-Math.Min(.5,(b-a)/4),c,bright?2.3:.85,bright?1:.45);
        Arc(d,r1+4,a,b,c,.55,.25);
        var p=Pt(r2-7,(a+b)/2);d.DrawEllipse(B(c,bright?1:.52),null,p,1.7,1.7);
    }
    static void Glyph(DrawingContext d,string key,Point center,double size,Color color)
    {
        d.PushTransform(new TranslateTransform(center.X,center.Y));d.PushTransform(new ScaleTransform(size/24,size/24));var pen=P(color,1.65);
        void Line(double x1,double y1,double x2,double y2)=>d.DrawLine(pen,new Point(x1,y1),new Point(x2,y2));
        void Circle(double x,double y,double r)=>d.DrawEllipse(null,pen,new Point(x,y),r,r);
        void Rect(double x,double y,double w,double h,double r=2)=>d.DrawRoundedRectangle(null,pen,new Rect(x,y,w,h),r,r);
        switch(key){
            case "code":Line(-3,-8,-10,0);Line(-10,0,-3,8);Line(3,-8,10,0);Line(10,0,3,8);Line(2,-10,-2,10);break;
            case "game":Rect(-11,-6,22,12,4);Line(-7,0,-1,0);Line(-4,-3,-4,3);Circle(6,-2,1);Circle(8,2,1);break;
            case "chat":Rect(-10,-8,20,14,4);Line(-5,6,-5,10);Line(-5,10,1,6);for(int i=-1;i<=1;i++)d.DrawEllipse(B(color),null,new Point(i*5,-1),1,1);break;
            case "music":Line(-3,6,-3,-8);Line(-3,-8,8,-11);Line(8,-11,8,3);Line(-3,-4,8,-7);d.DrawEllipse(B(color),null,new Point(-6,7),3.7,2.7);d.DrawEllipse(B(color),null,new Point(5,4),3.7,2.7);break;
            case "system":Circle(0,0,7);Circle(0,0,3);for(int i=0;i<8;i++){var a=Pt(7,i*45);var b=Pt(11,i*45);d.DrawLine(pen,a,b);}break;
            case "web":Circle(0,0,10);d.DrawEllipse(null,pen,new Point(),4,10);Line(-9,0,9,0);break;
            case "folder":Line(-10,-6,-2,-6);Line(-2,-6,1,-3);Line(1,-3,10,-3);Line(10,-3,10,8);Line(10,8,-10,8);Line(-10,8,-10,-6);break;
            default:Line(0,-11,9,0);Line(9,0,0,11);Line(0,11,-9,0);Line(-9,0,0,-11);Circle(0,0,2.7);Line(-12,0,-10,0);Line(10,0,12,0);break;
        }d.Pop();d.Pop();
    }
    (int cat,int app,bool orb,bool core) Hit(Point p)
    {
        var o=owner.OrbCenter;if((p-o).Length<=36)return(-1,-1,true,false);
        var l=GetLayout();var v=(p-l.Center)/l.Scale;double r=v.Length;double angle=Math.Atan2(v.Y,v.X)*180/PI;
        double rel=((angle-l.Start)%360+360)%360;
        if(r>=l.Inner&&r<=l.Outer&&rel<l.Sweep){int i=Math.Min(C.Categories.Count-1,(int)(rel/(l.Sweep/C.Categories.Count)));return(i,-1,false,false);}
        if(selected>=0&&r>=l.AppInner&&r<=l.AppOuter){var apps=C.Categories[selected].Apps;double sweep=Corner?90:Math.Min(300,apps.Count*45.0),start=Corner?l.Start:l.Start+(selected+.5)*l.Sweep/C.Categories.Count-sweep/2;double rr=((angle-start)%360+360)%360;if(rr<sweep)return(-1,Math.Min(apps.Count-1,(int)(rr/(sweep/apps.Count))),false,false);}
        if(!Corner&&r<72)return(-1,-1,false,true);
        return(-1,-1,false,false);
    }
    void Move(object sender,MouseEventArgs e){if(shutting||progress<.95)return;var h=Hit(e.GetPosition(this));if(h.cat!=hoverCat||h.app!=hoverApp||h.orb!=hoverOrb){hoverCat=h.cat;hoverApp=h.app;hoverOrb=h.orb;Cursor=h.cat>=0||h.app>=0||h.orb||h.core?Cursors.Hand:Cursors.Arrow;InvalidateVisual();}}
    void Click(object sender,MouseButtonEventArgs e){if(shutting||progress<.85)return;var h=Hit(e.GetPosition(this));e.Handled=true;if(h.orb){owner.Close();return;}if(h.app>=0&&selected>=0){owner.Launch(C.Categories[selected].Apps[h.app]);return;}if(h.cat>=0){if(h.cat==selected)ClearSelection();else Select(h.cat);return;}if(h.core&&selected>=0){ClearSelection();return;}owner.Close();}
}
