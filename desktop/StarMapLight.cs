using System;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed class StarMapLight : FrameworkElement
    {
        // Each arrival is inside a short corner hold. Anchor to the visible jewel,
        // including any displacement when the wand is near a monitor edge.
        static readonly double[] arrivals={.15,.32,.49};
        static readonly Pen glow=new Pen(new SolidColorBrush(Color.FromArgb(66,222,149,244)),3.4);
        static readonly Pen thread=new Pen(new SolidColorBrush(Color.FromArgb(226,255,222,248)),1.05);
        readonly Point[] stars=new Point[3];
        Point tip,windowOrigin;
        double phase,size,range;
        int count;

        internal void Update(WandWindow window,QueenRig rig,double time,double scale,double extent)
        {
            Sample(window.Center,window.Angle,new Rect(window.Left,window.Top,window.Width,window.Height),
                rig,time,scale,extent);
        }
        internal void Sample(Point staff,double angle,Rect surface,QueenRig rig,double time,double scale,double extent)
        {
            double u=rig.Clip=="StarMap"?time/rig.Duration:0;
            if(u<.12 || u>=.95 || extent<=0)
            {
                if(phase!=0) { phase=0; count=0; InvalidateVisual(); }
                return;
            }
            double length=.39*rig.Wand.Height*rig.WandScale*rig.RootScale.X;
            Point jewel=(Point)((Vector)staff/scale+new Vector(Math.Sin(angle),-Math.Cos(angle))*length);
            if(phase==0 || u<phase) { count=0; tip=jewel; phase=u; }
            while(count<stars.Length && u>=arrivals[count])
            {
                double fraction=u>phase?Math.Max(0,Math.Min(1,(arrivals[count]-phase)/(u-phase))):1;
                stars[count++]=tip+(jewel-tip)*fraction;
            }
            tip=jewel; phase=u; size=scale; range=extent;
            windowOrigin=surface.Location;
            if(Width!=surface.Width) Width=surface.Width;
            if(Height!=surface.Height) Height=surface.Height;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            if(count==0) return;
            double fade=Math.Min(1,(.95-phase)/.105);
            dc.PushTransform(new TranslateTransform(-windowOrigin.X,-windowOrigin.Y));
            dc.PushTransform(new ScaleTransform(size,size));
            dc.PushOpacity(fade);
            for(int i=0;i<count;i++)
            {
                Point end=i+1<count?stars[i+1]:phase<.67?tip:stars[0];
                dc.DrawLine(glow,stars[i],end);
                dc.DrawLine(thread,stars[i],end);
            }
            for(int i=0;i<count;i++)
            {
                double age=(phase-arrivals[i])*10.8;
                double radius=(3.8+2.8*Math.Exp(-age*3)+.55*Math.Cos(age*4))*Math.Sqrt(range);
                HeartDanceLight.Star(dc,stars[i],radius);
            }
            dc.Pop(); dc.Pop(); dc.Pop();
        }
    }
}
