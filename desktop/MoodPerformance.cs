using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        internal const double DimStarAppearsAt=.45;
        internal bool IsPressurePose { get { return Clip=="RepressHold" || Clip=="RepressCry"; } }
        internal bool IsDimStarPose { get { return Clip=="DimStarHold" || Clip=="DimStarSurprise"; } }
        internal bool IsMoodPainting { get { return IsPressurePose || IsDimStarPose || IsMagicRefusal || Clip=="ScatterStars"; } }
        internal bool IsMoodPerformance { get { return IsMoodMagicReady || IsMoodPainting || IsMoodTransition; } }
    }

    sealed partial class PetWindow
    {
        MoodStars moodStars;
        readonly MoodCueAudio moodCues=new MoodCueAudio();
        bool castMoodStars,holdingDimStar;
        bool readySoundPending;
        double dimRewardAt=double.PositiveInfinity;
        string pendingGradeClip;
        Point fallingWandStart;
        double fallingWandAngle,cryStartY,cryDescentAt,moodWandFade;

        void StartMoodPerformance()
        {
            moodStars=new MoodStars(this,delegate {
                PlayMoodCue(MoodCue.StarCollected,false);
                RewardMood(1);
            },delegate {
                holdingDimStar=false;
                Play("DimStarSurprise");
                PlayMoodCue(MoodCue.StarCollected);
                dimRewardAt=clipAt+art.Rig.Duration;
            },delegate(int reward) {
                PlayMoodCue(MoodCue.StarCollected,false);
                RewardMood(reward);
            });
            if(Repressed && MoodBoxes>0) EnterPressurePose();
        }

        internal static readonly string[] MagicRequestLabels={
            "请求表演星星魔法","请求表演阿卡纳律动！！","请求表演阿卡纳光破斩！！！"
        };

        internal string RequestMoodMagic(int request=0)
        {
            if(Corroded) return "异想体正处于侵蚀中。";
            if(Repressed) return "取消压迫后即可表演。";
            if(FocusRunning) return "洞察结束后即可表演。";
            if((request!=0 && CastPointerBusy) || WandHeld || motion.State==DragMotion.Phase.Held || motion.State==DragMotion.Phase.Pressed)
                return "松开异想体和星杖后即可表演。";
            if(ActionPending || HoldingWorkPose || art.Rig.IsMoodPerformance || !double.IsPositiveInfinity(dimRewardAt) ||
                (!automaticClip && art.Rig.Clip!=BaseClip))
                return "请等当前动作结束。";
            FinishWandLead(); ChatActivity();
            if(request==0) { Play(QueenRig.MoodMagicReadyClip); return null; }
            if(request==1 && Mood==MoodGrade.Good)
            {
                BeginRhythm();
                return null;
            }
            if(request==2 && MoodBoxes==QueenRig.MoodCapacity)
            {
                BeginLoveHate(true);
                return null;
            }
            Play(Mood==MoodGrade.Poor?QueenRig.SadRefusalClip:QueenRig.ShrugRefusalClip);
            return null;
        }

        void OnMoodStateChanged(int oldValue,bool oldRepressed)
        {
            bool low=art.Rig.Mood==MoodGrade.Poor;
            bool crossed=(oldValue<10)!=low;
            if(oldRepressed!=Repressed || (Repressed && crossed))
            {
                pendingGradeClip=null;
                if(Repressed) EnterPressurePose();
                else { Play(BaseClip); actionIn=Math.Max(3,actionIn); }
            }
            else if(crossed && !FocusRunning)
                pendingGradeClip=low?"MoodFalter":"MoodRecover";
        }

        void EnterPressurePose()
        {
            FinishWandLead(); StopWandPursuit();
            if(art.Rig.Mood==MoodGrade.Poor)
            {
                if(art.Rig.Clip=="RepressHold" && art.Rig.PressureStaffOpacity>.5)
                {
                    fallingWandStart=motion.Position+((Vector)art.Rig.PressureWandCenter-new Vector(0,motion.Lift))*PetScale;
                    fallingWandAngle=art.Rig.PressureWandAngle;
                }
                else if(LoveShot.UsesSwing(art.Rig.Clip) && art.ShotOpacity>.5)
                {
                    fallingWandStart=motion.Position+((Vector)art.Rig.ShotWandCenter-new Vector(0,motion.Lift))*PetScale;
                    fallingWandAngle=art.Rig.ShotWandAngle;
                }
                else { fallingWandStart=wand.Center; fallingWandAngle=wand.Angle; }
                cryStartY=motion.Position.Y;
                Play("RepressCry");
                cryDescentAt=clipAt;
            }
            else Play("RepressHold");
        }

        void LeaveMoodClip(string next)
        {
            moodCues.EndAnimation();
            readySoundPending=next==QueenRig.MoodMagicReadyClip;
            if(holdingDimStar && next!="DimStarHold")
            {
                holdingDimStar=false; moodStars.HideDim();
            }
            if(next==LoveShot.Scatter)
            {
                castMoodStars=false;
                art.Rig.ShotInAir=!grounded;
                FitLoveShot();
            }
            if(next==QueenRig.MoodMagicReadyClip && art.Rig.Mood!=MoodGrade.Poor) FitLoveShot();
            if(next!="DimStarSurprise") art.Rig.MoodActionInAir=!grounded;
        }

        static double EaseMood(double t)
        {
            double u=Math.Max(0,Math.Min(1,t));
            return u*u*(3-2*u);
        }

        // Returns true when this performance owns the actor for this presentation.
        bool UpdateMoodPerformance(double now,double dt)
        {
            var rig=art.Rig;
            // A collected star still pays out once if another interaction interrupts the reaction.
            if(now>=dimRewardAt)
            {
                dimRewardAt=double.PositiveInfinity;
                RewardMood(2);
            }
            if(Repressed)
            {
                if(!rig.IsPressurePose) EnterPressurePose();
                if(motion.State==DragMotion.Phase.Held)
                {
                    var floor=SupportAt(motion.Position);
                    grounded=!double.IsNaN(floor); rig.MoodActionInAir=!grounded;
                    cryStartY=motion.Position.Y;
                    cryDescentAt=now;
                }
                else if(rig.Clip=="RepressCry")
                {
                    var work=ScreenRect(ScreenAt(motion.Position+Sole*PetScale).WorkingArea);
                    double y=work.Bottom-Sole.Y*PetScale;
                    motion.Position.Y=cryStartY+(y-cryStartY)*EaseMood((now-cryDescentAt)/.88);
                    grounded=Math.Abs(motion.Position.Y-y)<.5; motion.Velocity.Y=0;
                }
                else if(dropped)
                {
                    var floor=SupportAt(motion.Position); grounded=!double.IsNaN(floor);
                    if(grounded) motion.Position.Y=floor-Sole.Y*PetScale;
                    rig.MoodActionInAir=!grounded;
                }
                if(motion.State!=DragMotion.Phase.Held) dropped=false;
                return true;
            }
            if(WandLeading || motion.State==DragMotion.Phase.Held || dropped) return false;
            if(rig.IsMoodMagicReady)
            {
                if(now-clipAt>=rig.Duration) Play(rig.Mood==MoodGrade.Poor?"DimStarHold":LoveShot.Scatter);
                return true;
            }
            bool finishMagic=rig.Clip=="DimStarSurprise" || (rig.Clip=="DimStarHold" && rig.Mood==MoodGrade.Poor) ||
                (rig.Clip==LoveShot.Scatter && rig.Mood!=MoodGrade.Poor);
            if(pendingGradeClip!=null && !(finishMagic && now-clipAt<rig.Duration) && !HoldingWorkPose && !ActionPending &&
                (rig.Clip==BaseClip || automaticClip || rig.IsMoodPerformance))
            {
                string next=pendingGradeClip; pendingGradeClip=null;
                Play(next);
                return true;
            }
            if(!rig.IsMoodPerformance) return false;
            if(now-clipAt>=rig.Duration) EndClip();
            return true;
        }

        void DrawMoodStars(double t)
        {
            var rig=art.Rig;
            if(readySoundPending && t>0)
            {
                readySoundPending=false;
                PlayMoodCue(MoodCue.MagicCircle);
            }
            if(rig.Clip==LoveShot.Scatter && !castMoodStars && t>=LoveShot.FireAt)
            {
                castMoodStars=true;
                if(!Repressed && rig.Mood!=MoodGrade.Poor)
                {
                    moodStars.Launch(motion.Position+(Vector)art.ShotTip*PetScale,
                        PetScale,choices.Next(1,4));
                    PlayMoodCue(MoodCue.StarAppears);
                }
            }
            if(!rig.IsDimStarPose) return;
            var hand=motion.Position+((Vector)rig.DimStarHand-new Vector(0,motion.Lift))*PetScale;
            if(rig.Clip=="DimStarHold" && t>=QueenRig.DimStarAppearsAt && !holdingDimStar)
            {
                holdingDimStar=true; moodStars.ShowDim(hand,PetScale);
            }
            else if(holdingDimStar || rig.Clip=="DimStarSurprise") moodStars.PlaceDim(hand,PetScale);
        }

        void PlayMoodCue(MoodCue cue,bool stopWithAnimation=true)
        {
            if(SoundEnabled) moodCues.Play(cue,SoundVolume,stopWithAnimation);
        }

        void PlaceFallenWand(double t)
        {
            double direction=art.Rig.FacingTarget,angle=direction*Math.PI*.5;
            var work=ScreenRect(ScreenAt(motion.Position+Sole*PetScale).WorkingArea);
            double half=art.Rig.Wand.Height*art.Rig.WandScale*art.Rig.RootScale.X*PetScale*.5;
            double chest=motion.Position.X+ChestX*PetScale;
            // Leave room for both outward-folded shoes and the spread hair.
            double clearance=106*PetScale;
            double room=direction>0?work.Right-chest:chest-work.Left;
            double side=room<2*half+clearance && work.Width-room>room?-direction:direction;
            var end=new Point(Limit(chest+side*(half+clearance),work.Left+half,work.Right-half),
                work.Bottom-wand.SideRadius(direction,PetScale));
            double drop=Math.Max(0,Math.Min(1,(t-.10)/.59)),swing=EaseMood((t-.1)/.63);
            var at=fallingWandStart+(end-fallingWandStart)*drop;
            at.Y=fallingWandStart.Y+(end.Y-fallingWandStart.Y)*drop*drop-
                8*PetScale*Math.Sin(Math.PI*Math.Max(0,Math.Min(1,(t-.69)/.22)));
            wand.PlaceFallen(at,fallingWandAngle+Math.IEEERemainder(angle-fallingWandAngle,Math.PI*2)*swing,PetScale);
        }
    }
}
