using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed class MoodStarWindow : Window
    {
        readonly Action<MoodStarWindow> collect;
        readonly Gem gem;
        IntPtr handle;
        internal Point Center;
        internal Vector Velocity;
        internal double Radius,Age,FlashAge;
        internal bool IsDim { get; private set; }
        internal readonly int InsightReward;
        internal bool Flashing { get; private set; }
        internal double FlashDuration { get { return IsDim?.98:.64; } }

        internal MoodStarWindow(Window owner,bool dim,Action<MoodStarWindow> collect,int insightReward=0)
        {
            this.collect=collect; IsDim=dim;
            InsightReward=insightReward;
            Owner=owner; Topmost=owner.Topmost;
            WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true; Background=Brushes.Transparent;
            ShowActivated=false; ShowInTaskbar=false; Focusable=false;
            WindowStartupLocation=WindowStartupLocation.Manual;
            Title=insightReward>0?"洞察 · 星星":dim?"憎恶女王 · 掌心暗星":"憎恶女王 · 魔法星星";
            Content=gem=new Gem(this);
            SourceInitialized+=delegate {
                var source=(HwndSource)PresentationSource.FromVisual(this);
                handle=source.Handle;
                SetWindowLong(handle,-20,GetWindowLong(handle,-20)|0x08000000|0x80); // NOACTIVATE | TOOLWINDOW
                source.AddHook(Observe);
            };
        }
        internal void Present(Matrix ownerToDevice)
        {
            // Center and Radius belong to the pet's world DIP grid. The popup can have a different DPI.
            var worldToLocal=ownerToDevice;
            var source=handle==IntPtr.Zero?null:HwndSource.FromHwnd(handle);
            if(source!=null && source.CompositionTarget!=null)
                worldToLocal.Append(source.CompositionTarget.TransformFromDevice);
            else worldToLocal=Matrix.Identity;
            var center=worldToLocal.Transform(Center);
            double r=Radius*worldToLocal.M11,side=2*Math.Ceiling((Flashing?3.45:1.9)*r+1);
            if(Width!=side) Width=Height=side;
            if(Topmost!=Owner.Topmost) Topmost=Owner.Topmost;
            WindowPlacement.Move(this,handle,center.X-side/2,center.Y-side/2);
            gem.Pose(r,FlashAge/FlashDuration,Flashing || IsDim || InsightReward>0?1:Math.Min(1,(MoodStars.FlightSeconds-Age)/.6));
        }
        internal void StartFlash()
        {
            Flashing=true;
            // Alpha now extends past the original star. The entire burst passes clicks to other apps.
            SetWindowLong(handle,-20,GetWindowLong(handle,-20)|0x20); // WS_EX_TRANSPARENT
            gem.InvalidateVisual();
        }
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd,int index,int value);
        static Point Unpack(IntPtr value)
        {
            int bits=unchecked((int)value.ToInt64());
            return new Point((short)bits,(short)(bits>>16));
        }
        IntPtr Observe(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled)
        {
            switch(msg)
            {
                case 0x84: // WM_NCHITTEST uses screen pixels, including negative monitor coordinates.
                    handled=true;
                    return new IntPtr(!Flashing && gem.Hits(PointFromScreen(Unpack(lp)))?1:-1);
                case 0x21: // WM_MOUSEACTIVATE
                    handled=true; return new IntPtr(3);
                case 0x201: // WM_LBUTTONDOWN uses client pixels.
                    var source=HwndSource.FromHwnd(hwnd);
                    if(!Flashing && gem.Hits(source.CompositionTarget.TransformFromDevice.Transform(Unpack(lp))))
                        collect(this);
                    handled=true; break;
            }
            return IntPtr.Zero;
        }

        sealed class Gem : FrameworkElement
        {
            static readonly Geometry star=Geometry.Parse("M 0,-9.6 L 2.8,-3.5 9.2,-2.8 4.4,1.8 5.7,8 -0.1,4.8 -5.7,8 -4.4,1.8 -9.2,-2.8 -2.8,-3.5 Z");
            static readonly Geometry facet=Geometry.Parse("M 0,-8.6 L 0,.2 -2.4,-3.1 Z M -8,-2.5 L 0,.2 -4,1.3 Z M 0,.2 L 5.1,7.1 .1,4.3 Z");
            static readonly Geometry glint=Geometry.Parse("M -1.7,-4.7 L -1.3,-3.1 .2,-2.7 -1.3,-2.3 -1.7,-.9 -2.1,-2.3 -3.5,-2.7 -2.1,-3.1 Z");
            static readonly Brush gold=new LinearGradientBrush(Color.FromRgb(255,251,174),Color.FromRgb(255,157,69),65);
            static readonly Brush dusk=new LinearGradientBrush(Color.FromRgb(193,181,224),Color.FromRgb(80,65,121),65);
            static readonly Brush gildedHalo=Halo(Color.FromArgb(205,255,218,111));
            static readonly Brush lunarHalo=Halo(Color.FromArgb(161,196,161,255));
            static readonly Geometry twinkle=Geometry.Parse("M 0,-1 Q .1,-.12 .8,0 Q .12,.07 0,1 Q -.1,.14 -.8,0 Q -.10,-.12 0,-1 Z");
            static readonly Brush lightFacet=new SolidColorBrush(Color.FromArgb(145,255,255,219));
            static readonly Brush dimFacet=new SolidColorBrush(Color.FromArgb(85,215,195,228));
            static readonly Pen goldEdge=Outline(Color.FromRgb(181,99,67),.78);
            static readonly Pen dimEdge=Outline(Color.FromRgb(70,56,91),.78);
            static readonly Pen spark=Outline(Color.FromRgb(255,224,134),1);
            static readonly Pen pearl=Outline(Color.FromArgb(224,255,249,224),.8);
            static readonly Pen lavender=Outline(Color.FromArgb(221,228,198,255),.85);
            readonly MoodStarWindow window;
            double radius,phase,opacity,angle;

            static Gem()
            {
                foreach(var shape in new[]{star,facet,glint,twinkle}) shape.Freeze();
                foreach(var brush in new[]{gold,dusk,lightFacet,dimFacet}) brush.Freeze();
            }
            static Brush Halo(Color tint)
            {
                var brush=new RadialGradientBrush();
                brush.GradientStops.Add(new GradientStop(tint,0));
                brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(tint.A*.60),tint.R,tint.G,tint.B),.42));
                brush.GradientStops.Add(new GradientStop(Color.FromArgb(0,tint.R,tint.G,tint.B),1));
                brush.Freeze(); return brush;
            }
            static Pen Outline(Color color,double width)
            {
                var pen=new Pen(new SolidColorBrush(color),width) { LineJoin=PenLineJoin.Round,
                    StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round };
                pen.Freeze(); return pen;
            }
            internal Gem(MoodStarWindow window) { this.window=window; }
            internal void Pose(double r,double flash,double alpha)
            {
                double spin=-(window.Age+window.FlashAge)*(window.IsDim?50:85)%360;
                if(radius==r && phase==flash && opacity==alpha && angle==spin) return;
                radius=r; phase=flash; opacity=alpha; angle=spin; InvalidateVisual();
            }
            internal bool Hits(Point local)
            {
                double visibleRadius=radius*FormationScale();
                if(visibleRadius<=0) return false;
                var p=new Point((local.X-ActualWidth/2)*10/visibleRadius,(local.Y-ActualHeight/2)*10/visibleRadius);
                p=new RotateTransform(-angle).Transform(p);
                return star.FillContains(p) || star.StrokeContains(goldEdge,p);
            }
            const double FormSeconds=1.12;
            double FormationScale()
            {
                if(!window.IsDim) return 1;
                double u=Math.Min(1,(window.Age+window.FlashAge*2)/FormSeconds);
                return u*u*(3-2*u)+.10*Math.Sin(Math.PI*u)*u;
            }
            void DrawGatheringLight(DrawingContext dc,double u)
            {
                dc.PushOpacity(Math.Sin(Math.PI*u));
                for(int i=0;i<7;i++){
                    double a=i*2.39996-2.7*u,r=(1-u)*(12+i%4);
                    dc.PushTransform(new TranslateTransform(r*Math.Cos(a),r*Math.Sin(a)*.77));
                    double k=.7+Math.Sin(Math.PI*u)*(1.1+.3*(i%3));
                    dc.PushTransform(new ScaleTransform(k,k));
                    dc.DrawGeometry(i%2==0?Brushes.Lavender:Brushes.Thistle,null,twinkle);dc.Pop();dc.Pop();
                }
                dc.Pop();
            }
            void DrawBurst(DrawingContext dc)
            {
                double u=1-(1-phase)*(1-phase);
                dc.PushOpacity(1-phase);
                double ring=9+20*u;
                dc.DrawEllipse(null,window.IsDim?lavender:spark,new Point(),ring,ring);
                dc.DrawEllipse(null,pearl,new Point(),ring*.82,ring*.82);
                for(int i=0;i<10;i++)
                {
                    double a=i*Math.PI/5-.42;
                    var ray=new Vector(Math.Cos(a),Math.Sin(a));
                    double reach=(i%2==0?12+19*u:10+12*u);
                    dc.DrawLine(i%2==0?spark:pearl,(Point)(ray*(reach-3)),(Point)(ray*reach));
                    if(i%2!=0) continue;
                    var tip=ray*reach;
                    dc.PushTransform(new TranslateTransform(tip.X,tip.Y));
                    double size=1.2+1.7*Math.Sin(Math.PI*phase);
                    dc.PushTransform(new ScaleTransform(size,size));
                    dc.DrawGeometry(Brushes.Cornsilk,null,twinkle);
                    dc.Pop(); dc.Pop();
                }
                dc.Pop();
            }
            protected override void OnRender(DrawingContext dc)
            {
                bool flash=window.Flashing,dim=window.IsDim && !flash;
                dc.PushTransform(new TranslateTransform(ActualWidth/2,ActualHeight/2));
                dc.PushTransform(new ScaleTransform(radius*.1,radius*.1));
                dc.PushOpacity(flash?Math.Min(1,(1-phase)/(window.IsDim?.40:.57)):opacity);
                double pulse=.5+.5*Math.Sin(window.Age*3.8);
                if(dim && window.Age<FormSeconds) DrawGatheringLight(dc,window.Age/FormSeconds);
                double form=FormationScale();
                dc.PushTransform(new ScaleTransform(form,form));
                double halo=15.3+1.8*pulse+(flash?11*Math.Sin(phase*Math.PI):0);
                dc.DrawEllipse(dim?lunarHalo:gildedHalo,null,new Point(),halo,halo);
                if(flash) DrawBurst(dc);
                dc.PushTransform(new RotateTransform(angle));
                if(flash)
                {
                    double rise=Math.Sin(Math.Min(1,phase/.26)*Math.PI*.5);
                    double size=(1+.48*rise)*(1-.85*Math.Max(0,(phase-.52)/.48));
                    dc.PushTransform(new ScaleTransform(size,size));
                }
                dc.DrawGeometry(flash && phase<.24?Brushes.FloralWhite:dim?dusk:gold,flash?pearl:dim?dimEdge:goldEdge,star);
                dc.DrawGeometry(dim?dimFacet:lightFacet,null,facet);
                dc.DrawGeometry(dim?Brushes.Thistle:Brushes.White,null,glint);
                dc.PushTransform(new TranslateTransform(10.6,-5.7));
                dc.PushTransform(new ScaleTransform(1.2+pulse,1.5+1.5*pulse));
                dc.DrawGeometry(dim?Brushes.Lavender:Brushes.Cornsilk,null,twinkle);
                dc.Pop(); dc.Pop();
                if(flash) dc.Pop();
                dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
            }
        }
    }
}
