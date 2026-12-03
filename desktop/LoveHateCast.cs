using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;

namespace MagicGirlLove
{
    enum CastStage { Chant, ChargeOne, ChargeTwo, ChargeThree, HeartPose, Fire, CatchBreath }

    // The choreography uses one continuous clock. Only the entrances of the seals
    // and the release use stage time, so a caller can hold any charging loop.
    sealed class LoveHateCast
    {
        internal const string Clip="LoveHate";
        internal const double Cycle=4.20, PoseDuration=3.80, ReleaseDuration=8.40;
        internal const double BeamStart=2.80, BeamRelease=6.35, BeamEnd=7.30;
        internal const double CatchBreathDuration=10;
        // Leave room for the three spoken incantations and their reverb tails.
        static readonly double[] demoHolds={3.20,8.90,10.40,12.10};
        internal double ChargeHoldAge(double time) { return Age(time)-demoHolds[(int)Stage]; }
        readonly double[] entered=new double[(int)CastStage.CatchBreath+1];
        bool automatic;
        internal bool FullScore { get; private set; }
        internal CastStage Stage { get; private set; }
        internal void Begin(bool timed)
        {
            Stage=CastStage.Chant; automatic=FullScore=timed; Array.Clear(entered,0,entered.Length);
        }
        internal void Advance(double time)
        {
            if(Stage>=CastStage.HeartPose) return;
            FullScore=false;
            EnterNext(time);
        }
        void EnterNext(double time)
        {
            Stage++; entered[(int)Stage]=time;
        }
        internal double Age(double time) { return time-entered[(int)Stage]; }
        internal double PoseStart
        {
            get { return Stage==CastStage.Chant?0:Stage==CastStage.CatchBreath?entered[(int)Stage]:
                entered[(int)(Stage<CastStage.HeartPose?CastStage.ChargeOne:CastStage.HeartPose)]; }
        }
        internal bool Update(double time)
        {
            while(automatic && Stage<CastStage.HeartPose && Age(time)>=demoHolds[(int)Stage])
                EnterNext(entered[(int)Stage]+demoHolds[(int)Stage]);
            if(Stage==CastStage.HeartPose && Age(time)>=PoseDuration)
            {
                entered[(int)CastStage.Fire]=entered[(int)CastStage.HeartPose]+PoseDuration;
                Stage=CastStage.Fire;
            }
            return Stage==CastStage.Fire && Age(time)>=ReleaseDuration;
        }
        internal bool UpdateActor(double time)
        {
            if(Update(time)) EnterNext(entered[(int)CastStage.Fire]+ReleaseDuration);
            return Stage==CastStage.CatchBreath && Age(time)>=CatchBreathDuration;
        }
        internal double Rise(CastStage stage,double time,double span)
        {
            if(Stage<stage) return 0;
            double u=Math.Max(0,Math.Min(1,(time-entered[(int)stage])/(1.55*span)));
            return u*u*(3-2*u);
        }
    }

    sealed partial class QueenRig
    {
        internal readonly LoveHateCast LoveHate=new LoveHateCast();
        // Decode the embedded art and bind its meshes before the first live pose.
        readonly Task<CastSkeleton[]> castRigs=Task.Run(()=>new[]{
            CastSkeleton.Bind(0),CastSkeleton.Bind(1),CastSkeleton.Bind(2)});
        CastSkeleton castBody;
        internal const string InsightCharge="InsightCharge",InsightSalute="InsightSalute";
        internal bool IsInsightPose { get { return Clip==InsightCharge || Clip==InsightSalute; } }
        CastStage FigureStage { get {
            if(Clip==InsightCharge) return CastStage.Chant; // Upright silhouette with both palms open.
            return Clip==InsightSalute?CastStage.HeartPose:LoveHate.Stage;
        } }

        internal Point CastAnchor(int direction)
        {
            Point rest=Joint(Chest).Origin+new Vector(50,-94);
            return new Point(Root.X+(pivotX+direction*(rest.X-pivotX))*RootScale.X,Root.Y+rest.Y*RootScale.Y+4);
        }

        List<Skin> CastingLayers()
        {
            if(OnRestingWand) return RestingRider.Layers;
            var stage=FigureStage;
            int key=stage==CastStage.Chant?0:stage<CastStage.HeartPose?1:2;
            castBody=castRigs.GetAwaiter().GetResult()[key];
            return castBody.Layers;
        }

        void PoseCastFigure(List<Skin> layers,double t)
        {
            if(OnRestingWand) { PoseRestingRider(LoveHate.Age(t)); return; }
            bool insight=IsInsightPose;
            CastStage stage=FigureStage;
            double phase=Tau*t/LoveHateCast.Cycle,breath=Math.Sin(phase),trail=Math.Sin(phase-.78);
            double u=t/LoveHateCast.Cycle-Math.Floor(t/LoveHateCast.Cycle);
            double lift=18*Smooth(t/.38)+4.1*breath, drift=1.8*Math.Sin(phase-.4);
            bool salute=stage>=CastStage.HeartPose;
            if(stage==CastStage.Chant)
            {
                // The ribcage leads the breath; the palms open on the exhale.
                double open=Math.Sin(phase-.52);
                castBody.Tilt(CastJoint.Pelvis,.9*trail);
                castBody.Tilt(CastJoint.Spine,-2.3*breath);
                castBody.Tilt(CastJoint.Head,2.7*open+1);
                castBody.Chain(CastJoint.GoldArm,-3.8*breath,-5.1*open,3.2*open);
                castBody.Chain(CastJoint.PinkArm,-3*open,-4.5*trail,2.3*trail);
                castBody.Chain(CastJoint.BackHip,-3.4-3.3*trail,6+4*open,-1.5*open);
                castBody.Chain(CastJoint.FrontHip,2+2*open,-2.6*trail,1.6*trail);
                castBody.Tilt(CastJoint.Skirt,-2.3*trail);
                castBody.Tilt(CastJoint.Hair,2*open);
                castBody.Tilt(CastJoint.HairTip,4.6*Math.Sin(phase-1.18));
            }
            else if(!salute)
            {
                double two=LoveHate.Rise(CastStage.ChargeTwo,t,.36);
                double three=LoveHate.Rise(CastStage.ChargeThree,t,.44);
                // One palm press, alternating pushes, then a braced two-handed drive.
                double press=2*Gesture(u,.08,.38,.49,.89)-1;
                double thirdCycle=LoveHate.Age(t)/LoveHateCast.Cycle;
                thirdCycle-=Math.Floor(thirdCycle);
                double drive=2*Gesture(thirdCycle,.11,.38,.435,.88)-1;
                double effort=press+(drive-press)*three;
                double chestDrive=2*Gesture(thirdCycle,.16,.425,.495,.94)-1;
                double chestEffort=press+(chestDrive-press)*three;
                double alternate=two*(1-three)*Math.Sin(phase+.42);
                double together=1-two+three;
                double goldReach=11*three*drive,pinkReach=6*three*drive;
                double gather=three*(1-drive)*.5;
                double wristFollow=Math.Sin(phase-.72);
                castBody.Tilt(CastJoint.GoldClavicle,-goldReach);
                castBody.Tilt(CastJoint.PinkClavicle,-pinkReach);
                castBody.Tilt(CastJoint.Pelvis,1.4*chestEffort+.8*two);
                castBody.Tilt(CastJoint.Spine,1.6+1.4*two+1.5*three+(2.7+1.3*three)*chestEffort);
                castBody.Tilt(CastJoint.Head,1.6*breath-2.4*effort);
                // Lead the press at the shoulders, open the elbows, then settle the palms.
                // The near hand gathers lower so the two silhouettes stay readable.
                castBody.Chain(CastJoint.GoldArm,4-(3.6+2.8*together)*effort-4.2*alternate+goldReach+13*gather,
                    -(3.2+2.1*together)*effort-3.8*alternate-21*gather,3.7*effort+2*alternate+2.2*wristFollow+7*gather);
                castBody.Chain(CastJoint.PinkArm,-.8-(3.6+3.2*together)*effort+5.9*alternate+pinkReach,
                    -(3.8+2.7*together)*effort+4.3*alternate,4.2*effort-3.2*alternate+1.7*wristFollow);
                castBody.Chain(CastJoint.BackHip,-4-3.8*effort-3*three,7+5*effort+4*three,-2.7*effort);
                castBody.Chain(CastJoint.FrontHip,1.6+2.4*effort,-2-2.7*effort,1.8*effort);
                castBody.Tilt(CastJoint.Skirt,-2.2*trail-1.6*three);
                castBody.Tilt(CastJoint.Hair,1.2+1.8*two+(2+.9*three)*trail);
                castBody.Tilt(CastJoint.HairTip,2.4+2.1*three+(4+three)*Math.Sin(phase-1.15));
                drift+=(2+2.2*three)*effort;lift+=1.7*effort;
            }
            else
            {
                double elapsed=insight?t:t-LoveHate.PoseStart;
                double spring=Gesture(elapsed,.04,.34,.43,.86);
                bool fire=stage==CastStage.Fire;
                double shot=LoveHate.Age(t)-LoveHateCast.BeamStart;
                double kick=fire?Gesture(shot,0,.115,.17,.55):0;
                double brace=fire?Smooth(shot/.29)*(1-Smooth((LoveHate.Age(t)-LoveHateCast.BeamRelease)/.95)):0;
                double echo=fire?Gesture(shot,.14,.36,.40,.83):0;
                double tremor=brace*Math.Sin(11*shot);
                castBody.Tilt(CastJoint.Pelvis,-1.2*trail-3.8*kick+1.6*echo);
                castBody.Tilt(CastJoint.Spine,-1.5*breath-3.4*spring-6.8*kick-2.8*brace+1.3*tremor);
                castBody.Tilt(CastJoint.Head,2.9*trail+4.4*spring+3.8*kick-2.4*echo);
                castBody.Chain(CastJoint.PinkArm,-3.8*trail-5*spring-9*kick+3.5*echo,-4*breath-6*echo-2.5*brace,3*trail+5*echo);
                castBody.Chain(CastJoint.BackHip,-3-4*breath-6*spring-10*kick,5+5.7*trail+8.8*spring+12*echo,-2.6*trail-5*echo);
                castBody.Chain(CastJoint.FrontHip,1.8*trail+4*kick,-2.3*breath+3.7*echo,-1.8*echo);
                castBody.Tilt(CastJoint.Skirt,2*trail+3.5*spring+5*echo);
                castBody.Tilt(CastJoint.Hair,2.4*trail+4.8*kick+2*brace);
                castBody.Tilt(CastJoint.HairTip,4.5*Math.Sin(phase-1.1)+7*echo+1.8*tremor);
                drift-=7*kick+3*brace-2.6*echo;lift+=4.8*spring+5.5*kick;
            }
            if(insight && !MoodActionInAir){
                // The charge is held on the same two soles for the entire timer.
                drift=0;lift=salute?3*Gesture(t,.04,.32,.48,.90):0;
                castBody.Tilt(CastJoint.Pelvis,0);
                castBody.Chain(CastJoint.FrontHip,0,0,0);
                if(!salute) castBody.Chain(CastJoint.BackHip,0,0,0);
            }
            castBody.Solve(salute);
            SetPaintedSpeechHead(castBody,126+drift,333-lift,castBody.ScaleX,.204);
            foreach(var skin in layers)
            for(int i=0;i<skin.Posed.Length;i++)
            {
                Point uv=castBody.Deform(skin.Weights[i]);
                double x=126+drift+(uv.X-castBody.Sole.X)*castBody.ScaleX;
                double y=333-lift+(uv.Y-castBody.Sole.Y)*.204;
                Point p=new Point((x-Root.X)/RootScale.X,(y-Root.Y)/RootScale.Y);
                skin.Posed[i]=facing==1?p:ProjectPaper(p);
            }
        }

        void PoseLoveHate(double t)
        {
            double phase=Tau*t/LoveHateCast.Cycle,sway=Math.Cos(phase);
            double three=LoveHate.Rise(CastStage.ChargeThree,t,.65),pose=LoveHate.Rise(CastStage.HeartPose,t,.53);
            bool firing=LoveHate.Stage==CastStage.Fire;
            double age=LoveHate.Age(t),shot=age-LoveHateCast.BeamStart;
            double drag=firing?Gesture(shot,.12,.30,.37,.90):0;
            double brace=firing?Smooth(shot/.52)*(1-Smooth((age-LoveHateCast.BeamRelease)/.72)):0;
            double vibration=brace*(Math.Sin(shot*13)+.38*Math.Sin(shot*21.5));
            double recover=firing?Smooth((age-LoveHateCast.BeamEnd)/(LoveHateCast.ReleaseDuration-LoveHateCast.BeamEnd)):0;
            double orbit=phase-.78*Math.Sin(phase),angle=orbit;
            if(pose>0)
            {
                double poseAge=t-LoveHate.PoseStart;
                double at=Tau*(t-poseAge)/LoveHateCast.Cycle;
                double rest=Tau*Math.Round((at-.78*Math.Sin(at))/Tau)-.24;
                angle+=(rest-angle)*Smooth(poseAge/.58);
            }
            angle+=Math.IEEERemainder(-angle,Tau)*recover;
            Staff((252+83*sway+20*pose-62*drag)*(1-recover),(-290+68*Math.Sin(phase-.35)-32*three-18*drag)*(1-recover),
                angle/Rad-12*drag+4*vibration);
        }
    }
}
