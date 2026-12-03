using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed class CorrosionHits
    {
        internal const double Duration=.66;
        struct Contact { internal Point At;internal double Time,Angle;internal bool Serpent; }
        readonly Contact[] active=new Contact[8];
        int next,count;
        static readonly Geometry petal=Mark("M 0,-1 Q 1,-.30 0,1 Q -.57,.19 0,-1 Z");
        static readonly Geometry slash=Mark("M -1,.04 Q -.27,-.23 .18,-.15 L 1,-.42 .27,.03 -.05,.18 Z");
        static readonly Geometry spark=Mark("M 0,-1 Q .10,-.12 .74,0 Q .12,.1 0,1 Q -.1,.10 -.74,0 Q -.1,-.12 0,-1 Z");
        static readonly Geometry nearArc=Mark("M -1,-.06 C -.87,-.53 -.44,-.85 -.02,-.82 M .32,.80 Q .74,.69 .94,.30");
        static readonly Pen rim=MakePen(Color.FromArgb(220,255,196,224),.066);
        static readonly Pen echo=MakePen(Color.FromArgb(202,194,164,255),.041);
        static readonly Brush rose=new SolidColorBrush(Color.FromRgb(255,166,210)),lilac=new SolidColorBrush(Color.FromRgb(193,158,255));
        static readonly Brush softGlow=new RadialGradientBrush(Color.FromArgb(196,255,181,217),Color.FromArgb(0,255,151,207));
        static Geometry Mark(string path){var g=Geometry.Parse(path);g.Freeze();return g;}
        static Pen MakePen(Color c,double w){var p=new Pen(new SolidColorBrush(c),w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};p.Freeze();return p;}
        static double Now {get{return Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;}}
        static double Ease(double v){v=Math.Max(0,Math.Min(1,v));return v*v*(3-2*v);}
        internal void Clear(){count=next=0;}
        internal void Add(Point p,bool serpent,int facing,int tap)
        {
            double outward=Math.Atan2(p.Y-(serpent?239:271),p.X-(serpent?206:185))*180/Math.PI;
            active[next]=new Contact{At=p,Time=Now,Serpent=serpent,Angle=serpent?outward+(tap%3-1)*10:facing*(-22+tap%4*9)};
            next=(next+1)%active.Length;count=Math.Min(count+1,active.Length);
        }
        static void Stamp(DrawingContext dc,Geometry geometry,Brush brush,double x,double y,double w,double h,double angle)
        {
            dc.PushTransform(new TranslateTransform(x,y));dc.PushTransform(new RotateTransform(angle));
            dc.PushTransform(new ScaleTransform(w,h));dc.DrawGeometry(brush,null,geometry);dc.Pop();dc.Pop();dc.Pop();
        }
        internal void Draw(DrawingContext dc)
        {
            double now=Now;
            for(int i=count;i>0;i--){
                var hit=active[(next-i+active.Length)%active.Length];double age=now-hit.Time;
                if(age>=Duration)continue;
                dc.PushTransform(new TranslateTransform(hit.At.X,hit.At.Y));dc.PushTransform(new RotateTransform(hit.Angle));
                if(hit.Serpent) Strike(dc,age);else Touch(dc,age);
                dc.Pop();dc.Pop();
            }
        }
        static void Touch(DrawingContext dc,double age)
        {
            double u=age/Duration,wave=1-Math.Pow(1-u,3),flash=1-Ease(age/.19);
            dc.PushOpacity(1-Ease((u-.18)/.82));
            dc.DrawEllipse(softGlow,null,new Point(),11+wave*14,9+wave*12);
            double r=4+wave*23;
            dc.PushTransform(new ScaleTransform(r,r*.78));dc.DrawGeometry(null,rim,nearArc);dc.Pop();
            Stamp(dc,spark,Brushes.FloralWhite,0,0,3+flash*6,4+flash*8,18);
            for(int i=0;i<5;i++){
                double a=i*2.39996+u*.48,d=(8+i%3*4)*wave;
                Stamp(dc,i%2==0?petal:spark,i%2==0?rose:Brushes.MistyRose,Math.Cos(a)*d*1.6,
                    Math.Sin(a)*d-23*u*u,1.35+i%2,2.6+i%3,u*80+i*27);
            }
            dc.Pop();
        }
        static void Strike(DrawingContext dc,double age)
        {
            double u=age/Duration,travel=1-Math.Pow(1-u,3),flash=1-Ease(age/.15);
            dc.PushOpacity(1-Ease((u-.23)/.77));
            dc.PushOpacity(.25+.65*flash);dc.DrawEllipse(softGlow,null,new Point(),17+flash*5,10+flash*4);dc.Pop();
            double r=6+travel*22;
            dc.PushTransform(new ScaleTransform(r,r*.78));dc.DrawGeometry(null,echo,nearArc);dc.Pop();
            Stamp(dc,slash,Brushes.LavenderBlush,4*travel,0,5+20*flash,4+11*flash,-26);
            for(int i=0;i<6;i++){
                double a=(i-2.5)*.45,d=(16+i%3*11)*travel;
                double x=Math.Cos(a)*d*(1+i%2*.43),y=Math.Sin(a)*d+7*u*u;
                Stamp(dc,i%2==0?slash:spark,i%3==0?Brushes.AliceBlue:i%3==1?lilac:rose,x,y,
                    (i%2==0?5:2)*(1-.54*u),2.3+i%2,a*180/Math.PI+12);
            }
            dc.Pop();
        }
    }
}