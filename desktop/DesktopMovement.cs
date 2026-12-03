using System;
using System.Windows;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        readonly Random choices=new Random();
        bool grounded=true, dropped, automaticClip;
        double actionIn=13, travelIn=2;
        double moodMagicIn;
        readonly string[] groundActions=SpontaneousActions.CreateDeck(grounded:true,lowSpirits:false);
        readonly string[] airActions=SpontaneousActions.CreateDeck(grounded:false,lowSpirits:false);
        readonly string[] lowGroundActions=SpontaneousActions.CreateDeck(true,true);
        readonly string[] lowAirActions=SpontaneousActions.CreateDeck(false,true);
        int groundIndex,airIndex,lowGroundIndex,lowAirIndex;
        Point destination;
        Rect[] flightAreas;
        int turnDirection=1;

        string BaseClip { get { return grounded?"Idle":"Hover"; } }
        bool Travelling { get { return art.Rig.Clip=="Walk" || art.Rig.Clip=="Fly"; } }
        bool Turning { get { return art.Rig.Clip=="Turn" || art.Rig.Clip=="TurnAir"; } }

        static double NextMoodMagicDelay(Random random)
        {
            return 600+random.NextDouble()*300;
        }

        Forms.Screen ScreenAt(Point point)
        {
            var transform=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
            var pixel=transform.Transform(point);
            // A sole exactly at a monitor's exclusive Bottom still stands on that monitor.
            return Forms.Screen.FromPoint(new Drawing.Point((int)Math.Floor(pixel.X),(int)Math.Ceiling(pixel.Y)-1));
        }
        Rect ScreenRect(Drawing.Rectangle rect)
        {
            var m=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
            return new Rect(m.Transform(new Point(rect.Left,rect.Top)),m.Transform(new Point(rect.Right,rect.Bottom)));
        }
        static double Limit(double n,double min,double max)
        {
            return min<=max?Math.Max(min,Math.Min(max,n)):(min+max)/2;
        }
        static double GroundLevel(Point foot,Rect bounds,Rect work,bool standing,double petScale)
        {
            if(foot.X<bounds.Left || foot.X>=bounds.Right) return double.NaN;
            // Bounds and the sole are in the same WPF desktop units after DPI conversion.
            double band=(standing?Math.Max(60,bounds.Height*.06):Math.Max(44,bounds.Height*.045))*petScale;
            bool aboveWork=foot.X>=work.Left && foot.X<work.Right;
            double level=aboveWork?work.Bottom:bounds.Bottom;
            return foot.Y>=level-band && foot.Y<=bounds.Bottom+band?level:double.NaN;
        }
        Point ReachablePosition(Point position)
        {
            Point torso=position+new Vector(126,176)*PetScale;
            Rect work=ScreenRect(ScreenAt(torso).WorkingArea);
            double x=Limit(torso.X,work.Left+18,work.Right-18),y=Limit(torso.Y,work.Top+18,work.Bottom-18);
            return position+new Vector(x-torso.X,y-torso.Y);
        }
        void FitLoveShot()
        {
            var at=motion.Position;
            var work=ScreenRect(ScreenAt(at+new Vector(ChestX,170)*PetScale).WorkingArea);
            // Full turn, backswing and follow-through in rig space, including the entry dissolve.
            // During a paper turn either silhouette may still be visible.
            bool turning=art.Rig.Facing!=art.Rig.FacingTarget;
            double left=!turning && art.Rig.Facing>0?10:-205, right=!turning && art.Rig.Facing<0?244:459;
            double x=Limit(at.X,work.Left-left*PetScale,work.Right-right*PetScale);
            double y=Limit(at.Y,work.Top+86*PetScale,work.Bottom-Sole.Y*PetScale);
            motion.Translate(new Vector(x-at.X,y-at.Y));
        }
        double NearbyGround(Point position,Forms.Screen screen,Rect bounds,Rect work,bool catchSeam)
        {
            Point foot=position+Sole*PetScale;
            if(foot.Y>bounds.Bottom) foot.Y=bounds.Bottom;
            double level=GroundLevel(foot,bounds,work,grounded,PetScale);
            Point torso=position+new Vector(126,176)*PetScale;
            if(double.IsNaN(level) && catchSeam && torso.Y<bounds.Top)
            {
                // At a stacked seam the heel can cross first while the body is still above it.
                var upper=ScreenAt(torso);
                if(upper.DeviceName!=screen.DeviceName)
                    level=GroundLevel(foot,ScreenRect(upper.Bounds),ScreenRect(upper.WorkingArea),grounded,PetScale);
            }
            return level;
        }
        void UpdateDesktop(double now,double dt)
        {
            if(UpdateMoodPerformance(now,dt)) return;
            if(WandLeading && panel==null)
            {
                FollowWand(now,dt);
                return;
            }
            if(WandLeading && !WandHeld) FinishWandLead();
            StopWandPursuit();
            if(motion.State==DragMotion.Phase.Held)
            {
                if(art.Rig.Clip!="Drag") Play("Drag");
                return;
            }
            if(art.Rig.Clip==ArcanaRhythm.Clip)
            {
                if(art.Rig.Rhythm.Finished(now-clipAt)) EndClip();
                return;
            }
            if(art.Rig.Clip==LoveShot.Clip)
            {
                if(motion.State==DragMotion.Phase.Released) FitLoveShot();
                if(now-clipAt>=LoveShot.Duration) EndClip();
                return;
            }
            if(art.Rig.Clip==LoveHateCast.Clip)
            {
                if(art.Rig.LoveHate.UpdateActor(Math.Max(0,now-clipAt))) EndClip();
                return;
            }
            if(motion.State==DragMotion.Phase.Pressed)
            {
                if(art.Rig.Clip=="HeartDance" && now-clipAt>=art.Rig.Duration) EndClip();
                return;
            }
            UpdateRoaming(now,dt);
        }
        void UpdateRoaming(double now,double dt)
        {
            if(dropped || motion.State==DragMotion.Phase.Released)
            {
                Point reachable=ReachablePosition(motion.Position);
                if(reachable.X!=motion.Position.X) motion.Velocity.X=0;
                if(reachable.Y!=motion.Position.Y) motion.Velocity.Y=0;
                motion.Position=reachable;
            }

            Point foot=motion.Position+Sole*PetScale;
            var screen=ScreenAt(foot);
            Rect work=ScreenRect(screen.WorkingArea),bounds=ScreenRect(screen.Bounds);
            bool flying=art.Rig.Clip=="Fly" && !dropped;
            double level=NearbyGround(motion.Position,screen,bounds,work,!flying);
            bool onGround=!double.IsNaN(level);
            if(onGround && flying && work.Bottom==bounds.Bottom)
            {
                // A flying pet can cross a shared edge. A manual drop there can still land.
                var body=FlightBody(motion.Position);
                foreach(var area in flightAreas)
                    if(Math.Abs(area.Top-level)<.001 && area.Left<=body.Left && area.Right>=body.Right)
                        onGround=false;
            }
            if(onGround)
            {
                motion.Position.Y=level-Sole.Y*PetScale;
                motion.Velocity.Y=0;
            }
            if(onGround!=grounded || dropped)
            {
                grounded=onGround; dropped=false;
                PlayMovement(grounded?"Land":"Hover");
                return;
            }
            if(art.Rig.Clip=="Idle" && !grounded) PlayMovement("Hover");
            if(FocusRunning && !Repressed && !WandLeading && motion.State==DragMotion.Phase.Rest)
            {
                if(art.Rig.Clip!=QueenRig.InsightCharge) Play(QueenRig.InsightCharge);
                return;
            }

            bool allowed=panel==null && !ChatOccupied && !ActionPending && !FocusRunning && motion.State==DragMotion.Phase.Rest && !(SerpentActive && Repressed);
            if(!allowed || (!AutoMoveEnabled && (Travelling || Turning))) InterruptAutomatic();
            if(automaticClip && Turning)
            {
                if(now-clipAt>=art.Rig.Duration) StartLocomotion();
                return;
            }
            if(!HoldingWorkPose && !Travelling && art.Rig.Clip!=BaseClip && now-clipAt>=art.Rig.Duration){
                if(SerpentActive) PlayMovement(BaseClip); else EndClip();
            }
            if(!allowed) return;

            bool magicAllowed=!SerpentActive && !HoldingWorkPose && !WandHeld && !WandLeading && double.IsPositiveInfinity(dimRewardAt);
            if(magicAllowed && (art.Rig.Clip==BaseClip || automaticClip))
                moodMagicIn-=dt;
            if(SerpentActive) serpentRayIn-=dt;
            actionIn-=dt;
            if(Travelling) { AdvanceTravel(work,dt); return; }
            if(art.Rig.Clip!=BaseClip) return;
            if(SerpentActive && now<serpentGestureUntil) return;
            if(magicAllowed && moodMagicIn<=0)
            {
                moodMagicIn=NextMoodMagicDelay(choices);
                Play(QueenRig.MoodMagicReadyClip);
                return;
            }
            bool rayDue=SerpentActive && serpentRayIn<=0;
            if(actionIn<=0 || rayDue)
            {
                if(SerpentActive){
                    serpentGesture=rayDue?SerpentPetMotion.Ray:NextAction(serpentActions,ref serpentActionIndex);
                    double duration=SerpentPetMotion.Duration(serpentGesture);
                    serpentGestureAt=now;serpentGestureUntil=now+duration;
                    actionIn=7+choices.NextDouble()*7;
                    if(rayDue){
                        actionIn+=duration-SerpentPetMotion.ShortGestureSeconds;
                        ResetSerpentRayTimer();
                        // A seal drawn past the screen edge would hide the entire discharge.
                        double x=motion.Position.X+(206-QueenArt.LeftGutter)*PetScale;
                        int face=art.Rig.FacingTarget;
                        double room=face>0?bounds.Right-x:x-bounds.Left;
                        if(room<315*PetScale && room<bounds.Width/2){
                            turnDirection=-face;art.Rig.SetFacing(turnDirection);
                        }
                    }
                    return;
                }
                string action;
                if(art.Rig.Mood==MoodGrade.Poor)
                    action=grounded?NextAction(lowGroundActions,ref lowGroundIndex):NextAction(lowAirActions,ref lowAirIndex);
                else action=grounded?NextAction(groundActions,ref groundIndex):NextAction(airActions,ref airIndex);
                Play(action); automaticClip=true;
                actionIn=18+choices.NextDouble()*15;
                return;
            }
            if(!AutoMoveEnabled) return;
            travelIn-=dt;
            if(travelIn<=0) BeginTravel(work);
        }
        string NextAction(string[] actions,ref int index)
        {
            // Draw each gesture once. The last slot holds the previous round's final gesture.
            int end=actions.Length;
            if(index==end) { index=0; end--; }
            int pick=choices.Next(index,end);
            string action=actions[pick]; actions[pick]=actions[index]; actions[index++]=action;
            return action;
        }
        void InterruptAutomatic()
        {
            if(automaticClip) PlayMovement(BaseClip);
        }
        void PlayMovement(string clip)
        {
            if(!SerpentActive){Play(clip);return;}
            art.Rig.Clip=clip;clipAt=watch.Elapsed.TotalSeconds;
            automaticClip=false;serpentGestureUntil=0;
        }
        void BeginFocusIdle()
        {
            if(LongPerformance || Repressed) return;
            if(WandLeading && WandHeld && panel==null) return;
            if(WandLeading && !WandHeld) FinishWandLead();
            StopWandPursuit();
            if(!CastPointerBusy && !dropped) {
                var torso=motion.Position+new Vector(ChestX,170)*PetScale;
                var work=ScreenRect(ScreenAt(torso).WorkingArea);
                int face=art.Rig.FacingTarget;
                double space=face>0?work.Right-torso.X:torso.X-work.Left;
                if(space<264*PetScale && space<work.Width/2) art.Rig.SetFacing(-face);
                Play(QueenRig.InsightCharge);
            }
        }
        void TravelBounds(Rect work,out Point min,out Point max)
        {
            Rect body=FlightBody(new Point());
            min=new Point(work.Left-body.Left,work.Top-body.Top);
            max=new Point(work.Right-body.Right,work.Bottom-body.Bottom);
        }
        Rect FlightBody(Point at)
        {
            if(SerpentActive) return new Rect(at+new Vector(-40,0)*PetScale,at+new Vector(383,Sole.Y)*PetScale);
            return new Rect(at+new Vector(2*ChestX-330,16)*PetScale,at+new Vector(330,Sole.Y)*PetScale);
        }
        static bool Covered(Rect body,Rect[] areas)
        {
            // Windows monitor work areas occupy disjoint rectangles in the virtual desktop.
            double covered=0;
            foreach(var area in areas)
            {
                var overlap=Rect.Intersect(area,body);
                if(!overlap.IsEmpty) covered+=overlap.Width*overlap.Height;
            }
            return covered+.0001>=body.Width*body.Height;
        }
        Point FlightTarget(Point start,Vector travel,Rect[] areas)
        {
            // The whole swept rectangle must be visible, including between the two screens.
            Rect body=FlightBody(start);
            if(Covered(Rect.Union(body,FlightBody(start+travel)),areas)) return start+travel;
            double low=0,high=1;
            for(int i=0;i<10;i++)
            {
                double mid=(low+high)/2;
                if(Covered(Rect.Union(body,FlightBody(start+travel*mid)),areas)) low=mid;
                else high=mid;
            }
            return start+travel*low;
        }
        void BeginTravel(Rect work)
        {
            Point min,max;
            TravelBounds(work,out min,out max);
            var here=motion.Position;
            int heading=choices.Next(4)==0?-turnDirection:turnDirection;
            double dx=(65+choices.NextDouble()*115)*PetScale*heading;
            if(grounded)
            {
                if(here.X+dx<min.X || here.X+dx>max.X) dx=-dx;
                destination=new Point(Limit(here.X+dx,min.X,max.X),here.Y);
            }
            else
            {
                flightAreas=Array.ConvertAll(Forms.Screen.AllScreens,s=>ScreenRect(s.WorkingArea));
                if(!Covered(FlightBody(here),flightAreas))
                    destination=new Point(Limit(here.X,min.X,max.X),Limit(here.Y,min.Y,max.Y));
                else
                {
                    double dy=(30+choices.NextDouble()*75)*PetScale*(choices.Next(2)==0?-1:1);
                    var travel=new Vector(dx,dy);
                    destination=FlightTarget(here,travel,flightAreas);
                    if((destination-here).Length<12*PetScale) destination=FlightTarget(here,-travel,flightAreas);
                }
            }
            travelIn=3+choices.NextDouble()*5;
            if((destination-here).Length<1) return;
            int direction=destination.X==here.X?turnDirection:Math.Sign(destination.X-here.X);
            if(!StartTurn(direction,true)) StartLocomotion();
        }
        bool StartTurn(int direction,bool autonomous)
        {
            if(direction==turnDirection && art.Rig.Facing*direction>.99) return false;
            turnDirection=direction;
            art.Rig.SetFacing(direction);
            PlayMovement(grounded?"Turn":"TurnAir"); automaticClip=autonomous;
            return true;
        }
        void StartLocomotion()
        {
            art.TravelDirection=turnDirection;
            PlayMovement(grounded?"Walk":"Fly"); automaticClip=true;
        }
        void AdvanceTravel(Rect work,double dt)
        {
            if(grounded)
            {
                Point min,max;
                TravelBounds(work,out min,out max);
                destination.X=Limit(destination.X,min.X,max.X);
                destination.Y=motion.Position.Y;
            }
            Vector remaining=destination-motion.Position;
            if(remaining.X*turnDirection < -PetScale && StartTurn(Math.Sign(remaining.X),true)) return;
            // The authored walk stance covers 32.6 DIPs per second at normal scale.
            bool low=art.Rig.Mood==MoodGrade.Poor;
            double speed=grounded?(low?art.Rig.LowWalkSpeed:32.6):58*(low?QueenRig.LowAirSpeedRatio:1);
            double distance=speed*PetScale*dt;
            if(remaining.Length<=distance)
            {
                motion.Position=destination; PlayMovement(BaseClip);
            }
            else motion.Position+=remaining*(distance/remaining.Length);
        }
    }
}
