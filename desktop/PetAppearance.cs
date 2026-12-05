using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        const double ArrivalTime=1.55,DepartureTime=1.25;
        readonly Grid stage=new Grid();
        StarCurtain starCurtain;
        double appearanceAt,departureFrom;
        bool departing,exitReady;
        DispatcherTimer departureTimer;

        void AddCurtain()
        {
            starCurtain=new StarCurtain(art.InkBounds());
            stage.Children.Add(starCurtain);
            art.OpacityMask=starCurtain.Mask;
            art.RenderTransform=starCurtain.Lift;
        }

        void BeginDeparture(object sender,CancelEventArgs e)
        {
            if(exitReady || !IsLoaded || wand==null || Dispatcher.HasShutdownStarted) return;
            e.Cancel=true;
            if(departing) return;
            double now=watch.Elapsed.TotalSeconds;
            departureFrom=starCurtain==null?1:Math.Min(1,(now-appearanceAt)/ArrivalTime);
            departing=true;
            if(GetCapture()==handle) ReleaseCapture();
            if(starCurtain==null) AddCurtain();
            appearanceAt=now;
            SampleAppearance(now);
            var duration=TimeSpan.FromSeconds(Math.Max(.02,departureFrom*DepartureTime));
            foreach(Window w in OwnedWindows)
            {
                w.IsEnabled=false;
                if(w!=wand && w.IsVisible)
                    w.BeginAnimation(OpacityProperty,new DoubleAnimation(0,TimeSpan.FromMilliseconds(Math.Min(230,duration.TotalMilliseconds))));
            }
            // Closing must finish even when a locked desktop suspends presentation callbacks.
            departureTimer=new DispatcherTimer { Interval=duration };
            departureTimer.Tick+=delegate {departureTimer.Stop();exitReady=true;Close();};
            departureTimer.Start();
        }

        void SampleAppearance(double now)
        {
            double u=departing?departureFrom-(now-appearanceAt)/DepartureTime:(now-appearanceAt)/ArrivalTime;
            if(!departing && u>=1)
            {
                art.Opacity=wand.Opacity=1;art.OpacityMask=null;art.RenderTransform=Transform.Identity;
                stage.Children.Remove(starCurtain);starCurtain=null;return;
            }
            u=Math.Min(1,Math.Max(0,u));
            starCurtain.Sample(u,departing);
            art.Opacity=StarCurtain.Ease((u-.08)/.66);
            wand.Opacity=StarCurtain.Ease((u-.27)/.55);
        }
    }

    sealed partial class QueenArt
    {
        // Measure the current pose once. Kneeling, flying and serpent silhouettes have different baselines.
        internal Rect InkBounds()
        {
            int left=width,top=height,right=-1,bottom=-1;
            for(int y=0;y<height;y++) for(int x=0;x<width;x++)
            {
                if(((uint)pixels[y*width+x]>>24)<24) continue;
                if(x<left)left=x;if(x>right)right=x;if(y<top)top=y;bottom=y;
            }
            return right<left?new Rect(LeftGutter+38,32,210,300):
                new Rect(left/scale,top/scale,(right-left+1)/scale,(bottom-top+1)/scale);
        }
    }

    sealed class StarCurtain : FrameworkElement
    {
        static readonly Geometry glint=Geometry.Parse("M 0,-1 Q .10,-.15 .69,0 Q .11,.10 0,1 Q -.11,.10 -.69,0 Q -.10,-.15 0,-1 Z");
        static readonly Geometry heart=Geometry.Parse("M 0,.88 C -.24,.60 -1.05,.09 -.92,-.45 C -.83,-.90 -.26,-.96 0,-.55 C .27,-.96 .83,-.90 .92,-.45 C 1.05,.09 .24,.60 0,.88 Z");
        static readonly Brush glow=new RadialGradientBrush(Color.FromArgb(173,255,161,214),Colors.Transparent);
        static readonly Pen rim=new Pen(new SolidColorBrush(Color.FromArgb(205,255,184,216)),1.35);
        static StarCurtain(){glint.Freeze();heart.Freeze();glow.Freeze();rim.Freeze();}
        internal readonly TranslateTransform Lift=new TranslateTransform();
        internal readonly LinearGradientBrush Mask=new LinearGradientBrush(Color.FromArgb(148,255,255,255),Colors.White,90)
            {MappingMode=BrushMappingMode.Absolute};
        readonly Rect body;
        double progress,sweepY;
        bool leaving;

        internal StarCurtain(Rect bodyBounds){body=bodyBounds;IsHitTestVisible=false;}
        internal static double Ease(double u){u=Math.Min(1,Math.Max(0,u));return u*u*(3-2*u);}
        internal void Sample(double u,bool exit)
        {
            progress=u;leaving=exit;
            sweepY=body.Bottom+16-(body.Height+32)*Ease((u-.16)/.65);
            Lift.Y=-9*(1-Ease(u/.88));
            double edge=sweepY-Lift.Y;
            Mask.StartPoint=new Point(0,edge-32);Mask.EndPoint=new Point(0,edge+32);
            InvalidateVisual();
        }
        static void Jewel(DrawingContext dc,Geometry shape,Brush ink,double x,double y,double size)
        {
            dc.PushTransform(new MatrixTransform(size,0,0,size,x,y));
            dc.DrawGeometry(ink,null,shape);dc.Pop();
        }
        protected override void OnRender(DrawingContext dc)
        {
            double u=progress,light=Ease(u/.12)*(1-Ease((u-.79)/.21));
            if(light<=0)return;
            double x=body.Left+body.Width*.5,foot=Math.Min(QueenArt.CanvasHeight-11,body.Bottom-3);
            double open=Ease(u/.27)*(1-Ease((u-.73)/.27));
            double rx=Math.Min(94,body.Width*.47)*open;
            dc.PushOpacity(light);
            dc.DrawEllipse(glow,null,new Point(x,foot),rx+9,4+rx*.20);
            dc.DrawEllipse(null,rim,new Point(x,foot),rx,rx*.16);
            // Two lights trace the tilted ring, then lift its shimmer across the silhouette.
            for(int i=0;i<2;i++)
            {
                double a=u*6.0+i*Math.PI;
                Jewel(dc,glint,Brushes.Cornsilk,x+rx*Math.Cos(a),foot+rx*.16*Math.Sin(a),3+2*open);
            }
            double y=Math.Max(body.Top+3,Math.Min(foot,sweepY));
            for(int i=0;i<13;i++)
            {
                double phase=(i*.618+u*1.4)%1,side=Math.Sin(i*2.40+u*3.5);
                double sx=x+side*rx*(.32+.68*phase),sy=y-25*phase+10*Math.Cos(i*2.40+u*3.5);
                Jewel(dc,glint,i%3==0?Brushes.Cornsilk:Brushes.LavenderBlush,sx,sy,(1+3*Math.Sin(Math.PI*phase))*open);
            }
            double flash=Math.Sin(Math.PI*Math.Min(1,u/.39));
            if(flash>.001)
            {
                var seed=new Point(x,foot-7);
                dc.DrawEllipse(glow,null,seed,28*flash,19*flash);
                Jewel(dc,leaving?heart:glint,leaving?Brushes.LightPink:Brushes.Cornsilk,seed.X,seed.Y,(leaving?11:15)*flash);
                Jewel(dc,glint,Brushes.FloralWhite,seed.X-2*flash,seed.Y-2*flash,4*flash);
            }
            dc.Pop();
        }
    }
}
