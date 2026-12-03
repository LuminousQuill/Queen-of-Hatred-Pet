using System;

namespace MagicGirlLove
{
    enum MoodGrade { Poor, Fair, Good }

    sealed partial class QueenRig
    {
        internal const int MoodCapacity=22, InitialMoodBoxes=15;
        internal int MoodBoxes=InitialMoodBoxes;
        internal MoodGrade Mood { get { return MoodBoxes<10?MoodGrade.Poor:MoodBoxes<16?MoodGrade.Fair:MoodGrade.Good; } }
        internal bool LowRestPose
        {
            get { return Mood==MoodGrade.Poor && (Clip=="Idle" || Clip=="Walk" || Clip=="Hover" || Clip=="Fly"
                || Clip=="Turn" || Clip=="TurnAir" || Clip=="FollowWandGround" || Clip=="FollowWandAir"); }
        }
        const double LowWalkCycle=1.48, LowHalfStep=32, LowHoverCycle=3.6;
        internal const double LowAirSpeedRatio=.60;
        internal double LowStride { get { return 4*LowHalfStep*RootScale.X; } }
        internal double LowWalkSpeed { get { return LowStride/LowWalkCycle; } }
        bool LowAirPose(string clip)
        {
            return Mood==MoodGrade.Poor && (clip=="Hover" || clip=="TurnAir" || clip=="Fly" || clip=="FollowWandAir"
                || (clip==MoodMagicReadyClip && MoodActionInAir));
        }
        double LowCycle
        {
            get {
                if(Clip=="Walk" || Clip=="FollowWandGround") return LowWalkCycle;
                if(Clip=="Turn" || Clip=="TurnAir") return durations[Clip];
                return Clip=="Idle"?4.2:LowHoverCycle;
            }
        }

        void PoseLowSpirits(double t,double direction)
        {
            bool walking=Clip=="Walk" || Clip=="FollowWandGround";
            bool airborne=LowAirPose(Clip);
            double phase=walking && Clip=="FollowWandGround" && PursuitStridePhase.HasValue
                ?PursuitStridePhase.Value:airborne?(t+hoverOffset)/LowHoverCycle:t/(walking?LowWalkCycle:4.2);
            phase-=Math.Floor(phase);
            double p=Tau*phase, sway=Math.Sin(p),trail=Math.Sin(p-.65);
            if(walking)
            {
                Shift(0,22+3*Math.Cos(2*p));
                Step(true,phase,direction,LowHalfStep,17); Step(false,(phase+.5)%1,direction,LowHalfStep,17);
            }
            else if(airborne)
            {
                // One knee hangs lower; both feet stay tucked throughout the float.
                HoverLegs(p,.82); Turn(FarLeg,9); Turn(FarLeg+"/ShinFar",-7);
                Turn(NearLeg,-5); Turn(NearLeg+"/ShinNear",5);
            }
            else
            {
                Shift(0,15+4*sway); Plant(true,0,0); Plant(false,0,0);
            }
            double beat=walking?Math.Cos(p)*direction:0;
            Turn(Spine,7+1.6*sway); Turn(Chest,3.8+.8*trail);
            Turn(Head,9+1.8*trail); Turn(Arm,8+3*beat);
            Turn(Elbow,49-3*beat); Turn(Elbow+"/HandNear",7+1.3*trail);
            Turn(FarArm,-8-4*beat); Turn(FarArm+"/ForearmFar",-5+1.8*sway);
            Turn(Head+"/HairFar",-5+2.6*trail); Turn(Head+"/HairNear",-3+1.7*Math.Sin(p-.95));
            Turn(Hip+"/Skirt",1.3*trail);
            Staff(8+3*trail,(airborne?-47:14)+4*sway,-5+2*trail);
        }
    }
}
