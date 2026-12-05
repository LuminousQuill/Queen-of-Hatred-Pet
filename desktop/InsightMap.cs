using System;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        InsightMap insightMap;
        CastLightWindow insightWindow;

        Point InsightCenter()
        {
            var torso=motion.Position+new Vector(ChestX,170-motion.Lift)*PetScale;
            var screen=ScreenRect(ScreenAt(torso).WorkingArea);
            double pad=68*PetScale;
            return new Point(Limit(torso.X+196*art.Rig.FacingTarget*PetScale,screen.Left+pad,screen.Right-pad),
                Limit(torso.Y-8*PetScale,screen.Top+pad,screen.Bottom-pad));
        }
        void HideInsightMap()
        {
            if(insightWindow!=null && insightWindow.IsVisible) insightWindow.Hide();
        }
        void PlaceInsightMap(double now)
        {
            if(!FocusRunning || art.Rig.Clip!=QueenRig.InsightCharge || art.EffectRange<=0){HideInsightMap();return;}
            if(insightWindow==null){
                insightMap=new InsightMap();
                insightWindow=new CastLightWindow(this,insightMap){Title="洞察 · 星图"};
            }
            var p=InsightCenter();
            double r=72*PetScale;
            insightWindow.Place(new Rect(p.X-r,p.Y-r,2*r,2*r));
            insightMap.Sample(Math.Max(0,now-(focusEnd-FocusDurationSeconds)));
        }
    }

    sealed class InsightMap : FrameworkElement
    {
        // Strokes can lift between paths. Shared vertices light only on their first arrival.
        sealed class Chart
        {
            internal readonly PointCollection Nodes;
            internal readonly int[] From,To;
            internal readonly double[] Ends,First;
            internal readonly double Length;
            internal Chart(string points,params int[][] strokes)
            {
                Nodes=PointCollection.Parse(points);First=new double[Nodes.Count];
                for(int i=0;i<First.Length;i++) First[i]=double.PositiveInfinity;
                int n=0;foreach(var stroke in strokes) n+=stroke.Length-1;
                From=new int[n];To=new int[n];Ends=new double[n];int k=0;
                foreach(var stroke in strokes) for(int i=1;i<stroke.Length;i++){
                    int a=stroke[i-1],b=stroke[i];From[k]=a;To[k]=b;
                    First[a]=Math.Min(First[a],Length);
                    Length+=(Nodes[b]-Nodes[a]).Length;Ends[k++]=Length;
                    First[b]=Math.Min(First[b],Length);
                }
            }
        }
        static readonly Chart[] charts={
            // Swan, crown, star key, butterfly, sailboat, crescent, heart, comet.
            new Chart("-51,16 -27,27 8,25 30,10 31,-17 22,-33 32,-39 49,-30 6,5 -22,-13 -12,6",new[]{0,1,2,3,4,5,6,7},new[]{0,8,9,10,2}),
            new Chart("-47,-14 -32,24 30,24 48,-20 17,-4 2,-33 -15,-3 -28,13 28,13",new[]{0,1,2,3,4,5,6,0},new[]{7,8}),
            new Chart("-47,-17 -40,-33 -20,-35 -8,-21 -15,-3 -34,0 4,8 31,34 44,21 36,14 28,21",new[]{0,1,2,3,4,5,0},new[]{4,6,7,8,9,10}),
            new Chart("0,4 -22,-24 -46,-29 -43,-4 -18,10 -33,31 -12,29 0,16 13,30 34,31 21,9 44,-5 46,-29 23,-25 1,-11",new[]{14,0,1,2,3,4,0,7,6,5,4},new[]{7,8,9,10,0,13,12,11,10}),
            new Chart("-49,15 -27,32 30,32 48,13 -1,15 -1,-40 -35,7 -5,7 28,6",new[]{0,1,2,3,4,0},new[]{4,5,6,7},new[]{5,8,7}),
            new Chart("18,-43 -9,-37 -33,-16 -35,11 -19,33 8,41 34,28 9,25 -7,9 -8,-13 2,-30",new[]{0,1,2,3,4,5,6,7,8,9,10,0}),
            new Chart("0,36 -34,7 -43,-15 -32,-30 -13,-29 0,-15 15,-31 33,-30 44,-14 35,6",new[]{0,1,2,3,4,5,6,7,8,9,0}),
            new Chart("16,-34 22,-17 40,-16 26,-4 30,14 14,4 -1,13 3,-5 -11,-17 8,-18 -44,24 -30,32 -15,36",new[]{0,1,2,3,4,5,6,7,8,9,0},new[]{8,10},new[]{7,11},new[]{6,12})
        };
        const double Cycle=5.4;
        static readonly Brush halo=new RadialGradientBrush(Color.FromArgb(170,240,169,251),Colors.Transparent);
        static readonly Pen aura=new Pen(new SolidColorBrush(Color.FromArgb(66,211,137,230)),4);
        static readonly Pen ink=new Pen(new SolidColorBrush(Color.FromArgb(220,119,82,145)),1.9);
        static readonly Pen silk=new Pen(new LinearGradientBrush(Colors.LavenderBlush,Colors.PaleTurquoise,20),1);
        static readonly Geometry sparkle=Geometry.Parse("M 0,-1 Q .08,-.14 .72,0 Q .10,.10 0,1 Q -.10,.12 -.72,0 Q -.10,-.12 0,-1 Z");
        static InsightMap()
        {
            halo.Freeze();aura.Freeze();ink.Freeze();silk.Freeze();sparkle.Freeze();
        }
        double age;
        internal void Sample(double time){age=time;InvalidateVisual();}
        static double Saturate(double t){ return Math.Max(0,Math.Min(1,t)); }
        static void Spark(DrawingContext dc,Point p,double r,Brush color)
        {
            dc.DrawEllipse(halo,null,p,r*2.25,r*2.25);
            dc.PushTransform(new MatrixTransform(r,0,0,r,p.X,p.Y));
            dc.DrawGeometry(color,null,sparkle);dc.Pop();
        }
        protected override void OnRender(DrawingContext dc)
        {
            var chart=charts[(int)(age/Cycle)%charts.Length];double t=age%Cycle;
            double done=Saturate((t-.18)/3.12)*chart.Length,fade=Saturate((t-4.17)/1.05);
            if(t<=.04 || fade>=1) return;
            double scale=ActualWidth/144;
            dc.PushTransform(new MatrixTransform(scale,0,0,scale,ActualWidth/2,ActualHeight/2));
            dc.PushOpacity(Saturate(t/.32)*(1-fade));
            Point pen=chart.Nodes[chart.From[0]];
            for(int i=0;i<chart.Ends.Length;i++){
                double start=i==0?0:chart.Ends[i-1];if(done<=start) break;
                var a=chart.Nodes[chart.From[i]];var b=chart.Nodes[chart.To[i]];
                pen=a+(b-a)*Saturate((done-start)/(chart.Ends[i]-start));
                dc.DrawLine(aura,a,pen);dc.DrawLine(ink,a,pen);dc.DrawLine(silk,a,pen);
            }
            for(int i=0;i<chart.Nodes.Count;i++){
                if(chart.First[i]>done) continue;
                var p=chart.Nodes[i];
                double light=1.9+1.05*(1+Math.Cos(t*3+i*2.4))/2;
                if(fade>0) p+=new Vector(Math.Sin(i*2.4)*8,-5-i%4*3)*(fade*fade);
                Spark(dc,p,light,i%3==0?Brushes.Cornsilk:Brushes.LavenderBlush);
            }
            if(t<3.45) Spark(dc,pen,4.1,Brushes.White);
            dc.Pop();dc.Pop();
        }
    }
}
