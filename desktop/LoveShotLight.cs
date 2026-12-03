using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        CastLightWindow shotWindow;
        readonly LoveShotLight shotLight=new LoveShotLight();
        Point lastShotTip;
        double lastShotTime=-1;
        bool shotFired;

        internal void BeginLoveShot()
        {
            if(Repressed || motion.State==DragMotion.Phase.Held || WandHeld || art.Rig.Clip==LoveShot.Clip) return;
            FinishWandLead();
            if(panel!=null) { panel.Close();Activate(); }
            art.Rig.ShotInAir=!grounded;
            Play(LoveShot.Clip);
        }

        void PrepareLoveShot()
        {
            FitLoveShot();
            art.Rig.PrepareLoveShot();
            if(shotWindow!=null) return;
            // Create the layered HWND before the clip clock starts, so the
            // first projectile does not interrupt presentation of the wand.
            shotWindow=new CastLightWindow(this,shotLight) { Title="憎恶女王 · 要用爱！",Width=1,Height=1 };
            WindowPlacement.PrepareHidden(shotWindow);
        }

        void ClearLoveShot()
        {
            if(shotWindow!=null && shotWindow.IsVisible) shotWindow.Hide();
            lastShotTime=-1;shotFired=false;
        }

        // The launch ray can cross an adjoining display. Stop at the first gap
        // so the final sparkles stay on the desktop the star actually traversed.
        double ShotReach(Point from,int direction)
        {
            double edge=from.X;
            var screens=Array.ConvertAll(Forms.Screen.AllScreens,s=>ScreenRect(s.Bounds));
            Array.Sort(screens,(a,b)=>direction>0?a.Left.CompareTo(b.Left):b.Right.CompareTo(a.Right));
            foreach(var r in screens)
            {
                if(from.Y<r.Top || from.Y>=r.Bottom || edge<r.Left-1 || edge>r.Right+1) continue;
                edge=direction>0?r.Right:r.Left;
            }
            return Math.Max(0,Math.Abs(edge-from.X)-19*PetScale);
        }

        void PlaceLoveShot(double t)
        {
            Point tip=motion.Position+(Vector)art.ShotTip*PetScale;
            if(!shotFired && t>=LoveShot.FireAt)
            {
                Point from=tip;
                if(lastShotTime>=0 && lastShotTime<LoveShot.FireAt)
                    from=lastShotTip+(tip-lastShotTip)*((LoveShot.FireAt-lastShotTime)/(t-lastShotTime));
                int direction=art.Rig.Facing<0?-1:1;
                shotLight.Launch(from,direction,PetScale,ShotReach(from,direction),art.EffectRange);
                shotFired=true;
                PlayMoodCue(MoodCue.StarAppears);
            }
            lastShotTime=t;lastShotTip=tip;
            if(!shotFired) return;
            double age=t-LoveShot.FireAt;
            if(age>=LoveShot.Flight || art.EffectRange==0)
            {
                if(shotWindow!=null && shotWindow.IsVisible) shotWindow.Hide();
                return;
            }
            shotLight.Sample(age);
            shotWindow.Place(shotLight.Bounds);
        }
    }

    sealed class LoveShotSweep
    {
        struct Mark { internal Point Tip; internal double Time; }
        readonly List<Mark> marks=new List<Mark>(16);
        double time,scale;
        internal void Clear()
        {
            if(marks.Count==0) return;
            marks.Clear();
        }
        internal void Sample(Point tip,double t,double range)
        {
            if(t<LoveShot.SwingStart || t>=LoveShot.FireAt+.04 || range<=0) { Clear();return; }
            time=t;scale=Math.Min(1.5,range);
            while(marks.Count>0 && marks[0].Time<t-.13) marks.RemoveAt(0);
            marks.Add(new Mark {Time=t,Tip=tip});
        }
        internal void Draw(DrawingContext dc)
        {
            if(marks.Count<2) return;
            var a=marks[0].Tip;
            for(int i=1;i<marks.Count;i++)
            {
                double life=1-(time-marks[i-1].Time)/.13;
                var control=marks[i].Tip;
                var b=i+1<marks.Count?control+.5*(marks[i+1].Tip-marks[i].Tip):control;
                var curve=new StreamGeometry();
                using(var path=curve.Open())
                {
                    path.BeginFigure(a,false,false);path.QuadraticBezierTo(control,b,true,true);
                }
                var rim=new Pen(Brushes.DeepPink,scale*(.8+5*life)){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                dc.PushOpacity(.8*life);dc.DrawGeometry(null,rim,curve);
                dc.DrawGeometry(null,new Pen(Brushes.LightPink,scale*(.4+1.4*life)),curve);dc.Pop();
                a=b;
            }
        }
    }

    sealed class LoveShotLight : FrameworkElement
    {
        static readonly Geometry star=Geometry.Parse("M -1,-17 Q 0,-19 2,-16 L 7,-6 18,-4 Q 20,-4 18,-2 L 10,5 11,16 Q 11,19 8,17 L -1,12 -12,17 Q -14,18 -13,15 L -11,4 -19,-4 Q -20,-6 -17,-6 L -6,-8 Z");
        static readonly Geometry gleam=Geometry.Parse("M0,-1 Q .1,-.16 .75,0 Q .1,.16 0,1 Q -.1,.16 -.75,0 Q -.1,-.16 0,-1Z");
        static readonly Geometry streak=Geometry.Parse("M0,0 Q 22,-6 58,-4 L 72,-2 Q 56,1 26,2Z");
        static readonly Brush gold=new SolidColorBrush(Color.FromRgb(255,222,52)),
            pink=new SolidColorBrush(Color.FromRgb(252,59,155)),cyan=new SolidColorBrush(Color.FromRgb(111,245,250));
        static readonly Pen outline=new Pen(new SolidColorBrush(Color.FromRgb(186,88,53)),1.6);
        static readonly Brush glow=new RadialGradientBrush(Color.FromArgb(159,255,228,100),Colors.Transparent);
        double age,size,reach;
        int direction;
        Point origin;
        internal Rect Bounds { get; private set; }
        internal void Launch(Point world,int facing,double scale,double available,double range)
        {
            direction=facing;size=scale;
            reach=Math.Min(available/size,620*(.65+.35*range));
            double margin=52*size,travel=reach*size;
            Bounds=new Rect(world.X-(direction<0?travel:0)-margin,world.Y-margin,
                travel+2*margin,2*margin);
            origin=world-new Vector(Bounds.Left,Bounds.Top);
        }
        internal void Sample(double seconds) { age=seconds;InvalidateVisual(); }
        Point At(double t)
        {
            double u=Math.Max(0,Math.Min(1,t/.70));
            return new Point(reach*u*(1.20-.20*u),Math.Min(13,reach*.04)*Math.Sin(Math.PI*u));
        }
        static void Twinkle(DrawingContext dc,Point p,double r,Brush color)
        {
            dc.PushTransform(new TranslateTransform(p.X,p.Y));
            dc.PushTransform(new ScaleTransform(r,r));
            dc.DrawGeometry(color,null,gleam);dc.Pop();dc.Pop();
        }
        protected override void OnRender(DrawingContext dc)
        {
            if(size<=0 || age<0 || age>=LoveShot.Flight) return;
            dc.PushTransform(new TranslateTransform(origin.X,origin.Y));
            dc.PushTransform(new ScaleTransform(direction*size,size));
            Point at=At(age);
            double burst=Math.Max(0,(age-.65)/(LoveShot.Flight-.65));
            double fade=1-burst;
            if(age<.15)
            {
                double u=age/.15;
                dc.PushOpacity(1-u);
                dc.DrawEllipse(null,new Pen(pink,2.6*(1-u)+.4),new Point(),4+17*u,7+21*u);
                Twinkle(dc,new Point(),9+13*u,Brushes.Ivory);dc.Pop();
            }
            for(int i=0;i<5;i++)
            {
                double lag=.034*(i+1);
                if(age<lag) continue;
                Point tail=At(age-lag);
                tail.Y+=Math.Sin(14*age+i*2.4)*(2+i*1.4)*Math.Min(1,age*6);
                dc.PushOpacity((.81-.11*i)*fade);
                if(i==1 || i==4) Twinkle(dc,tail,3.2+i*.48,i==1?cyan:gold);
                else dc.DrawEllipse(i==3?gold:pink,null,tail,5.4-i*.62,2.4-i*.26);
                dc.Pop();
            }
            double trail=Math.Min(1,Math.Max(0,at.X-At(age-.105).X)/72);
            dc.PushOpacity(.72*fade);dc.PushTransform(new TranslateTransform(at.X-72*trail,at.Y+2));
            dc.PushTransform(new ScaleTransform(trail,1));dc.DrawGeometry(pink,null,streak);dc.Pop();dc.Pop();dc.Pop();
            dc.PushTransform(new TranslateTransform(at.X,at.Y));
            if(burst>0) for(int i=0;i<7;i++)
            {
                double a=i*Math.PI*2/7+.19;
                Twinkle(dc,new Point((10+27*burst)*Math.Cos(a),(6+21*burst)*Math.Sin(a)),(2+i%3)*fade,i%2==0?gold:cyan);
            }
            dc.PushOpacity(fade);
            double s=(.52+.48*Math.Min(1,age/.075))*(1-.68*burst);
            dc.PushTransform(new ScaleTransform(s,s));
            dc.DrawEllipse(glow,null,new Point(),32,28);
            dc.PushTransform(new RotateTransform(-13+age*161));
            dc.DrawGeometry(gold,outline,star);
            Twinkle(dc,new Point(-4,-4),5.8,Brushes.LemonChiffon);
            dc.Pop();dc.Pop();dc.Pop();dc.Pop();dc.Pop();dc.Pop();
        }
    }
}
