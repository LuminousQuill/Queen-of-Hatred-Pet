using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed class WandMotion
    {
        internal Point Center { get; private set; }
        internal double Angle { get; private set; }
        internal bool Pressed { get; private set; }
        internal bool Held { get; private set; }
        bool ready,leading,fallen;
        Point lastHome,lastBody,pressCenter,pressPointer,lastPointer;
        double lastAngle,lastScale=1,lastMove;
        Vector velocity;

        internal void Press(Point pointer,double now)
        {
            Pressed=true; Held=false;
            lastPointer=pressPointer=pointer; pressCenter=Center;
            velocity=new Vector(); lastMove=now;
        }
        internal void Move(Point pointer,double now)
        {
            if(!Pressed || pointer==lastPointer) return;
            if(!Held)
            {
                if((pointer-pressPointer).Length<=5) return;
                Held=true; leading=true;
            }
            double elapsed=Math.Max(.001,now-lastMove);
            Vector speed=(pointer-lastPointer)/elapsed;
            double limit=1550*lastScale;
            if(speed.Length>limit) speed*=limit/speed.Length;
            velocity+=(speed-velocity)*(1-Math.Exp(-elapsed/.045));
            Center=pressCenter+(pointer-pressPointer);
            lastPointer=pointer; lastMove=now;
        }
        internal void Release(double now)
        {
            if(!Pressed) return;
            velocity*=Math.Exp(-Math.Max(0,now-lastMove-.025)/.045);
            Pressed=false; Held=false;
        }
        internal void EndLead() { leading=false; }
        internal void SetFallenPose(Point at,double angle)
        {
            ready=true; fallen=true; leading=false;
            Center=at; Angle=angle; velocity=new Vector();
        }

        internal void Advance(Point home,double angle,double scale,Point body,bool bodyHeld,double dt)
        {
            dt=Math.Min(.15,Math.Max(0,dt));
            if(fallen)
            {
                // Ease back from the ground using the existing spring.
                lastHome=home; lastBody=body; lastAngle=angle; lastScale=scale; fallen=false;
            }
            if(!ready)
            {
                ready=true; Center=home; Angle=angle;
            }
            else if(!Pressed && leading)
            {
                // Let go in world space. The body may still be on its way here.
                double decay=Math.Exp(-9*dt);
                Center+=velocity*((1-decay)/9); velocity*=decay;
            }
            else if(!Pressed)
            {
                // Carry the authored animation exactly. Only desktop translation
                // and the residual displacement from a gesture need to catch up.
                if(!bodyHeld || scale!=lastScale)
                {
                    Center+=home-lastHome;
                    if(scale==lastScale) Center-=body-lastBody;
                    Angle+=Math.IEEERemainder(angle-lastAngle,2*Math.PI);
                }
                for(double left=dt;left>.000001;)
                {
                    double step=Math.Min(left,1.0/120); left-=step;
                    velocity+=((home-Center)*104-velocity*14)*step;
                    Center+=velocity*step;
                }
                double lean=Math.Max(-.28,Math.Min(.28,(home.X-Center.X)*.003/scale));
                double target=angle+lean;
                Angle=target+Math.IEEERemainder(Angle-target,2*Math.PI)*Math.Exp(-dt*9);
                if((home-Center).LengthSquared<.0025 && velocity.LengthSquared<.04)
                {
                    Center=home; velocity=new Vector();
                    if(Math.Abs(Angle-angle)<.0005) Angle=angle;
                }
            }
            lastHome=home; lastBody=body; lastAngle=angle; lastScale=scale;
        }

        // The opaque middle of the handle must stay reachable, even in the
        // gap of an L-shaped monitor layout. A shared monitor edge is passable.
        internal static Point Reachable(Point p,Rect work)
        {
            if(p.X<work.Left) p.X=work.Left+8;
            if(p.X>=work.Right) p.X=work.Right-8;
            if(p.Y<work.Top) p.Y=work.Top+8;
            if(p.Y>=work.Bottom) p.Y=work.Bottom-8;
            return p;
        }
        internal void KeepReachable(Rect work)
        {
            Point p=Reachable(Center,work);
            if(p.X!=Center.X) velocity.X=0;
            if(p.Y!=Center.Y) velocity.Y=0;
            Center=p;
        }
    }
}
