using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        readonly double pivotX;
        double facing=1,startFacing=1,turnAt,facingClock;
        double staffSide=1,staffStart=1,staffTurnTime;
        int facingTarget=1;
        string facingClip;
        internal double Facing { get { return facing; } }
        internal int FacingTarget { get { return facingTarget; } }

        internal void SetFacing(int direction)
        {
            if(direction==0 || Math.Sign(direction)==facingTarget) return;
            facingTarget=Math.Sign(direction);
            startFacing=facing; turnAt=facingClock;
            staffStart=staffSide; staffTurnTime=0;
        }

        internal void UpdateFacing(double time)
        {
            string clockClip=Clip=="TurnAir"?"Turn":Clip;
            if(staffSide!=facingTarget)
            {
                staffTurnTime+=clockClip==facingClip && time>=facingClock?time-facingClock:time;
                double travel=Smooth((staffTurnTime-.21)/.42);
                staffSide=staffStart+(facingTarget-staffStart)*travel;
            }
            if(clockClip!=facingClip || time<facingClock)
            {
                startFacing=facing; turnAt=0; facingClip=clockClip;
            }
            facingClock=time;
            if(facing==facingTarget) return;
            double duration=Clip=="Turn" || Clip=="TurnAir"?Duration:.24;
            double u=Math.Max(0,Math.Min(1,(time-turnAt)/duration));
            double mix=(1-Math.Cos(Math.PI*u))*.5;
            facing=startFacing+(facingTarget-startFacing)*mix;
        }

        // A narrow edge is still visible and can receive a click at half-turn.
        Point ProjectPaper(Point p)
        {
            double width=Math.Abs(facing)<.0125?(facing<0?-.0125:.0125):facing;
            return new Point(pivotX+(p.X-pivotX)*width,p.Y);
        }

        Point StaffHome(Point center)
        {
            center.X=pivotX+(center.X-pivotX)*staffSide;
            return center;
        }
    }
}
