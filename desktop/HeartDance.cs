using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        internal bool DanceInAir;
        void PoseHeartDance(double t)
        {
            // The star winds back, makes two accelerating sweeps and coasts into place.
            // Angles stay unwrapped so the two revolutions survive interpolation.
            double wind=Smooth(t/.65),rise=Smooth((t-.81)/.62),cross=Smooth((t-1.77)/.68);
            double settle=Smooth((t-2.66)/.84),home=Smooth((t-4.37)/.93);
            double arc=Math.Sin(Math.PI*cross),returnArc=Math.Sin(Math.PI*home);
            double catchBeat=Gesture(t,2.19,2.47,2.50,2.86);
            double clearance=168*Gesture(t,.65,1.27,1.70,2.16)-125*(settle-home);
            Staff(289*wind-221*rise-1193*cross-52*settle+1177*home-46*catchBeat+clearance,
                147*wind-453*rise+146*cross-267*arc+10*settle+150*home+72*returnArc+32*catchBeat,
                -108*wind+442*rise+356*cross+12*settle+18*home+14*catchBeat);
        }
    }

    sealed class HeartDanceLight : FrameworkElement
    {
        struct TracePoint { internal Point Tip; internal double T; }
        readonly List<TracePoint> trail=new List<TracePoint>(20);
        const string leftArc="M 0,-116 C -29,-160 -65,-180 -103,-177 C -158,-174 -187,-133 -187,-79 C -188,8 -114,93 0,173";
        static readonly Geometry fullHeart=Geometry.Parse(leftArc+" C 114,93 188,8 187,-79 C 187,-133 158,-174 103,-177 C 65,-180 29,-160 0,-116 Z");
        static readonly Point[] half=HeartOutline();
        static readonly RadialGradientBrush glass=new RadialGradientBrush(new GradientStopCollection {
            new GradientStop(Color.FromArgb(8,188,146,255),0),new GradientStop(Color.FromArgb(25,178,117,255),.43),
            new GradientStop(Color.FromArgb(67,174,105,255),.78),new GradientStop(Color.FromArgb(88,234,157,251),1) }){
            Center=new Point(.49,.39),GradientOrigin=new Point(.49,.39),RadiusX=.66,RadiusY=.70};
        static readonly LinearGradientBrush sheen=new LinearGradientBrush(new GradientStopCollection {
            new GradientStop(Colors.Transparent,.19),new GradientStop(Color.FromArgb(23,255,181,249),.37),
            new GradientStop(Colors.Transparent,.52),new GradientStop(Color.FromArgb(17,158,153,255),.83),
            new GradientStop(Color.FromArgb(29,235,161,255),1) },new Point(.05,0),new Point(.87,1));
        static readonly LinearGradientBrush pearl=new LinearGradientBrush(new GradientStopCollection {
            new GradientStop(Color.FromRgb(255,254,255),0),new GradientStop(Color.FromRgb(255,226,250),.31),
            new GradientStop(Color.FromRgb(255,251,255),.55),new GradientStop(Color.FromRgb(255,217,244),.77),
            new GradientStop(Color.FromRgb(255,246,255),1) },new Point(.16,0),new Point(.86,1));
        static readonly Pen crest=new Pen(new LinearGradientBrush(new GradientStopCollection {
            new GradientStop(Color.FromArgb(0,255,240,255),0),new GradientStop(Color.FromArgb(173,255,247,255),.17),
            new GradientStop(Color.FromArgb(18,255,221,253),.39),new GradientStop(Color.FromArgb(108,255,246,255),.72),
            new GradientStop(Color.FromArgb(0,255,233,252),1) },new Point(-187,-122),new Point(138,162)){
            MappingMode=BrushMappingMode.Absolute},5.1){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        static readonly RadialGradientBrush glintGlow=new RadialGradientBrush(new GradientStopCollection {
            new GradientStop(Color.FromArgb(206,255,227,252),0),new GradientStop(Color.FromArgb(103,255,165,237),.18),
            new GradientStop(Color.FromArgb(34,238,109,226),.50),new GradientStop(Color.FromArgb(0,221,95,239),1) });
        readonly Pen[] rim=new Pen[12];
        bool playing;
        double time,scale,range;
        Point center;

        internal HeartDanceLight() { IsHitTestVisible=false; }
        static Point[] HeartOutline()
        {
            var path=PathGeometry.CreateFromGeometry(Geometry.Parse(leftArc));
            var points=new Point[101];
            for(int i=0;i<points.Length;i++)
            {
                Point tangent;
                path.GetPointAtFractionLength(i/(double)(points.Length-1),out points[i],out tangent);
            }
            return points;
        }
        internal void Update(WandWindow window,QueenRig rig,double t,double petScale,double effectRange,Point body)
        {
            Sample(window.Center,window.Angle,new Rect(window.Left,window.Top,window.Width,window.Height),
                rig,t,petScale,effectRange,body);
        }
        internal void Sample(Point staff,double angle,Rect surface,QueenRig rig,double t,double petScale,double effectRange,Point body)
        {
            if(rig.Clip!="HeartDance" || effectRange<=0)
            {
                if(playing) { playing=false;trail.Clear();InvalidateVisual(); }
                return;
            }
            if(t<time) trail.Clear();
            if(range!=effectRange) SetRim(effectRange);
            playing=true; time=t;scale=petScale;range=effectRange;
            var tip=staff+new Vector(Math.Sin(angle),-Math.Cos(angle))*
                (rig.Wand.Height*.47*rig.WandScale*rig.RootScale.X*scale);
            while(trail.Count>0 && trail[0].T<t-.135) trail.RemoveAt(0);
            trail.Add(new TracePoint {Tip=new Point((tip.X-body.X)/scale,(tip.Y-body.Y)/scale),T=t});
            center=(Point)(body-surface.Location);
            if(Width!=surface.Width) Width=surface.Width;
            if(Height!=surface.Height) Height=surface.Height;
            InvalidateVisual();
        }
        static double Ease(double t)
        {
            t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);
        }
        static SolidColorBrush Tint(double alpha,byte r,byte g,byte b)
        {
            return new SolidColorBrush(Color.FromArgb((byte)Math.Round(255*Math.Max(0,Math.Min(1,alpha))),r,g,b));
        }
        static Pen Stroke(Brush color,double width)
        {
            return new Pen(color,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        }
        void SetRim(double extent)
        {
            // Approximate a soft bloom with concentric translucent strokes. The bright
            // inner edge stays legible at pet size; only the diffusion follows the range setting.
            for(int i=0;i<10;i++)
            {
                double u=i/9.0;
                rim[i]=Stroke(Tint(.014+.23*u*u*u,(byte)(230+25*u),(byte)(99+84*u),242),
                    5+29*(1-u)*extent);
            }
            rim[10]=Stroke(Tint(.91,255,203,248),4.7);
            rim[11]=Stroke(pearl,2.55);
            foreach(var pen in rim) pen.Freeze();
        }
        internal static void Star(DrawingContext dc,Point p,double r)
        {
            dc.PushTransform(new TranslateTransform(p.X,p.Y));dc.PushTransform(new ScaleTransform(r,r));
            dc.DrawEllipse(glintGlow,null,new Point(),1.55,1.55);
            dc.DrawEllipse(glintGlow,null,new Point(),1.65,.095);
            dc.DrawEllipse(glintGlow,null,new Point(),.085,1.85);
            dc.DrawGeometry(Tint(.28,255,121,223),null,starHalo);
            dc.DrawGeometry(Tint(.97,255,244,255),null,star);
            dc.Pop();dc.Pop();
        }
        void Twinkle(DrawingContext dc,Point at,double start,double duration,double radius,double tilt)
        {
            double u=(time-start)/duration;
            if(u<=0 || u>=1) return;
            double k=Ease(u/.28)*(1-Ease((u-.28)/.72));
            dc.PushOpacity(k);
            dc.PushTransform(new RotateTransform(tilt,at.X,at.Y));
            Star(dc,at,radius*(.35+.65*k)*Math.Sqrt(range));
            dc.Pop();dc.Pop();
        }
        static readonly Geometry star=Geometry.Parse("M 0,-1.16 Q .025,-.055 .92,0 Q .025,.055 0,1.16 Q -.025,.055 -.92,0 Q -.025,-.055 0,-1.16 Z");
        static readonly Geometry starHalo=Geometry.Parse("M 0,-1.45 Q .12,-.11 1.12,0 Q .12,.11 0,1.45 Q -.12,.11 -1.12,0 Q -.12,-.11 0,-1.45 Z");
        protected override void OnRender(DrawingContext dc)
        {
            if(!playing) return;
            dc.PushTransform(new TranslateTransform(center.X,center.Y));
            dc.PushTransform(new ScaleTransform(scale,scale));
            double sweep=Ease((time-.67)/.32)*(1-Ease((time-2.52)/.29));
            if(sweep>0) for(int i=1;i<trail.Count;i++)
            {
                double k=Ease(1-(time-trail[i-1].T)/.135)*sweep;
                dc.DrawLine(Stroke(Tint(.32*k,234,138,243),(.8+3*k)*range),trail[i-1].Tip,trail[i].Tip);
                dc.DrawLine(Stroke(Tint(.88*k,255,235,201),(.4+1.05*k)*range),trail[i-1].Tip,trail[i].Tip);
            }
            double catchFlash=Ease((time-2.40)/.09)*(1-Ease((time-2.49)/.22));
            if(catchFlash>0 && trail.Count>0) Star(dc,trail[trail.Count-1].Tip,8.5*catchFlash*range);
            DrawHeart(dc,2.93);
            dc.Pop();dc.Pop();
        }
        internal void DrawCastPose(DrawingContext dc,double age,double extent)
        {
            if(range!=extent) { SetRim(extent);range=extent; }
            time=2.83+age-.17;
            DrawHeart(dc);
        }
        void DrawHeart(DrawingContext dc,double begin=2.83)
        {
            double draw=Ease((time-begin)/.63),fade=1-Ease((time-4.41)/.55);
            if(draw>0 && fade>0)
            {
                dc.PushOpacity(fade);
                double bloom=Ease((time-3.34)/.12)*(1-Ease((time-3.46)/.45));
                double size=1+.012*bloom;
                dc.PushTransform(new ScaleTransform(size,size));
                double index=draw*(half.Length-1);
                int end=(int)index;
                var tip=half[end]+(half[Math.Min(end+1,half.Length-1)]-half[end])*(index-end);
                Geometry path=fullHeart;
                if(draw<1)
                {
                    var partial=new StreamGeometry();
                    using(var g=partial.Open())
                    {
                        g.BeginFigure(tip,false,false);
                        for(int i=end;i>=0;i--)g.LineTo(half[i],true,true);
                        for(int i=1;i<=end;i++)g.LineTo(new Point(-half[i].X,half[i].Y),true,true);
                        g.LineTo(new Point(-tip.X,tip.Y),true,true);
                    }
                    path=partial;
                }
                dc.PushOpacity(Ease((draw-.53)/.47));
                dc.DrawGeometry(glass,null,fullHeart);
                dc.PushOpacity(.58+.42*bloom);dc.DrawGeometry(sheen,null,fullHeart);dc.Pop();
                dc.Pop();
                foreach(var pen in rim) dc.DrawGeometry(null,pen,path);
                dc.DrawGeometry(null,crest,path);
                if(draw<1) { Star(dc,tip,5.3*range);Star(dc,new Point(-tip.X,tip.Y),5.3*range); }
                if(draw>=1 && bloom>0) Star(dc,half[half.Length-1],7.2*bloom*Math.Sqrt(range));
                var rightRim=new Point(-half[76].X,half[76].Y);
                Twinkle(dc,new Point(-49,-195),2.97,.77,5,-7);
                Twinkle(dc,new Point(-10,-145),3.16,.69,7,6);
                Twinkle(dc,rightRim,3.27,.82,10,17);
                Twinkle(dc,new Point(-108,145),3.45,1.00,13,-3);
                Twinkle(dc,new Point(127,118),3.75,.82,7,6);
                Twinkle(dc,new Point(201,16),3.86,.69,4.5,-10);
                dc.Pop();dc.Pop();
            }
        }
    }
}
