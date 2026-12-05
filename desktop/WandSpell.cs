using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    // Keep the trail and the released particles in desktop coordinates. A staff
    // still catching up to its owner must cast from its visible tip.
    sealed class WandSpell : FrameworkElement
    {
        const double ReleaseAt=1.995;
        struct Sample { public double Time; public Point Tip; }
        readonly List<Sample> trail=new List<Sample>(14);
        Point origin, windowOrigin;
        double time, size, range, facing=1;
        bool casting, released;

        internal WandSpell() { IsHitTestVisible=false; }

        internal void Update(WandWindow window,QueenRig rig,double t,double petScale,double effectRange)
        {
            SampleAt(window.Center,window.Angle,new Rect(window.Left,window.Top,window.Width,window.Height),
                rig,t,petScale,effectRange);
        }
        internal void SampleAt(Point staff,double angle,Rect surface,QueenRig rig,double t,double petScale,double effectRange)
        {
            if(rig.Clip!="Cast" || effectRange<=0)
            {
                if(casting) { casting=false; released=false; trail.Clear(); InvalidateVisual(); }
                return;
            }
            if(!casting || t<time) { trail.Clear(); released=false; }
            casting=true; time=t; range=effectRange; size=rig.RootScale.X*petScale;
            double length=rig.Wand.Height*.49*rig.WandScale*size;
            var tip=staff+new Vector(Math.Sin(angle),-Math.Cos(angle))*length;
            if(!released && time>=ReleaseAt)
            {
                origin=tip;
                if(trail.Count>0)
                {
                    Sample last=trail[trail.Count-1];
                    if(last.Time<ReleaseAt && t>last.Time)
                        origin=last.Tip+(tip-last.Tip)*((ReleaseAt-last.Time)/(t-last.Time));
                }
                facing=rig.Facing<0?-1:1;
                released=true;
            }
            while(trail.Count>0 && trail[0].Time<time-.16) trail.RemoveAt(0);
            trail.Add(new Sample {Time=t,Tip=tip});
            windowOrigin=surface.Location;
            if(Width!=surface.Width) Width=surface.Width;
            if(Height!=surface.Height) Height=surface.Height;
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc)
        {
            if(!casting)return;
            dc.PushTransform(new TranslateTransform(-windowOrigin.X,-windowOrigin.Y));
            if(time>1.24 && time<2.12 && trail.Count>1)
            {
                Point tip=trail[trail.Count-1].Tip;
                for(int i=1;i<trail.Count;i++)
                {
                    double k=(double)i/(trail.Count-1);
                    byte alpha=(byte)(255*Math.Min(1,(2.12-time)/.16)*k);
                    var pen=new Pen(new SolidColorBrush(Color.FromArgb(alpha,255,163,207)),(2+7*k)*size*range);
                    dc.DrawLine(pen,tip+(trail[i-1].Tip-tip)*range,tip+(trail[i].Tip-tip)*range);
                }
            }
            if(released)
            {
                for(int i=0;i<3;i++)
                {
                    double u=(time-ReleaseAt-.105*i)/.83;
                    if(u<=0 || u>=1) continue;
                    double extent=size*range;
                    Point center=origin+new Vector(facing*(220*u+i*32*Math.Sin(Math.PI*u)),-180*u+45*u*u)*extent;
                    double r=(45-11*i)*Math.Pow(Math.Sin(Math.PI*u),.6)*extent;
                    var path=new StreamGeometry();
                    using(var g=path.Open())
                        for(int j=0;j<40;j++)
                        {
                            double a=Math.PI*j/20;
                            Point p=center+new Vector(r*Math.Pow(Math.Sin(a),3),-r*(13*Math.Cos(a)-5*Math.Cos(2*a)-2*Math.Cos(3*a)-Math.Cos(4*a))/16);
                            if(j==0) g.BeginFigure(p,true,true); else g.LineTo(p,true,false);
                        }
                    byte alpha=(byte)(255*(1-u*u));
                    dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(alpha,255,125,186)),
                        new Pen(new SolidColorBrush(Color.FromArgb(alpha,140,54,107)),3.2*extent),path);
                }
            }
            dc.Pop();
        }
    }
}
