using System;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        internal const double MoodTransitionDuration=1.60;
        internal bool MoodActionInAir;
        internal bool IsMoodTransition { get { return Clip=="MoodRecover" || Clip=="MoodFalter"; } }

        void PoseMoodTransition(double t)
        {
            bool recovering=Clip=="MoodRecover";
            // Recovery leads with the head. During the fall the hand gives way
            // first, then the shoulders and finally the centre of mass.
            double head=recovering?1-Smooth((t-.49)/.48):Smooth((t-.40)/.48);
            double body=recovering?1-Smooth((t-.60)/.62):Smooth((t-.52)/.62);
            double hand=recovering?1-Smooth((t-.67)/.62):Smooth((t-.18)/.96);
            double settle=recovering?1-Smooth((t-.72)/.88):Smooth((t-.56)/1.04);
            double accent=recovering?Gesture(t,.55,.83,.89,1.32):Gesture(t,.51,.92,1.03,1.46);
            double hair=recovering?Gesture(t,.70,.98,1.06,1.58):Gesture(t,.70,1.06,1.16,1.59);
            double trail=Math.Sin(-.65);
            if(MoodActionInAir)
            {
                // Blend the two hover stances, then give the near and far
                // knees different accents while preserving both tucked feet.
                HoverLegs(0,1-.18*settle);
                Shift((recovering?-5:5)*accent,(recovering?-9:10)*accent);
                Turn(FarLeg,9*settle+(recovering?2:5)*accent);
                Turn(FarLeg+"/ShinFar",-7*settle+(recovering?3:-4)*accent);
                Turn(NearLeg,-5*settle-(recovering?8:4)*accent);
                Turn(NearLeg+"/ShinNear",5*settle+(recovering?11:9)*accent);
                Turn(NearLeg+"/ShinNear/FootNear",-4*accent);

                Turn(Spine,-3*(1-body));
                Turn(Chest,2.6*(1-body));
                Turn(Head,(4-3*Math.Sin(-.24))*(1-head));
                Turn(Arm,(-12+5*Math.Sin(-.18))*(1-hand));
                Turn(Elbow,(-7+6*Math.Sin(.7))*(1-hand));
                Turn(FarArm,(8+4*Math.Sin(.7))*(1-hand));
                Turn(Elbow+"/HandNear",4*Math.Sin(-.96)*(1-hand));
                Turn(Head+"/HairFar",(6+6*Math.Sin(-1.1))*(1-settle));
                Turn(Head+"/HairNear",(-4+5*Math.Sin(.7))*(1-settle));
                Turn(Hip+"/Skirt",(-2+4*Math.Sin(-.35))*(1-settle));
                Staff(15*Math.Cos(-.8)*(1-hand),(-70+22*Math.Sin(-.95))*(1-body),
                    (5+7*Math.Sin(-1.23))*(1-hand));
            }
            else
            {
                Shift((recovering?-4:5)*accent,15*body+(recovering?0:5)*accent);
                Plant(true,0,0);
                Plant(false,0,0);
                // Idle's opening wand key is an absolute position.
                double open=1-hand;
                foreach(var track in clips["Idle"])
                {
                    if(track.Node!="Wand") continue;
                    if(track.Field=="rotation") WandAngle+=(track.Sample(0)-wandRestAngle)*open;
                    else Staff((track.Sample(0)-wandRest.X)*open,(track.Sample(0,1)-wandRest.Y)*open,0);
                }
            }

            Turn(Spine,7*body+(recovering?-2:2)*accent);
            Turn(Chest,(3.8+.8*trail)*body+(recovering?-3:1)*accent);
            Turn(Head,(9+1.8*trail)*head+(recovering?-4:4)*accent);
            Turn(Arm,8*hand+(recovering?-4:2)*accent);
            Turn(Elbow,49*hand);
            Turn(Elbow+"/HandNear",(7+1.3*trail)*hand+(recovering?-6:7)*accent);
            Turn(FarArm,-8*hand+(recovering?4:-2)*accent);
            Turn(FarArm+"/ForearmFar",-5*hand);
            Turn(Head+"/HairFar",(-5+2.6*trail)*settle+(recovering?4:-3)*hair);
            Turn(Head+"/HairNear",(-3+1.7*Math.Sin(-.95))*settle+(recovering?3:-2)*hair);
            Turn(Hip+"/Skirt",1.3*trail*settle+2*hair);
            Staff((8+3*trail)*hand+(recovering?-5:4)*accent,(MoodActionInAir?-47:14)*body,
                (-5+2*trail)*hand);
        }
    }

    sealed partial class QueenFace
    {
        internal void MoodTransition(string clip,double t)
        {
            bool recovering=clip=="MoodRecover";
            double change=recovering?.54:.86;
            double blink=Gesture(t-change+.10,.075,.125,.21);
            bool wistful=recovering?t<change:t>=change;
            if(wistful)
            {
                PoseFace(blink,blink,1,FaceMood.Wistful);
                return;
            }

            // Paint the neutral mouth before and after the blink. Catch the
            // gaze before the shoulders move and release it into the new pose.
            double looking=recovering?Gesture(t-.51,.14,.26,.86):Gesture(t-.12,.27,.68,.75);
            PoseFace(blink,blink,0,FaceMood.Cheer,0,(recovering?.5:-.55)*looking,
                (recovering?.5:-.8)*looking);
        }
    }
}


