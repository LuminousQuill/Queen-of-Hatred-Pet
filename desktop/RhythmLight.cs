using System;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    static class RhythmWings
    {
        static readonly Geometry outline=Geometry.Parse(
            "M 0,5 C 25,-3 28,-32 43,-54 C 64,-84 113,-86 165,-121 "+
            "Q 158,-91 130,-72 Q 146,-75 159,-81 Q 161,-65 123,-48 "+
            "Q 139,-48 151,-52 Q 146,-35 106,-25 Q 123,-22 133,-24 "+
            "Q 118,-7 87,-7 Q 95,-3 109,0 Q 92,11 65,6 Q 69,13 78,17 "+
            "Q 56,20 40,11 Q 43,19 48,23 Q 23,22 9,12 Q 7,17 0,14");
        static readonly PathGeometry tracedOutline=outline.GetFlattenedPathGeometry();
        static readonly Geometry feather=Geometry.Parse(
            "M 18,1 C 40,-18 39,-48 73,-65 Q 90,-73 111,-81 Q 94,-68 91,-61 "+
            "Q 96,-62 103,-62 Q 86,-49 73,-40 Q 80,-42 86,-40 Q 68,-26 55,-22 Q 61,-20 64,-20 Q 48,-9 34,-7");
        static Pen Ink(byte alpha,byte r,byte g,byte b,double width)
        {
            var pen=new Pen(new SolidColorBrush(Color.FromArgb(alpha,r,g,b)),width)
                {StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
            pen.Freeze();return pen;
        }
        static readonly Pen halo=Ink(37,251,108,234,11),glow=Ink(105,255,128,232,5.4),
            rose=Ink(235,255,166,239,2.45),white=Ink(249,255,245,255,1.12);
        static readonly Brush film=new SolidColorBrush(Color.FromArgb(15,233,120,252));
        static double Ease(double x) { x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x); }
        internal static void Draw(DrawingContext dc,QueenRig rig,double t,double lift,double range)
        {
            double unfurl=Ease((t-.36)/.76);
            double age=t-ArcanaRhythm.ReleaseAt;
            double opacity=unfurl*(1-Ease((age-.54)/.58))*Math.Min(1,range);
            if(opacity<=0) return;
            dc.PushTransform(new TranslateTransform(rig.WingRoot.X,rig.WingRoot.Y-lift));
            dc.PushOpacity(opacity);
            for(int side=-1;side<=1;side+=2)
            {
                double wave=Math.Sin((t-.66)*3.1+.18*side);
                double strike=Ease((age-.12)/.13)*(1-Ease((age-.25)/.32));
                dc.PushTransform(new ScaleTransform(side*(.22+.78*unfurl)*(.98+.033*wave),.87+.085*unfurl));
                dc.PushTransform(new RotateTransform(21*(1-unfurl)+3.8*wave-7*strike));
                dc.DrawGeometry(film,halo,outline);dc.DrawGeometry(null,glow,outline);
                dc.DrawGeometry(null,rose,outline);dc.DrawGeometry(null,white,outline);
                dc.PushOpacity(.73+.23*Math.Sin(3.1*t-.9));dc.DrawGeometry(null,glow,feather);
                dc.DrawGeometry(null,white,feather);dc.Pop();
                // A glint travels out along the upper edge with each beat.
                double p=t*.64-Math.Floor(t*.64);
                Point point,tangent;
                tracedOutline.GetPointAtFractionLength(.035+.23*p,out point,out tangent);
                double r=(1.5+2.4*Math.Sin(Math.PI*p))*Math.Sin(Math.PI*p);
                dc.DrawEllipse(Brushes.White,null,point,r,.52*r);
                dc.DrawEllipse(Brushes.White,null,point,.36*r,r*1.4);
                dc.Pop();dc.Pop();
            }
            dc.Pop();dc.Pop();
        }
    }

    sealed partial class LoveHateLight
    {
        QueenRig rhythmRig;
        Point rhythmPet;
        double rhythmLift;
        // Paint wing tips outside the pet's window. Inside, QueenArt paints them behind the body.
        static readonly Geometry outsidePet=Geometry.Parse("F0 M -10240,-8192 H 10240 V 8192 H -10240 Z M 0,0 H 425 V 350 H 0 Z");
        static readonly Geometry dart=Geometry.Parse("M 0,0 Q -18,-8 -40,-5 L -115,-2 -83,0 -126,2 -38,5 Q -16,7 0,0 Z");
        internal void SampleRhythm(QueenRig rig,double t,Point pet,Point origin,int facing,double scale,double range,double lift)
        {
            rhythmRig=rig;cast=null;time=t;rhythmPet=pet;anchor=origin;direction=facing;size=scale;extent=range;rhythmLift=lift;
            InvalidateVisual();
        }
        void DrawRhythm(DrawingContext dc)
        {
            dc.PushTransform(new TranslateTransform(rhythmPet.X,rhythmPet.Y));dc.PushTransform(new ScaleTransform(size,size));
            dc.PushClip(outsidePet);RhythmWings.Draw(dc,rhythmRig,time,rhythmLift,extent);dc.Pop();dc.Pop();dc.Pop();
            double age=time-ArcanaRhythm.ReleaseAt,shot=age-ArcanaRhythm.Impact;
            double form=Ease((time-ArcanaRhythm.Aim+.09)/.4)*(1-Ease((age-.36)/.55));
            // One world-locked heart seal beyond the pointing fingertips.
            double edge=(direction>0?ActualWidth-anchor.X:anchor.X)/size;
            double at=Math.Min(170,Math.Max(0,edge-36)),kick=shot<0?0:Math.Exp(-shot*7.2)*Math.Sin(shot*19.5);
            double reach=Math.Min(410*extent,Math.Max(0,edge-at));
            double u=Math.Max(0,Math.Min(1,shot/.40));
            double travel=reach*(1-Math.Pow(1-u,1.45));
            dc.PushTransform(new TranslateTransform(anchor.X,anchor.Y));dc.PushTransform(new ScaleTransform(direction*size,size));
            if(form>0) Seal(dc,1,at-16*kick,72*(1+.11*kick),form,0);
            if(shot>=0 && shot<.40)
            {
                double flash=Math.Exp(-shot*13);
                dc.PushOpacity(flash);dc.DrawEllipse(roseGlow,null,new Point(at,0),64,58);
                Star(dc,at,0,23+10*flash,pearl);dc.Pop();
                dc.PushTransform(new TranslateTransform(at+travel,0));
                dc.PushOpacity(Ease(u/.07)*(1-Ease((u-.59)/.41)));
                dc.PushTransform(new ScaleTransform(.30+.70*Ease(u/.34),1.8-.70*u));
                dc.DrawGeometry(beamAura,null,dart);
                dc.PushTransform(new ScaleTransform(.89,.47));dc.DrawGeometry(Brushes.White,null,dart);
                dc.Pop();dc.Pop();dc.Pop();dc.Pop();
            }
            dc.Pop();dc.Pop();
        }
    }
}

