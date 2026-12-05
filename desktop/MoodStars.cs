using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace MagicGirlLove
{
    sealed class MoodStars : IDisposable
    {
        internal const double FlightSeconds=18;
        internal const double InsightSeconds=15;
        readonly Window owner;
        readonly Action brightCollected,dimClicked;
        readonly Action<int> insightCollected;
        readonly Random random=new Random();
        readonly List<MoodStarWindow> stars=new List<MoodStarWindow>();
        MoodStarWindow dim;
        Matrix toDevice=Matrix.Identity;
        Rect[] workAreas;
        double refreshIn;
        bool disposed;

        internal MoodStars(Window owner,Action onBrightCollected,Action onDimClicked,Action<int> onInsightCollected)
        {
            this.owner=owner;
            brightCollected=onBrightCollected; dimClicked=onDimClicked;
            insightCollected=onInsightCollected;
            owner.Closed+=OwnerClosed;
        }
        void OwnerClosed(object sender,EventArgs e) { Dispose(); }

        void MeasureDesktop(double dt)
        {
            var source=PresentationSource.FromVisual(owner);
            if(source==null || source.CompositionTarget==null) return;
            var matrix=source.CompositionTarget.TransformToDevice;
            refreshIn-=dt;
            if(workAreas!=null && matrix==toDevice && refreshIn>0) return;
            toDevice=matrix;
            var from=source.CompositionTarget.TransformFromDevice;
            workAreas=Array.ConvertAll(Forms.Screen.AllScreens,delegate(Forms.Screen screen) {
                var r=screen.WorkingArea;
                return new Rect(from.Transform(new Point(r.Left,r.Top)),from.Transform(new Point(r.Right,r.Bottom)));
            });
            refreshIn=1;
        }

        internal void Launch(Point world,double petScale,int count)
        {
            if(disposed || count<=0) return;
            MeasureDesktop(0);
            if(workAreas==null) return;
            double angle=random.NextDouble()*2*Math.PI;
            for(int i=0;i<count;i++)
            {
                var star=new MoodStarWindow(owner,false,Collect);
                star.Radius=(18.5+2.5*random.NextDouble())*petScale;
                star.Center=MoodStarFlight.Reachable(world,star.Radius,workAreas);
                double a=angle+2*Math.PI*(i+.55*random.NextDouble())/count;
                star.Velocity=new Vector(Math.Cos(a),Math.Sin(a))*((81+54*random.NextDouble())*petScale);
                stars.Add(star);
                star.Present(toDevice);
                star.Show();
            }
        }
        internal void ShowInsight(Point world,double petScale,bool dimmed,int reward)
        {
            if(disposed) return;
            MeasureDesktop(0);
            if(workAreas==null) return;
            var star=new MoodStarWindow(owner,dimmed,Collect,reward);
            star.Radius=(reward==1?17:reward==3?27:39)*petScale;
            star.Center=MoodStarFlight.Reachable(world,star.Radius,workAreas);
            stars.Add(star);star.Present(toDevice);star.Show();
        }
        internal void ShowDim(Point world,double petScale)
        {
            if(disposed) return;
            HideDim();
            MeasureDesktop(0);
            if(workAreas==null) return;
            dim=new MoodStarWindow(owner,true,Collect);
            PlaceDim(world,petScale);
            dim.Show();
        }
        internal void PlaceDim(Point world,double petScale)
        {
            if(dim==null) return;
            dim.Center=world; dim.Radius=18*petScale;
            dim.Present(toDevice);
        }
        internal void HideDim()
        {
            if(dim==null) return;
            var old=dim; dim=null; old.Close();
        }
        void Collect(MoodStarWindow star)
        {
            if(disposed || star.Flashing || (star!=dim && !stars.Contains(star))) return;
            star.StartFlash();
            if(star.InsightReward>0) insightCollected(star.InsightReward);
            else if(star.IsDim) dimClicked();
            else brightCollected();
        }
        internal void Clear()
        {
            HideDim();
            foreach(var star in stars) star.Close();
            stars.Clear();
        }
        internal void Update(double dt)
        {
            if(disposed || (stars.Count==0 && dim==null)) return;
            dt=Math.Max(0,dt);
            MeasureDesktop(dt);
            for(int i=stars.Count-1;i>=0;i--)
            {
                var star=stars[i];
                if(Expired(star,dt))
                {
                    stars.RemoveAt(i); star.Close(); continue;
                }
                if(!star.Flashing && star.InsightReward==0)
                    MoodStarFlight.Advance(ref star.Center,ref star.Velocity,dt,star.Radius,workAreas);
                star.Present(toDevice);
            }
            if(dim==null) return;
            if(!Expired(dim,dt)) { dim.Present(toDevice); return; }
            HideDim();
        }
        static bool Expired(MoodStarWindow star,double dt)
        {
            if(star.Flashing) { star.FlashAge+=dt; return star.FlashAge>=star.FlashDuration; }
            star.Age+=dt;
            if(star.InsightReward>0) return star.Age>=InsightSeconds;
            // The holding animation owns the offer's lifetime; bright projectiles fly independently.
            return !star.IsDim && star.Age>=FlightSeconds;
        }
        public void Dispose()
        {
            if(disposed) return;
            disposed=true; owner.Closed-=OwnerClosed; Clear();
        }
    }

    static class MoodStarFlight
    {
        static Rect Footprint(Point p,double r) { return new Rect(p.X-r,p.Y-r,2*r,2*r); }
        static bool Covered(Rect footprint,Rect[] areas)
        {
            double covered=0;
            foreach(var area in areas)
            {
                if(area.Contains(footprint)) return true;
                var overlap=Rect.Intersect(area,footprint);
                if(!overlap.IsEmpty) covered+=overlap.Width*overlap.Height;
            }
            // Screen working rectangles have disjoint interiors, even at a shared seam.
            return covered+.000001>=footprint.Width*footprint.Height;
        }
        internal static Point Reachable(Point p,double radius,Rect[] areas)
        {
            if(Covered(Footprint(p,radius),areas)) return p;
            var best=p;
            double nearest=double.PositiveInfinity;
            foreach(var area in areas)
            {
                var candidate=new Point(Math.Max(area.Left+radius,Math.Min(p.X,area.Right-radius)),
                    Math.Max(area.Top+radius,Math.Min(p.Y,area.Bottom-radius)));
                double distance=(candidate-p).LengthSquared;
                if(distance<nearest) { nearest=distance; best=candidate; }
            }
            return best;
        }
        static bool CanMove(Point from,Vector delta,double r,Rect[] areas)
        {
            return Covered(Rect.Union(Footprint(from,r),Footprint(from+delta,r)),areas);
        }
        static void Axis(ref Point p,ref double speed,double dt,bool horizontal,double r,Rect[] areas)
        {
            if(speed==0) return;
            var delta=horizontal?new Vector(speed*dt,0):new Vector(0,speed*dt);
            if(CanMove(p,delta,r,areas)) { p+=delta; return; }
            double low=0,high=1;
            for(int i=0;i<14;i++)
            {
                double mid=(low+high)/2;
                if(CanMove(p,delta*mid,r,areas)) low=mid;
                else high=mid;
            }
            p+=delta*low;
            speed=-speed;
            var rebound=-delta*(1-low);
            if(CanMove(p,rebound,r,areas)) p+=rebound;
        }
        internal static void Advance(ref Point p,ref Vector velocity,double dt,double radius,Rect[] areas)
        {
            p=Reachable(p,radius,areas);
            if(dt<=0) return;
            int steps=Math.Max(1,(int)Math.Ceiling(dt*Math.Max(Math.Abs(velocity.X),Math.Abs(velocity.Y))/radius));
            double vx=velocity.X,vy=velocity.Y;
            for(int i=0;i<steps;i++)
            {
                Axis(ref p,ref vx,dt/steps,true,radius,areas);
                Axis(ref p,ref vy,dt/steps,false,radius,areas);
            }
            velocity=new Vector(vx,vy);
        }
    }
}
