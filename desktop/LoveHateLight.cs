using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MagicGirlLove
{
    // Unlike the draggable wand, every pixel in this window passes mouse input through.
    sealed class CastLightWindow : Window
    {
        internal readonly LoveHateLight Light;
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd,int index,int value);
        internal CastLightWindow(Window pet,FrameworkElement effect=null)
        {
            Owner=pet;Topmost=pet.Topmost;ShowActivated=false;Focusable=false;ShowInTaskbar=false;
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
            Background=Brushes.Transparent;WindowStartupLocation=WindowStartupLocation.Manual;
            Title="憎恶女王 · 爱与憎之名";Content=effect??(Light=new LoveHateLight());
            SourceInitialized+=delegate {
                var hwnd=new WindowInteropHelper(this).Handle;
                SetWindowLong(hwnd,-20,GetWindowLong(hwnd,-20)|0x20|0x08000000);
            };
        }
        internal void Place(Rect screen)
        {
            SetBounds(screen);
            if(!IsVisible) Show();
        }
        internal void SetBounds(Rect screen)
        {
            if(Left!=screen.Left) Left=screen.Left;
            if(Top!=screen.Top) Top=screen.Top;
            if(Width!=screen.Width) Width=screen.Width;
            if(Height!=screen.Height) Height=screen.Height;
            if(Topmost!=Owner.Topmost) Topmost=Owner.Topmost;
        }
    }

    sealed partial class LoveHateLight : FrameworkElement
    {
        readonly BitmapSource[] parts=new BitmapSource[18];
        readonly ImageBrush[] ink=new ImageBrush[18];
        static readonly Geometry sparkle=Geometry.Parse("M 0,-1 Q .075,-.11 .76,0 Q .075,.10 0,1 Q -.075,.11 -.76,0 Q -.075,-.11 0,-1 Z");
        readonly HeartDanceLight poseHeart=new HeartDanceLight();
        static readonly Brush pink=ColorBrush(255,255,99,196),pearl=ColorBrush(255,255,248,254);
        static readonly Brush blue=ColorBrush(255,158,255,255),lilac=ColorBrush(255,234,191,255);
        static readonly RadialGradientBrush roseGlow=Glow(Color.FromArgb(165,255,102,199));
        static readonly RadialGradientBrush aquaGlow=Glow(Color.FromArgb(240,100,250,255));
        static readonly GradientStopCollection sheen=new GradientStopCollection{
            new GradientStop(Colors.Transparent,0),new GradientStop(Color.FromArgb(58,238,170,255),.28),
            new GradientStop(Color.FromArgb(218,255,249,226),.5),new GradientStop(Color.FromArgb(92,247,196,255),.66),
            new GradientStop(Colors.Transparent,1)};
        static readonly Geometry flare=Geometry.Parse("M -41,1 Q -23,-8 -55,-42 Q -28,-34 -16,-27 Q -30,-59 -17,-95 Q -7,-49 1,-44 Q 12,-74 30,-89 Q 11,-46 17,-36 Q 49,-63 79,-65 Q 41,-44 36,-30 Q 91,-44 139,-40 L 62,-17 167,-10 73,0 147,16 56,14 110,48 Q 57,39 32,29 Q 48,56 59,72 Q 22,49 12,44 Q 8,81 -7,97 Q -9,59 -19,39 Q -40,55 -51,57 Q -25,25 -31,17 Z");
        static readonly RadialGradientBrush flareFill=new RadialGradientBrush(new GradientStopCollection{
            new GradientStop(Colors.White,0),new GradientStop(Color.FromArgb(255,255,244,255),.24),
            new GradientStop(Color.FromArgb(236,255,155,232),.52),new GradientStop(Color.FromArgb(40,249,94,196),1)}) {
            Center=new Point(.30,.50),GradientOrigin=new Point(.27,.50),RadiusX=.75,RadiusY=.64};
        static readonly LinearGradientBrush lightCore=new LinearGradientBrush(new GradientStopCollection {
            new GradientStop(Colors.Transparent,0),new GradientStop(Color.FromArgb(186,255,168,231),.18),
            new GradientStop(Colors.White,.43),new GradientStop(Colors.White,.63),
            new GradientStop(Color.FromArgb(220,255,157,237),.83),new GradientStop(Colors.Transparent,1)},90);
        static readonly LinearGradientBrush beamAura=new LinearGradientBrush(new GradientStopCollection {
            new GradientStop(Colors.Transparent,0),new GradientStop(Color.FromArgb(25,244,79,192),.18),
            new GradientStop(Color.FromArgb(165,255,110,216),.37),new GradientStop(Color.FromArgb(215,255,161,234),.50),
            new GradientStop(Color.FromArgb(154,255,111,218),.63),new GradientStop(Color.FromArgb(22,237,78,197),.84),
            new GradientStop(Colors.Transparent,1)},90);
        static SolidColorBrush ColorBrush(byte a,byte r,byte g,byte b)
        { var brush=new SolidColorBrush(Color.FromArgb(a,r,g,b));brush.Freeze();return brush; }
        static RadialGradientBrush Glow(Color color)
        {
            var brush=new RadialGradientBrush(new GradientStopCollection{new GradientStop(color,0),
                new GradientStop(Color.FromArgb((byte)(color.A*.50),color.R,color.G,color.B),.39),
                new GradientStop(Color.FromArgb(0,color.R,color.G,color.B),1)});
            brush.Freeze();return brush;
        }
        Point anchor;
        LoveHateCast cast;
        double time,size,extent,angle;
        bool aimed;
        int direction;
        internal LoveHateLight()
        {
            IsHitTestVisible=false;
            var atlas=QueenRig.LoadImage("love-hate-seals.png");int tile=atlas.PixelWidth/6;
            for(int i=0;i<parts.Length;i++)
            {
                parts[i]=new CroppedBitmap(atlas,new Int32Rect(i%6*tile,i/6*tile,tile,tile));
                parts[i].Freeze();
                ink[i]=new ImageBrush(parts[i]){Stretch=Stretch.Fill};ink[i].Freeze();
            }
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        }
        internal void Sample(LoveHateCast sequence,double t,Point origin,int facing,double scale,double range)
        {
            aimed=false;angle=0;
            rhythmRig=null;cast=sequence;time=t;anchor=origin;direction=facing;size=scale;extent=range;
            InvalidateVisual();
        }
        internal void SampleAimed(LoveHateCast sequence,double t,Point origin,double degrees,double scale)
        {
            Sample(sequence,t,origin,1,scale,1);
            aimed=true;angle=degrees;
        }
        double EdgeAlong(double x,double y)
        {
            double horizontal=x>0?(ActualWidth-anchor.X)/x:x<0?-anchor.X/x:double.PositiveInfinity;
            double vertical=y>0?(ActualHeight-anchor.Y)/y:y<0?-anchor.Y/y:double.PositiveInfinity;
            return Math.Min(horizontal,vertical)/size;
        }
        static double Ease(double t)
        { t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t); }
        static double Frac(double x) { return x-Math.Floor(x); }
        static double WingBeat(double u)
        {
            double anticipation=Ease(u/.16)-Ease((u-.16)/.16);
            double push=Ease((u-.16)/.21)-Ease((u-.38)/.24);
            double settle=Ease((u-.55)/.12)-Ease((u-.68)/.27);
            return -.048*anticipation+.092*push-.028*settle;
        }
        // Paint the travelling highlight through the alpha of the actual engraved artwork.
        void Sweep(DrawingContext dc,int part,Rect bounds,double phase)
        {
            double y=1.65-2.3*Frac(phase);
            var brush=new LinearGradientBrush(sheen,new Point(.40,y+.17),new Point(.60,y-.17));
            dc.PushOpacityMask(ink[part]);dc.DrawRectangle(brush,null,bounds);dc.Pop();
        }
        void Image(DrawingContext dc,int part,double x,double y,double w,double h)
        { dc.DrawImage(parts[part],new Rect(x-w/2,y-h/2,w,h)); }
        void Wheel(DrawingContext dc,int part,double diameter,double degrees)
        {
            dc.PushTransform(new RotateTransform(degrees));Image(dc,part,0,0,diameter,diameter);dc.Pop();
        }
        static void Star(DrawingContext dc,double x,double y,double radius,Brush color)
        {
            dc.PushTransform(new TranslateTransform(x,y));dc.PushTransform(new ScaleTransform(radius,radius));
            dc.DrawGeometry(color,null,sparkle);dc.Pop();dc.Pop();
        }
        void Seal(DrawingContext dc,int level,double x,double radius,double progress,double charge)
        {
            if(progress<=0) return;
            double pulse=Math.Sin(time*Math.PI*2/LoveHateCast.Cycle);
            double turn=360*Frac(time/(5*LoveHateCast.Cycle));
            double grow=.69+.31*progress;
            double beat=Frac(2*time/LoveHateCast.Cycle);
            if(level==3) grow*=1+charge*WingBeat(beat);
            dc.PushOpacity(progress);
            dc.PushTransform(new TranslateTransform(x,0));
            dc.PushTransform(new ScaleTransform(grow*radius/100,grow*radius/100));
            if(level==3)
            {
                double crest=Ease(beat/.37)*(1-Ease((beat-.40)/.43));
                dc.PushOpacity(.25+.42*crest);
                dc.DrawEllipse(roseGlow,null,new Point(),66,111);dc.Pop();
                Image(dc,10,0,2,130,196);Image(dc,11,0,-4,118,204);
                Image(dc,12,0,0,111,202);Image(dc,13,0,10,48,80);
                dc.PushTransform(new TranslateTransform(0,10));dc.PushTransform(new ScaleTransform(.58,1));
                Wheel(dc,14,75,-turn);dc.Pop();dc.Pop();
                Sweep(dc,10,new Rect(-65,-96,130,196),beat);
                Sweep(dc,11,new Rect(-59,-106,118,204),beat+.035);
                Sweep(dc,12,new Rect(-55.5,-101,111,202),beat+.08);
                Star(dc,0,-81,4+5*crest,pearl);
            }
            else
            {
                dc.PushTransform(new ScaleTransform(level==1?.53:.57,1));
                if(level==1)
                {
                    dc.DrawEllipse(roseGlow,null,new Point(),119+2*pulse,119+2*pulse);
                    Wheel(dc,3,249,0);Wheel(dc,0,194,turn);Wheel(dc,1,158,-turn);
                    Wheel(dc,4,181,-turn);dc.DrawEllipse(aquaGlow,null,new Point(),62,62);
                    Image(dc,15,0,0,137,137);
                    Image(dc,2,0,0,98+3*pulse,98+3*pulse);Image(dc,5,0,0,153,153);
                    dc.DrawEllipse(null,new Pen(blue,2.6),new Point(),36,36);
                }
                else
                {
                    Wheel(dc,6,202,turn);Wheel(dc,7,174,-turn);
                    Wheel(dc,8,105,turn);Wheel(dc,9,76,-turn);
                    if(charge>0)
                    {
                        dc.PushOpacity(charge);
                        // Keep the engraved highlights on the revolving outer ornaments.
                        dc.PushTransform(new RotateTransform(turn));
                        Sweep(dc,6,new Rect(-101,-101,202,202),beat+.18);
                        for(int i=0;i<4;i++)
                        {
                            double glint=Math.Max(0,Math.Cos(2*Math.PI*(time/LoveHateCast.Cycle-i*.25)));
                            double gx=i==0 || i==3?-66:66,gy=i<2?-67:67;
                            dc.PushOpacity(glint*glint);
                            dc.DrawEllipse(roseGlow,null,new Point(gx,gy),21,18);
                            Star(dc,gx,gy,3+5*glint,pearl);dc.Pop();
                        }
                        dc.Pop();dc.Pop();
                    }
                }
                dc.Pop();
            }
            dc.Pop();dc.Pop();dc.Pop();
        }
        void DrawWind(DrawingContext dc,double strength,double spacing)
        {
            for(int i=0;i<14;i++)
            {
                double u=Frac(time/LoveHateCast.Cycle+i*.618),theta=(i*.39+u)*Math.PI*2;
                double x=(-65+193*u)*spacing,y=Math.Sin(theta)*(24+22*(1-u))+Math.Cos(i*2.4)*22;
                dc.PushOpacity((.24+.52*strength)*Math.Sin(Math.PI*u));
                Star(dc,x,y,1.1+1.6*u,i%3==0?blue:pearl);dc.Pop();
            }
        }
        void Beam(DrawingContext dc,double x,double edge,double shot,double hold,double fadeSeconds,double flareWidth=1)
        {
            double release=shot-hold;
            double reach=Ease(shot/.14),fade=1-Ease(release/fadeSeconds);
            if(reach==0 || fade==0) return;
            double length=Math.Max(1,(edge-x+5)*reach);
            double power=(.88+.31*Math.Exp(-shot*4))*
                (1-.83*Ease(release/.58));
            double h=(44+17*Math.Max(0,extent-1))*power;
            dc.PushTransform(new TranslateTransform(x,0));dc.PushOpacity(fade);
            var band=new Rect(0,-h*1.63,length,h*3.26);
            dc.DrawRectangle(beamAura,null,new Rect(0,-h*2.90,length,h*5.80));
            dc.PushOpacity(.55);dc.PushOpacityMask(ink[16]);
            dc.DrawRectangle(pink,null,band);dc.Pop();dc.Pop();
            dc.DrawRectangle(lightCore,null,new Rect(0,-h*.78,length,h*1.56));
            for(int j=0;j<8;j++)
            {
                double p=Frac(shot*1.65+j*.136);
                double y=(j%2==0?-1:1)*(h*.75+26*Math.Sin(p*Math.PI)+j*2.3);
                dc.PushOpacity(Math.Sin(p*Math.PI)*.92);
                dc.DrawLine(new Pen(j%2==0?pearl:lilac,1.2+j%3),new Point(p*length,y),
                    new Point(Math.Min(length,p*length+79+j*6),y*.72));
                Star(dc,p*length,y,3+j%4,pearl);dc.Pop();
            }
            dc.PushTransform(new ScaleTransform(flareWidth,1));
            DrawBeamFlare(dc,shot,power);
            dc.Pop();
            dc.Pop();dc.Pop();
        }
        void DrawBeamFlare(DrawingContext dc,double shot,double power)
        {
            dc.DrawEllipse(roseGlow,null,new Point(),132*power,156*power);
            double pulse=Frac(shot*2.2);
            dc.PushOpacity((1-pulse)*.68);
            dc.DrawEllipse(null,new Pen(lilac,2+3*(1-pulse)),new Point(13+25*pulse,0),15+22*pulse,58+75*pulse);dc.Pop();
            double wave=shot*2*Math.PI, swell=Math.Sin(wave*1.65), echo=Math.Sin(wave*2.35-.8);
            dc.PushTransform(new ScaleTransform(power*(1+.16*swell),power*(1-.11*swell+.08*echo)));
            dc.PushTransform(new RotateTransform(8*Math.Sin(wave*1.25)));
            dc.DrawGeometry(flareFill,null,flare);
            dc.Pop();dc.PushOpacity(.70+.12*echo);dc.PushTransform(new RotateTransform(176+21*Math.Sin(wave*1.13-.7)));
            dc.PushTransform(new ScaleTransform(.49,.78));dc.DrawGeometry(flareFill,null,flare);dc.Pop();dc.Pop();dc.Pop();
            dc.Pop();
            dc.PushTransform(new RotateTransform(shot*104));
            Star(dc,0,0,(58+13*echo)*power,lilac);dc.Pop();
            dc.PushOpacityMask(ink[17]);dc.DrawEllipse(lightCore,null,new Point(),(25+5*swell)*power,(81+12*echo)*power);dc.Pop();
            dc.PushTransform(new RotateTransform(-shot*127+12));
            Star(dc,0,0,(52+11*swell)*power,pearl);dc.Pop();
        }
        // The front seal takes the load first. The rings rebound once and
        // remain braced on the same firing axis for the sustained beam.
        static double SealTravel(int level,double age)
        {
            double t=age-LoveHateCast.BeamStart-(3-level)*.055;
            double impulse=Ease(t/.11)*(1-Ease((t-.14)/.34));
            double rebound=Ease((t-.23)/.20)*(1-Ease((t-.48)/.32));
            double brace=Ease(t/.24)*(1-Ease((age-LoveHateCast.BeamRelease)/.52));
            return (3+3*level*level)*(-impulse+.19*rebound-.17*brace);
        }
        protected override void OnRender(DrawingContext dc)
        {
            if(rhythmRig!=null) { DrawRhythm(dc);return; }
            if(extent<=0 || size<=0) return;
            if(cast==null){DrawSerpentRay(dc);return;}
            double radians=angle*Math.PI/180,x=Math.Cos(radians)*direction,y=Math.Sin(radians)*direction;
            double edge=EdgeAlong(x,y);
            if(edge<=0) return;
            double spread=Math.Min(1,edge/555);
            double a=cast.Rise(CastStage.ChargeOne,time,.6),b=cast.Rise(CastStage.ChargeTwo,time,.68);
            double c=cast.Rise(CastStage.ChargeThree,time,.74);
            double age=cast.Age(time),ending=cast.Stage==CastStage.Fire?1-Ease((age-LoveHateCast.BeamRelease)/(LoveHateCast.BeamEnd-LoveHateCast.BeamRelease)):1;
            dc.PushTransform(new TranslateTransform(anchor.X,anchor.Y));
            if(aimed) dc.PushTransform(new RotateTransform(angle));
            dc.PushTransform(new ScaleTransform(direction*size,size));
            if(cast.Stage==CastStage.Fire && age>LoveHateCast.BeamStart && age<LoveHateCast.BeamEnd)
            {
                double shot=age-LoveHateCast.BeamStart;
                double burst=Ease(shot/.11)*(.25+.75*Math.Exp(-shot*1.7))*ending;
                // The discharge lights the whole horizontal band; the white core
                // travels forward from the winged seal to the far screen edge.
                dc.PushOpacity(.36*burst);
                double back=aimed?Math.Max(0,EdgeAlong(-x,-y)):ActualWidth/size-edge;
                dc.DrawRectangle(beamAura,null,new Rect(-back,-74,edge+back,148));
                dc.Pop();
            }
            dc.PushOpacity(ending*Ease(time/.32));
            DrawWind(dc,(a+b+c)/3,spread);
            if(cast.Stage==CastStage.HeartPose) poseHeart.DrawCastPose(dc,age*2.58/LoveHateCast.PoseDuration,extent);
            bool firing=cast.Stage==CastStage.Fire;
            double gather=cast.Rise(CastStage.HeartPose,time,.70);
            Seal(dc,1,(136-22*gather+(firing?SealTravel(1,age):0))*spread,93,a,c);
            Seal(dc,2,(254-37*gather+(firing?SealTravel(2,age):0))*spread,134,b,c);
            double front=(407-57*gather+(firing?SealTravel(3,age):0))*spread;
            Seal(dc,3,front,173*(1+.14*gather),c,c);dc.Pop();
            if(firing) Beam(dc,front,edge,age-LoveHateCast.BeamStart,
                LoveHateCast.BeamRelease-LoveHateCast.BeamStart,LoveHateCast.BeamEnd-LoveHateCast.BeamRelease);
            dc.Pop();dc.Pop();
            if(aimed) dc.Pop();
        }
    }
}
