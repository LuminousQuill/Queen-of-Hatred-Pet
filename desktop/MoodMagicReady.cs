using System;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        internal const string MoodMagicReadyClip="MoodMagicReady";
        internal const double MoodMagicReadySeconds=4;
        internal bool IsMoodMagicReady { get { return Clip==MoodMagicReadyClip; } }

        void PoseMoodMagicReady(double t)
        {
            if(Mood==MoodGrade.Poor)
            {
                PoseLowSpirits(t,0);
                return;
            }

            double phase=Tau*(t+hoverOffset)/MoodMagicReadySeconds;
            double sway=Math.Sin(phase),trail=Math.Sin(phase-.52);
            if(MoodActionInAir) HoverPose(phase,1);
            else
            {
                Shift(8*sway,11+4*Math.Sin(phase*2));
                Plant(true,0,0);
                Plant(false,0,0);
                Staff(5*trail,2*Math.Cos(phase),2.2*trail);
            }
            Turn(Spine,3.1*sway);
            Turn(Chest,2.4*sway);
            Turn(Head,-2.8*trail);
            Turn(Arm,-3.2*trail);
            Turn(Elbow,5.6+2.8*sway);
            Turn(FarArm,4.2*trail);
            Turn(Head+"/HairFar",3.0*trail);
            Turn(Head+"/HairNear",-2.0*trail);
            Turn(Hip+"/Skirt",2.4*trail);
        }

        internal Point MoodMagicCircleCenter
        {
            get
            {
                Point near=Joint(NearLeg+"/ShinNear/FootNear").At;
                Point far=Joint(FarLeg+"/ShinFar/FootFar").At;
                double x=Root.X+(near.X+far.X)*.5*RootScale.X;
                // Measured from the ankle pivot to the painted sole: the tilted
                // hovering shoe projects slightly farther down than a planted shoe.
                double soleOffset=MoodActionInAir?12:10;
                double y=Root.Y+Math.Max(near.Y,far.Y)*RootScale.Y+soleOffset;
                return new Point(x,y);
            }
        }
    }

    sealed partial class QueenFace
    {
        internal void MoodMagicReady(bool low)
        {
            PoseFace(1,1,1,low?FaceMood.Wistful:FaceMood.Cheer);
        }
    }

    sealed partial class QueenArt
    {
        static readonly Geometry readyGlyphs=BuildReadyGlyphs();
        static readonly Geometry readyEmblem=BuildReadyEmblem();
        static readonly Pen readyOuter=ReadyPen(Color.FromArgb(196,234,119,170),2.45);
        static readonly Pen readyFine=ReadyPen(Color.FromArgb(224,255,216,237),.90);
        static readonly Pen readyWhite=ReadyPen(Color.FromRgb(255,250,254),1.20);
        static readonly Pen readyRuneEdge=ReadyPen(Color.FromArgb(190,206,88,145),1.30);
        static readonly Pen readyRuneLight=ReadyPen(Color.FromRgb(255,240,249),.72);
        static readonly Pen readyGlint=ReadyPen(Color.FromRgb(255,245,252),.75);
        static readonly Brush readyGlow=ReadyGlow();
        static readonly Brush readyMoteHalo=ReadyBrush(Color.FromArgb(62,242,112,177));
        static readonly Brush readyMotePink=ReadyBrush(Color.FromRgb(236,128,185));
        static readonly Brush readyMoteCore=ReadyBrush(Color.FromRgb(255,252,255));

        void DrawMoodMagicCircle(DrawingContext dc)
        {
            double t=Rig.DrawingTime;
            double visibility=ReadyEase(t/.45)*(1-ReadyEase((t-3.35)/.65));
            if(visibility<=0 || EffectRange<=0) return;
            Point center=Rig.MoodMagicCircleCenter+new Vector(LeftGutter,-lift);
            double grow=.89+.11*ReadyEase(t/.43);
            double radius=105*grow,depth=radius*.184;
            dc.PushTransform(new TranslateTransform(center.X,center.Y));
            dc.PushOpacity(visibility*Math.Min(1,.94*EffectRange));
            dc.DrawEllipse(readyGlow,null,new Point(),radius+4,depth+2);
            dc.DrawEllipse(null,readyOuter,new Point(),radius,depth);
            dc.DrawEllipse(null,readyWhite,new Point(),radius,depth);
            dc.DrawEllipse(null,readyOuter,new Point(),radius*.78,depth*.78);
            dc.DrawEllipse(null,readyWhite,new Point(),radius*.78,depth*.78);
            dc.DrawEllipse(null,readyFine,new Point(),radius*.61,depth*.61);
            var runes=ProjectedReadyInk(readyGlyphs,.21+2.0*t,grow);
            dc.DrawGeometry(null,readyRuneEdge,runes);
            dc.DrawGeometry(null,readyRuneLight,runes);
            var emblem=ProjectedReadyInk(readyEmblem,-.11-1.46*t,grow);
            dc.DrawGeometry(null,readyOuter,emblem);
            dc.DrawGeometry(null,readyWhite,emblem);
            dc.Pop();
            DrawMoodMagicMotes(dc,t,radius,depth,visibility);
            dc.Pop();
        }

        void DrawMoodMagicMotes(DrawingContext dc,double t,double radius,double depth,double visibility)
        {
            const double goldenAngle=2.399963229728653;
            double scale=.78+.30*EffectRange;
            dc.PushOpacity(visibility*Math.Min(1,EffectRange*.62));
            for(int i=0;i<7;i++)
            {
                // Let the outer lights pass the rotating runes and keep the
                // softer inner lights on a slower, opposite orbit.
                double orbit=i<4?.96:.72;
                double speed=i<4?2.8:-1.9;
                double angle=i*goldenAngle+speed*t;
                double pulse=.74+.26*Math.Sin(t*7.2+i*1.3);
                double size=scale*(.95+.52*pulse)*(i<4?1:.78);
                Point p=ReadyOrbit(radius,depth,orbit,angle);
                Point trail=ReadyOrbit(radius,depth,orbit,angle-speed*.052);
                Point tail=ReadyOrbit(radius,depth,orbit,angle-speed*.100);
                dc.DrawEllipse(readyMoteHalo,null,tail,size*.56,size*.56);
                dc.DrawEllipse(readyMoteHalo,null,trail,size*.90,size*.90);
                DrawReadyMote(dc,p,size,false);
            }
            // Fixed launch times, angles and lifetimes. Seeking or repeating a
            // time gives the same particles without retaining a second clock.
            for(int i=0;i<16;i++)
            {
                double birth=.10+i*.121,life=.39+.045*(i%4);
                double age=(t-birth)/life;
                if(age<=0 || age>=1) continue;
                double angle=.28+i*goldenAngle+birth*.75;
                Point p=ReadyOrbit(radius,depth,.69+.083*(i%4),angle);
                double rise=(13+4*(i%4))*(1-(1-age)*(1-age));
                p+=new Vector(6*Math.Cos(angle)*age,-rise);
                double alpha=ReadyEase(age/.20)*(1-ReadyEase((age-.20)/.80));
                dc.PushOpacity(alpha);
                DrawReadyMote(dc,p,scale*(.93+.34*(i%3))*(1-.32*age),i%4==0);
                dc.Pop();
            }
            dc.Pop();
        }

        static Point ReadyOrbit(double radius,double depth,double orbit,double angle)
        {
            return new Point(radius*orbit*Math.Cos(angle),depth*orbit*Math.Sin(angle));
        }

        static void DrawReadyMote(DrawingContext dc,Point p,double size,bool glint)
        {
            dc.DrawEllipse(readyMoteHalo,null,p,size*1.75,size*1.75);
            dc.DrawEllipse(readyMotePink,null,p,size,size);
            dc.DrawEllipse(readyMoteCore,null,p,size*.56,size*.56);
            if(glint)
            {
                var x=new Vector(1.65*size,0);
                var y=new Vector(0,2.0*size);
                dc.DrawLine(readyGlint,p-x,p+x);
                dc.DrawLine(readyGlint,p-y,p+y);
            }
        }

        static double ReadyEase(double x)
        {
            double u=Math.Max(0,Math.Min(1,x));
            return u*u*(3-2*u);
        }

        static Pen ReadyPen(Color color,double width)
        {
            var pen=new Pen(new SolidColorBrush(color),width)
                { LineJoin=PenLineJoin.Round, StartLineCap=PenLineCap.Round, EndLineCap=PenLineCap.Round };
            pen.Freeze();
            return pen;
        }

        static Brush ReadyBrush(Color color)
        {
            var brush=new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        static Brush ReadyGlow()
        {
            var glow=new RadialGradientBrush();
            glow.GradientStops.Add(new GradientStop(Color.FromArgb(119,242,151,193),0));
            glow.GradientStops.Add(new GradientStop(Color.FromArgb(91,243,142,190),.74));
            glow.GradientStops.Add(new GradientStop(Color.FromArgb(58,247,155,202),.95));
            glow.GradientStops.Add(new GradientStop(Color.FromArgb(0,247,155,202),1));
            glow.Freeze();
            return glow;
        }

        static Geometry ProjectedReadyInk(Geometry ink,double angle,double grow)
        {
            double c=Math.Cos(angle)*grow,s=Math.Sin(angle)*grow;
            // Transform the geometry instead of the drawing context. Preserve
            // stroke weight when the plane is compressed in perspective.
            var layer=new GeometryGroup{ Transform=new MatrixTransform(c,s*.184,-s,c*.184,0,0) };
            layer.Children.Add(ink);
            return layer;
        }

        static Geometry BuildReadyGlyphs()
        {
            var ink=new StreamGeometry();
            using(var dc=ink.Open())
                for(int i=0;i<20;i++)
                {
                    double angle=i*Math.PI/10;
                    var radial=new Vector(Math.Cos(angle),Math.Sin(angle));
                    var tangent=new Vector(-radial.Y,radial.X);
                    Point center=(Point)(94*radial);
                    dc.BeginFigure(center-3.5*tangent-3.6*radial,false,false);
                    dc.LineTo(center-3.5*tangent+3.6*radial,true,false);
                    dc.LineTo(center+2.8*tangent+(i%3==0?-2.5:2.5)*radial,true,false);
                    dc.BeginFigure(center-1.2*radial,false,false);
                    dc.LineTo(center+3.5*tangent-1.2*radial,true,false);
                }
            ink.Freeze();
            return ink;
        }

        static Geometry BuildReadyEmblem()
        {
            var ink=new StreamGeometry();
            using(var dc=ink.Open())
            {
                dc.BeginFigure(new Point(45,0),false,true);
                for(int i=1;i<5;i++)
                {
                    double angle=4*Math.PI*i/5;
                    dc.LineTo(new Point(45*Math.Cos(angle),45*Math.Sin(angle)),true,false);
                }
                // Unequal compass marks let the rotation read even when most
                // of the center glyph passes under a shoe.
                ReadyDiamond(dc,new Point(70,-8),6,11);
                ReadyDiamond(dc,new Point(-61,30),4,7);
                ReadyDiamond(dc,new Point(-50,36),2.5,4);
            }
            ink.Freeze();
            return ink;
        }

        static void ReadyDiamond(StreamGeometryContext dc,Point p,double w,double h)
        {
            dc.BeginFigure(p+new Vector(-w,0),false,true);
            dc.LineTo(p+new Vector(0,-h),true,false);
            dc.LineTo(p+new Vector(w,0),true,false);
            dc.LineTo(p+new Vector(0,h),true,false);
        }
    }
}
