using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed class EgoArrivalLight : FrameworkElement
    {
        internal const double Duration=1.65,ReturnDuration=1.22;
        readonly FrameworkElement spriteLayer;
        readonly LinearGradientBrush recall=new LinearGradientBrush(Colors.White,Colors.Transparent,0);
        bool returning;
        readonly Image wand;
        readonly LinearGradientBrush reveal=new LinearGradientBrush(Colors.Transparent,Colors.White,0);
        static readonly Pen gold=new Pen(Brushes.Bisque,1.1),rose=new Pen(Brushes.HotPink,1.7);
        static readonly Geometry glint=Geometry.Parse("M 0,-1 Q .08,-.12 .72,0 Q .08,.1 0,1 Q -.08,.1 -.72,0 Q -.08,-.12 0,-1 Z");
        static readonly Brush halo=new RadialGradientBrush(Color.FromArgb(170,255,149,219),Colors.Transparent);
        double age,power,front;

        internal EgoArrivalLight(Image wand,FrameworkElement spriteLayer)
        {
            this.wand=wand;this.spriteLayer=spriteLayer;IsHitTestVisible=false;
            wand.OpacityMask=reveal;
        }
        static double Ease(double value)
        {
            double t=Math.Max(0,Math.Min(1,value));
            return t*t*(3-2*t);
        }
        internal void Sample(double time,double strength)
        {
            age=time;power=strength;
            // The seal climbs from the tail to the star. The feather tips appear last.
            front=1.07-1.16*Ease((age-.09)/1.13);
            reveal.StartPoint=new Point(front-.055,.5);reveal.EndPoint=new Point(front+.055,.5);
            InvalidateVisual();
        }
        internal void SampleReturn(double time,double strength)
        {
            returning=true;age=time;power=strength;
            front=1.09-1.19*Ease(time/.90);
            // Grid is larger than the centered image. Use its own local coordinates.
            double size=spriteLayer.ActualWidth;
            double edge=(size-wand.Width)/2+front*wand.Width;
            recall.MappingMode=BrushMappingMode.Absolute;
            recall.StartPoint=new Point(edge-wand.Width*.045,0);
            recall.EndPoint=new Point(edge+wand.Width*.045,0);
            spriteLayer.OpacityMask=recall;
            InvalidateVisual();
        }
        static void Spark(DrawingContext dc,double x,double y,double size)
        {
            dc.PushTransform(new TranslateTransform(x,y));
            dc.PushTransform(new ScaleTransform(size,size));
            dc.DrawGeometry(Brushes.LemonChiffon,null,glint);dc.Pop();dc.Pop();
        }
        protected override void OnRender(DrawingContext dc)
        {
            if(power<=0 || age<=0) return;
            dc.PushTransform(new TranslateTransform(ActualWidth/2,ActualHeight/2));
            dc.PushTransform(new RotateTransform(-90));
            double scale=wand.Width/278;
            dc.PushTransform(new ScaleTransform(scale,scale));
            double build=Ease(age/(returning?.10:.21)),trail=returning?1-Ease((age-.72)/.20):1-Ease((age-1.12)/.38);
            double y=(front-.5)*278,radius=(18+23*Math.Sin(Math.PI*Ease(age/1.32)))*build;
            dc.PushOpacity(Math.Min(1,power)*build*trail);
            dc.DrawEllipse(halo,null,new Point(0,y),radius*1.55,16);
            dc.DrawEllipse(null,rose,new Point(0,y),radius,6);
            dc.DrawEllipse(null,gold,new Point(0,y-3),radius*.80,4.4);
            for(int i=0;i<12;i++)
            {
                double phase=i*2.39996+age*3.4;
                double depth=(1+Math.Sin(phase))*.5;
                double x=Math.Cos(phase)*(radius+3+4*(i%3));
                double drift=(i*.237+age*1.5)%1;
                Spark(dc,x,y+depth*8+(returning?-1:1)*drift*24,(1.3+2.6*(1-drift))*build);
            }
            dc.Pop();
            double flash=returning?Ease((age-.55)/.23)*(1-Ease((age-.84)/.38)):Ease((age-.88)/.24)*(1-Ease((age-1.14)/.51));
            dc.PushOpacity(Math.Min(1,power)*flash);
            if(returning) dc.PushTransform(new TranslateTransform(0,-38));
            dc.DrawEllipse(halo,null,new Point(0,-81),39,39);
            Spark(dc,0,-81,19);Spark(dc,-18,-91,5.4);Spark(dc,21,-69,4);
            if(returning) dc.Pop();
            dc.Pop();dc.Pop();dc.Pop();dc.Pop();
        }
    }
}
