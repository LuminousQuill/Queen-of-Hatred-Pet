using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        bool pursuingWand, wandWasHeld;
        double reactAt, settledFor;

        double SupportAt(Point position)
        {
            var screen=ScreenAt(position+Sole*PetScale);
            return NearbyGround(position,screen,ScreenRect(screen.Bounds),ScreenRect(screen.WorkingArea),true);
        }
        void FollowWand(double now,double dt)
        {
            bool held=WandHeld;
            if(!pursuingWand || (held && !wandWasHeld))
            {
                pursuingWand=true;
                reactAt=now+.22; settledFor=0;
                art.Rig.PursuitStridePhase=0;
                art.Rig.PursuitPace=0;
                // A grab of the separate staff takes over from a previous body release.
                motion.State=DragMotion.Phase.Rest; motion.Velocity=new Vector(); dropped=false;
            }
            wandWasHeld=held;

            Point target=ReachablePosition(WandLeadTarget);
            double floor=SupportAt(target);
            bool targetGrounded=!double.IsNaN(floor);
            if(targetGrounded) target.Y=floor-Sole.Y*PetScale;
            Vector remaining=target-motion.Position;
            grounded=targetGrounded && Math.Abs(remaining.Y)<=1.5*PetScale &&
                Math.Abs(floor-SupportAt(motion.Position))<=1;

            int look=WandLookDirection;
            if(Turning && !automaticClip && turnDirection==look)
            {
                if(now-clipAt<art.Rig.Duration)
                {
                    // Keep the turn clock running when the staff crosses the floor band.
                    art.Rig.Clip=grounded?"Turn":"TurnAir";
                    return;
                }
            }
            else if(StartTurn(look,false)) return;

            string clip=grounded?"FollowWandGround":"FollowWandAir";
            if(art.Rig.Clip!=clip) Play(clip);
            art.TravelDirection=look;
            if(now<reactAt) return;

            double gap=remaining.Length;
            bool low=art.Rig.Mood==MoodGrade.Poor;
            double attraction=3.8*(low && !grounded?QueenRig.LowAirSpeedRatio:1);
            double step=(gap+24*PetScale)*(1-Math.Exp(-attraction*dt));
            if(grounded) step=Math.Min(step,(low?art.Rig.LowWalkSpeed:126)*PetScale*dt);
            double startX=motion.Position.X;
            if(gap<=step) motion.Position=target;
            else motion.Position+=remaining*(step/gap);
            if(grounded)
            {
                // The planted shoe offsets exactly the distance the window travelled.
                double stride=art.Rig.PursuitStridePhase.Value;
                double speed=dt>0?Math.Abs(motion.Position.X-startX)/(126*PetScale*dt):0;
                art.Rig.PursuitPace+=(Math.Min(1,speed)-art.Rig.PursuitPace)*(1-Math.Exp(-14*dt));
                double cycle=(low?art.Rig.LowStride:4*QueenRig.PursuitHalfStep*art.Rig.RootScale.X)*PetScale;
                stride+=(motion.Position.X-startX)*look/cycle;
                if(gap<.05*PetScale)
                    stride+=Limit(Math.Round(stride*2)/2-stride,-dt*1.8,dt*1.8);
                art.Rig.PursuitStridePhase=stride-Math.Floor(stride);
            }
            settledFor=!held && gap<=3*PetScale?settledFor+dt:0;
            if(settledFor>=.12)
            {
                motion.Position=target;
                grounded=targetGrounded;
                FinishWandLead();
                StopWandPursuit();
            }
        }
        void StopWandPursuit()
        {
            if(!pursuingWand) return;
            pursuingWand=false;
            art.Rig.PursuitStridePhase=null;
            travelIn=Math.Max(travelIn,1.2);
            actionIn=Math.Max(actionIn,1.2);
            if(art.Rig.Clip=="FollowWandGround" || art.Rig.Clip=="FollowWandAir" || (Turning && !automaticClip))
                Play(BaseClip);
        }
    }
}
