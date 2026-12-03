using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed class DragMotion
    {
        internal enum Phase { Rest, Pressed, Held, Released }
        internal Phase State;
        internal Point Position;
        internal Vector Velocity;
        internal double Lift, Follow;
        Point down, start, target;
        double quiet, heldHeight;

        public void Translate(Vector offset)
        {
            Position+=offset; start+=offset; target+=offset;
        }
        public void Press(Point p)
        {
            start=target=Position;
            down=p; Velocity=new Vector(); quiet=0; State=Phase.Pressed;
        }
        public void Move(Point p)
        {
            if(State!=Phase.Pressed && State!=Phase.Held) return;
            var travel=p-down;
            if(State==Phase.Pressed && travel.Length<5) return;
            State=Phase.Held;
            Point next=start+travel;
            if((next-target).LengthSquared>.00001) quiet=0;
            target=next;
        }
        public bool Release()
        {
            bool click=State==Phase.Pressed;
            if(State==Phase.Held) {State=Phase.Released; heldHeight=Lift;}
            else if(click) State=Phase.Rest;
            return click;
        }
        static double Smooth(double low,double high,double value)
        {
            double u=Math.Max(0,Math.Min(1,(value-low)/(high-low)));
            return u*u*(3-2*u);
        }
        public void Advance(double elapsed)
        {
            for(double left=Math.Min(elapsed,.12);left>.000001;)
            {
                double dt=Math.Min(left,1.0/120); left-=dt;
                if(State==Phase.Held)
                {
                    quiet+=dt;
                    double settle=Smooth(.055,.16,quiet);
                    var accel=(target-Position)*(205+65*settle)-Velocity*(20+12*settle);
                    double length=accel.Length;
                    if(length>5300) accel*=5300/length;
                    Velocity+=accel*dt; Position+=Velocity*dt;
                }
                else if(State==Phase.Released)
                {
                    const double damping=44;
                    double decay=Math.Exp(-damping*dt);
                    Position+=Velocity*((1-decay)/damping); Velocity*=decay;
                    if(Velocity.Length<1.4) {Velocity=new Vector(); State=Phase.Rest;}
                }
                double height=State==Phase.Held?7:State==Phase.Released?heldHeight*Smooth(8,165,Velocity.Length):0;
                Lift+=(height-Lift)*(1-Math.Exp(-19*dt));
                double lean=Math.Max(-1,Math.Min(1,Velocity.X/1100));
                Follow+=(lean-Follow)*(1-Math.Exp(-10.5*dt));
            }
        }
    }
}
