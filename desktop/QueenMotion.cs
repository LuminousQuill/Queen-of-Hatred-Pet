using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        const string Hip="Pelvis", Spine=Hip+"/Spine", Chest=Spine+"/Chest", Head=Chest+"/Head";
        const string Arm=Chest+"/UpperArmNear", Elbow=Arm+"/ForearmNear", FarArm=Chest+"/UpperArmFar";
        const string FarLeg=Hip+"/ThighFar", NearLeg=Hip+"/ThighNear";
        const double Tau=2*Math.PI, Rad=Math.PI/180;
        internal const double PursuitHalfStep=62;
        internal double? PursuitStridePhase;
        internal double PursuitPace;
        Point wandRest;
        double wandRestAngle;

        void AddMotionDurations()
        {
            durations.Add("Hover",2.4); durations.Add("Fly",1.6);
            durations.Add(KissTap,2.86); durations.Add(WithdrawTap,2.35);
            durations.Add(InsightCharge,9); durations.Add(InsightSalute,2.75);
            durations.Add("Land",.82);
            durations.Add("Drag",1.28); durations.Add("Walk",1.04);
            durations.Add("Look",2.4); durations.Add("WandCheck",2.8);
            durations.Add("Twirl",2.2);
            durations.Add("Curtsy",2.4); durations.Add("ToeTap",2.2);
            durations.Add("CheerBounce",1.95); durations.Add("StarPeek",2.85); durations.Add("HeadDroop",3.05);
            durations.Add("AirLookAround",3.35); durations.Add("AirSigh",3.2);
            durations.Add("StarCircle",3.2); durations.Add("HeelFlick",2.5);
            durations.Add("RibbonRehearsal",8.8); durations.Add("BeatPractice",10.2);
            durations.Add("StarMap",10.8);
            AddPaintedDuration("SkirtSalute",6.4); AddPaintedDuration("StarWish",7.6);
            AddPaintedDuration("EarListen",6.8); AddPaintedDuration("KneeFloat",8.0);
            AddPaintedDuration("BreezeGlide",7.8); AddPaintedDuration("SideSit",7.8);
            AddPaintedDuration("BrushTear",7.2); AddPaintedDuration("HeartAche",6.9);
            durations.Add(ArcanaRhythm.Clip,ArcanaRhythm.Duration);
            durations.Add(LoveShot.Clip,LoveShot.Duration);
            durations.Add(LoveShot.Scatter,LoveShot.Duration);
            durations.Add(MoodMagicReadyClip,MoodMagicReadySeconds);
            durations.Add("DimStarHold",DimStarAppearsAt+20);
            durations.Add("DimStarSurprise",DimStarSurpriseDuration);
            durations.Add("RepressHold",6); durations.Add("RepressCry",6);
            durations.Add("MoodFalter",MoodTransitionDuration); durations.Add("MoodRecover",MoodTransitionDuration);
            durations.Add(ShrugRefusalClip,RefusalDuration); durations.Add(SadRefusalClip,RefusalDuration);
            durations.Add("HeartDance",8.40);
            durations.Add(LoveHateCast.Clip,LoveHateCast.Cycle);
            durations.Add("Turn",.4); durations.Add("TurnAir",.4);
            durations.Add("FollowWandGround",1.04); durations.Add("FollowWandAir",1.8);
            durations.Add("RunStudyA",.48); durations.Add("RunStudyB",.60); durations.Add("RunStudyC",.72);
        }
        static double Smooth(double x)
        {
            x=Math.Max(0,Math.Min(1,x));
            return x*x*(3-2*x);
        }
        // A held gesture eases in, reads in silhouette, then returns to its base pose.
        static double Gesture(double u,double start,double peak,double release,double end)
        {
            return Smooth((u-start)/(peak-start))*(1-Smooth((u-release)/(end-release)));
        }
        Bone Joint(string path) { return Bones[boneIndex[path]]; }
        void Turn(string path,double degrees) { Joint(path).Angle+=degrees*Rad; }
        void Shift(double x,double y) { Joint(Hip).At+=new Vector(x,y); }
        void Staff(double x,double y,double degrees)
        {
            WandPosition+=new Vector(x,y); WandAngle+=degrees*Rad;
        }

        // Two-link IK aims the ankle at its rest position + (stride, -lift).
        // Use the forward-bending knee solution on both sides. The level shoe
        // then translates rigidly, including its painted sole below the ankle.
        void Plant(bool near,double stride,double lift)
        {
            string thighPath=near?NearLeg:FarLeg;
            string shinPath=thighPath+(near?"/ShinNear":"/ShinFar");
            Bone thigh=Joint(thighPath),shin=Joint(shinPath),foot=Joint(shinPath+(near?"/FootNear":"/FootFar"));
            Vector upper=(Vector)shin.Rest,lower=(Vector)foot.Rest;
            Vector goal=upper+lower+new Vector(stride,-lift)-(Joint(Hip).At-Joint(Hip).Rest);
            double a=upper.Length,b=lower.Length;
            double knee=Math.Acos(Math.Max(-1,Math.Min(1,(goal.LengthSquared-a*a-b*b)/(2*a*b))));
            thigh.Angle=Math.Atan2(goal.Y,goal.X)-Math.Atan2(b*Math.Sin(knee),a+b*Math.Cos(knee))-Math.Atan2(upper.Y,upper.X);
            shin.Angle=knee-(Math.Atan2(lower.Y,lower.X)-Math.Atan2(upper.Y,upper.X));
            foot.Angle=-thigh.Angle-shin.Angle;
        }

        // From the open standing pose, each foot steps inward onto its walking line.
        // Keep this offset constant through stance so the planted shoe stays put.
        void PlantStride(bool near,double stride,double lift)
        {
            Plant(near,stride+(near?-27:14),lift);
        }

        void Step(bool near,double phase,double direction,double halfStep=38,double lift=38)
        {
            // 76 art units of constant-speed stance in 0.52 s = 32.6 DIP/s.
            // Match the stance velocity at both ends of the returning swing.
            double s=phase*2;
            if(s<=1) PlantStride(near,halfStep*(1-2*s)*direction,0);
            else
            {
                s-=1;
                double arch=Math.Sin(Math.PI*s);
                PlantStride(near,halfStep*(-1-2*s+4*Smooth(s))*direction,lift*arch*arch);
            }
        }

        void RunFoot(bool near,double phase,double pace,double direction)
        {
            // A faster stride leaves a short airborne interval between contacts.
            // During contact the foot still cancels the exact desktop displacement.
            double contact=.5-.09*pace;
            double swing=Math.Max(0,(phase-contact)/(1-contact));
            double x=4*PursuitHalfStep*(contact*.5-phase+Smooth(swing));
            double arc=Math.Sin(Math.PI*swing);
            double lift=arc*arc*(38+45*pace)*(1+.25*Math.Sin(Tau*swing));
            PlantStride(near,x*direction,lift);
            double roll=pace*arc*arc*(18-28*swing);
            Turn(near?NearLeg+"/ShinNear/FootNear":FarLeg+"/ShinFar/FootFar",roll);
        }

        void RunAfterWand(double stride,double pace,double direction)
        {
            double beat=Tau*stride, step=2*beat;
            // Sink over the planted shoe, then rise through push-off. The apex is
            // just before the next contact, so descent continues across touchdown.
            double landing=(2*stride+.12)%1;
            double load=landing<.40?Smooth(landing/.40):1-Smooth((landing-.40)/.60);
            Shift(3*pace*Math.Sin(beat-.25),14+pace*(25*load-7.5));
            RunFoot(true,stride,pace,direction);
            RunFoot(false,(stride+.5)%1,pace,direction);
            double lean=4+pace*(6+3*load), chest=pace*(2*Math.Cos(beat-.20)+load);
            Turn(Spine,lean); Turn(Chest,chest);
            Turn(Head,-.72*lean-.7*chest-pace*1.3*Math.Cos(step-2.1));
            // Lower the open hand from its palm-up idle pose. Its elbow leads
            // the swing, with a smaller, later rotation at the wrist.
            double armBeat=beat+.13*Math.Sin(step-.55);
            double shoulder=-8+7*pace*Math.Cos(armBeat-.10);
            double forearm=53+pace*(5+7*Math.Cos(armBeat-.44));
            Turn(Arm,shoulder); Turn(Elbow,forearm-shoulder);
            Turn(Elbow+"/HandNear",6+2*pace*Math.Cos(armBeat-.70));
            double backSwing=-6.5*pace*Math.Cos(armBeat-.22);
            Turn(FarArm,backSwing); Turn(FarArm+"/ForearmFar",-pace*(5+2*Math.Cos(armBeat-.55)));
            Turn(Hip+"/Skirt",pace*(4+4*Math.Cos(step-2.15)+1.2*Math.Cos(beat-.5)));
            Turn(Head+"/HairFar",pace*(6+3.5*Math.Cos(step-2.55)));
            Turn(Head+"/HairNear",pace*(3+2.5*Math.Cos(step-2.85)));
        }

        void HoverPose(double phase,double amount)
        {
            HoverLegs(phase,amount);
            double wave=Math.Sin(phase),lag=Math.Sin(phase-.7);
            Turn(Spine,(-3+2*wave)*amount); Turn(Chest,2.6*Math.Cos(phase)*amount);
            Turn(Head,(4-3*Math.Sin(phase-.24))*amount);
            Turn(Arm,(-12+5*Math.Sin(phase-.18))*amount); Turn(Elbow,(-7-6*lag)*amount);
            Turn(FarArm,(8-4*lag)*amount); Turn(Elbow+"/HandNear",4*Math.Sin(phase-.96)*amount);
            Turn(Head+"/HairFar",(6+6*Math.Sin(phase-1.1))*amount); Turn(Head+"/HairNear",(-4-5*lag)*amount);
            Turn(Hip+"/Skirt",(-2+4*Math.Sin(phase-.35))*amount);
            Staff(15*Math.Cos(phase-.8)*amount,(-70+22*Math.Sin(phase-.95))*amount,(5+7*Math.Sin(phase-1.23))*amount);
        }
        void HoverLegs(double phase,double amount)
        {
            double wave=Math.Sin(phase),lag=Math.Sin(phase-.7),knee=Math.Sin(phase+.55);
            Shift(6*Math.Sin(phase+.3)*amount,(-53+16*wave)*amount);
            Turn(FarLeg,(-12+6*knee)*amount); Turn(FarLeg+"/ShinFar",(34-8*wave)*amount);
            Turn(FarLeg+"/ShinFar/FootFar",(-11+6*lag)*amount);
            Turn(NearLeg,(-21-6*knee)*amount); Turn(NearLeg+"/ShinNear",(46+8*wave)*amount);
            Turn(NearLeg+"/ShinNear/FootNear",(-12-7*Math.Sin(phase-.5))*amount);
        }

        void PoseMotion(double time,double direction)
        {
            WandPosition=wandRest; WandAngle=wandRestAngle;
            if(IsInsightPose) {
                double sway=Math.Sin(time*Tau/4.5);
                Staff(132+5*sway,-52+7*sway,-5-FacingTarget*(24+4*sway));
                return;
            }
            if(IsTouchReaction) { PoseTouch(time); return; }
            if(IsPressurePose) { PosePressure(time); return; }
            if(IsDimStarPose) { PoseDimStar(time); return; }
            if(IsMagicRefusal) { PoseMagicRefusal(time); return; }
            if(IsMoodTransition) { PoseMoodTransition(time); return; }
            if(IsMoodMagicReady) { PoseMoodMagicReady(time); return; }
            if(LowRestPose) { PoseLowSpirits(time,direction); return; }
            if(IsPaintedGesture) { PosePaintedWand(time); return; }
            double u=time/Duration;
            if(IsRunStudy) { PoseRunStudy(u-Math.Floor(u),direction); return; }
            if(Clip=="Hover" || Clip=="Fly" || Clip=="Walk" || Clip=="Drag" ||
               Clip=="FollowWandGround" || Clip=="FollowWandAir") u-=Math.Floor(u);
            else u=Math.Max(0,Math.Min(1,u));
            double p=Tau*u,wave=Math.Sin(p),lag=Math.Sin(p-.65);
            switch(Clip)
            {
                case ArcanaRhythm.Clip: PoseRhythmStaff(time); break;
                case LoveShot.Scatter:
                case LoveShot.Clip: PoseLoveShot(time); break;
                case LoveHateCast.Clip:
                    if(!OnRestingWand) PoseLoveHate(time);
                    break;
                case "HeartDance":
                    PoseHeartDance(time);
                    break;
                case "TurnAir":
                    HoverPose(Tau*time/durations["Hover"],1);
                    break;
                case "FollowWandGround":
                    RunAfterWand(PursuitStridePhase??u,PursuitStridePhase.HasValue?PursuitPace:1,direction);
                    break;
                case "FollowWandAir":
                    HoverPose(p,1);
                    Turn(FarLeg,11); Turn(FarLeg+"/ShinFar",14);
                    Turn(NearLeg,-7); Turn(NearLeg+"/ShinNear",10);
                    // Lead from the chest, lift the elbow and open the palm
                    // toward the escaping star while the other arm trails.
                    Turn(Spine,10+2*wave); Turn(Head,-5+3*lag);
                    Turn(Arm,-52-6*wave); Turn(Elbow,38+5*lag);
                    Turn(Elbow+"/HandNear",-12-6*lag);
                    Turn(FarArm,-17+4*wave); Turn(Hip+"/Skirt",5+3*lag);
                    Turn(Head+"/HairFar",8+3*lag); Turn(Head+"/HairNear",5+2*wave);
                    Staff(68+18*wave,-42+12*lag,16+6*wave);
                    break;
                case "Walk":
                    Shift(0,16+4*Math.Cos(2*p));
                    Step(true,u,direction); Step(false,(u+.5)%1,direction);
                    Turn(Spine,3*direction); Turn(Chest,3*wave); Turn(Head,-2*wave);
                    Turn(Arm,12*Math.Cos(p)*direction); Turn(Elbow,-5-4*wave);
                    Turn(FarArm,-14*Math.Cos(p)*direction);
                    Turn(Hip+"/Skirt",5*lag); Turn(Head+"/HairFar",2.8*Math.Sin(2*p-.7));
                    Turn(Head+"/HairNear",-2*Math.Sin(2*p-.4));
                    Staff(10*lag,7*Math.Cos(2*p-.6),4*lag);
                    break;
                case "Land":
                    double air=1-Smooth(u/.59);
                    double squat=Gesture(u,.47,.69,.71,1);
                    Shift(0,37*squat); Plant(true,0,0); Plant(false,0,0);
                    Turn(Spine,6*squat); Turn(Arm,-14*squat); Turn(Elbow,-6*squat);
                    Turn(Hip+"/Skirt",-6*squat); Turn(Head+"/HairNear",7*squat);
                    Staff(-8*squat,32*squat,-7*squat);
                    HoverPose(0,air);
                    break;
                case "Hover":
                    HoverPose(Tau*(time+hoverOffset)/Duration,1); Blink=u>.68 && u<.73;
                    break;
                case "Fly":
                    HoverPose(p,1);
                    Turn(Spine,10*direction); Turn(Head,-6*direction);
                    Turn(FarLeg,7*direction); Turn(NearLeg,5*direction);
                    Turn(Arm,-13*direction); Turn(Elbow,-6);
                    Turn(Hip+"/Skirt",7*direction); Turn(Head+"/HairFar",13*direction);
                    Turn(Head+"/HairNear",10*direction);
                    Staff(54*direction,-8-8*wave,15*direction);
                    break;
                case "Drag":
                    Shift(9*wave,-4+5*Math.Cos(2*p)); Turn(Spine,-5*wave); Turn(Head,3*lag);
                    Turn(Arm,-23-5*wave); Turn(Elbow,-14+6*lag); Turn(FarArm,19+4*wave);
                    Turn(FarLeg,-7+7*wave); Turn(FarLeg+"/ShinFar",21-6*lag);
                    Turn(NearLeg,-11-6*wave); Turn(NearLeg+"/ShinNear",31+7*lag);
                    Turn(Hip+"/Skirt",5*lag); Turn(Head+"/HairFar",7*Math.Sin(p-1));
                    Turn(Head+"/HairNear",-4*lag); Staff(20*lag,-36+10*Math.Cos(2*p),-9+9*lag);
                    break;
                case "Look":
                    double left=Gesture(u,0,.18,.33,.56),right=Gesture(u,.37,.62,.77,1);
                    Turn(Spine,-4*left+5*right); Turn(Head,-10*left+12*right);
                    Turn(FarArm,8*left); Turn(Elbow,-15*right);
                    Turn(Hip+"/Skirt",3*(left-right)); Turn(Head+"/HairNear",5*left-7*right);
                    Staff(16*right,-16*right,-8*right); Blink=u>.44 && u<.49;
                    break;
                case "WandCheck":
                    double inspect=Gesture(u,0,.30,.70,1),tap=Gesture(u,.37,.47,.5,.68);
                    Turn(Spine,5*inspect); Turn(Head,11*inspect); Turn(Arm,-17*inspect);
                    Turn(Elbow,-17*inspect-9*tap); Turn(Head+"/HairFar",-7*inspect);
                    Turn(Hip+"/Skirt",-3*inspect);
                    Staff(-106*inspect-10*tap,30*inspect,-22*inspect+6*tap);
                    break;
                case "CheerBounce": PoseCheerBounce(u); break;
                case "StarPeek": PoseStarPeek(u); break;
                case "HeadDroop": PoseHeadDroop(u); break;
                case "AirLookAround": HoverPose(Tau*(time+hoverOffset)/durations["Hover"],1); PoseAirLookAround(u); break;
                case "AirSigh": HoverPose(Tau*(time+hoverOffset)/durations["Hover"],1); PoseAirSigh(u); break;
                case "RibbonRehearsal": PoseRibbonRehearsal(u); break;
                case "BeatPractice": PoseBeatPractice(u); break;
                case "StarMap": HoverPose(Tau*(time+hoverOffset)/durations["Hover"],1); PoseStarMap(u); break;
                case "Curtsy":
                    double bow=Gesture(u,.09,.44,.55,.96),open=Gesture(u,.01,.22,.63,1);
                    Shift(-6*bow,56*bow); Plant(true,0,0); Plant(false,0,0);
                    Turn(Spine,10*bow); Turn(Head,8*Gesture(u,.15,.49,.57,.91));
                    Turn(FarArm,13*open); Turn(Arm,9*open); Turn(Elbow,15*open);
                    Turn(Hip+"/Skirt",-5*open); Turn(Head+"/HairFar",-7*bow);
                    Staff(8*open,22*bow,-9*bow); Blink=u>.42 && u<.51;
                    break;
                case "ToeTap":
                    double poised=Gesture(u,.01,.21,.76,.98);
                    double footBeat=Gesture(u,.14,.27,.29,.41)+.78*Gesture(u,.45,.58,.60,.73);
                    Shift(-9*poised,9*poised); Plant(false,0,0); Plant(true,25*poised,7*poised+32*footBeat);
                    Turn(NearLeg+"/ShinNear/FootNear",8*poised+7*footBeat);
                    Turn(Chest,-4*poised); Turn(Head,7*poised+3*footBeat);
                    Turn(FarArm,6*poised); Turn(Elbow,-9*poised+4*footBeat);
                    Turn(Hip+"/Skirt",3*footBeat); Staff(-9*poised,-12*footBeat,4*footBeat);
                    break;
                case "StarCircle":
                    HoverPose(Tau*(time+hoverOffset)/durations["Hover"],1);
                    double raise=Gesture(u,.01,.23,.77,.99),circle=Tau*Smooth((u-.18)/.64);
                    double across=Math.Sin(circle),above=1-Math.Cos(circle);
                    Turn(Arm,-24*raise-7*above); Turn(Elbow,-13*raise+9*across);
                    Turn(Elbow+"/HandNear",-8*across); Turn(Chest,4*across);
                    Turn(Head,-3*raise-3*above); Turn(Hip+"/Skirt",-3*across);
                    Staff(80*across,-32*raise-64*above,-8*raise+12*across);
                    break;
                case "HeelFlick":
                    HoverPose(Tau*(time+hoverOffset)/durations["Hover"],1);
                    double first=Gesture(u,.03,.26,.31,.56),second=Gesture(u,.38,.65,.69,.97);
                    Turn(FarLeg,-8*first); Turn(FarLeg+"/ShinFar",26*first);
                    Turn(NearLeg,-10*second); Turn(NearLeg+"/ShinNear",30*second);
                    Turn(Spine,5*first-6*second); Turn(Head,-4*first+4*second);
                    Turn(FarArm,12*second); Turn(Arm,-14*first); Turn(Elbow,-9*first+5*second);
                    Turn(Hip+"/Skirt",-6*first+6*second); Turn(Head+"/HairNear",5*second);
                    Staff(18*(first-second),-12*(first+second),7*(second-first));
                    break;
                case "Twirl":
                    HoverPose(p,1);
                    double sweep=Gesture(u,.03,.32,.64,.98);
                    Turn(Chest,-8*sweep); Turn(Head,5*sweep); Turn(Arm,-25*sweep);
                    Turn(Elbow,-23*sweep); Turn(FarArm,15*sweep);
                    Turn(NearLeg,-7*sweep); Turn(NearLeg+"/ShinNear",11*sweep);
                    Turn(Head+"/HairFar",9*sweep); Turn(Hip+"/Skirt",-8*sweep);
                    Staff(39*sweep,-54*sweep,360*Smooth((u-.12)/.73));
                    Smile=u>.22 && u<.76;
                    break;
            }
        }
    }
}
