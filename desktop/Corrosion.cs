using System;
using System.Globalization;
using System.Windows;

namespace MagicGirlLove
{
    enum CorrosionPhase { None, Kneeling, Transforming, Serpent, Recovering }

    sealed partial class PetWindow
    {
        internal const double RescueSeconds=20;
        internal const double ChangeSeconds=2.85;
        CorrosionPhase corrosion;
        double corrosionAt,restoredAge,hitAt=double.NegativeInfinity,landingFrom,landingLeft,landingAt;
        readonly string[] serpentActions={"Bite","Look","Tail","Ruffle","Paw","Yawn",
            SerpentPetMotion.WingLeap,SerpentPetMotion.Pounce,SerpentPetMotion.TailDisplay};
        int serpentActionIndex;
        string serpentGesture;
        double serpentGestureAt,serpentGestureUntil,serpentPaintAt,serpentRayIn;
        int rescueTaps;
        bool rescuePressed;
        Point pressClient,hitPoint;
        internal bool Corroded { get { return corrosion!=CorrosionPhase.None; } }
        internal bool SerpentActive { get { return corrosion==CorrosionPhase.Serpent; } }
        internal bool OrdersLocked { get { return Corroded && corrosion!=CorrosionPhase.Kneeling; } }

        void ReadCorrosion(string[] state)
        {
            if(MoodBoxes!=0 || state.Length!=9) return;
            int stage,taps;double age;
            if(!int.TryParse(state[6],out stage) || stage<1 || stage>(int)CorrosionPhase.Recovering ||
                !int.TryParse(state[7],out taps) || taps<0 ||
                !double.TryParse(state[8],NumberStyles.Float,CultureInfo.InvariantCulture,out age) ||
                !(age>=0 && age<=RescueSeconds)) return;
            corrosion=(CorrosionPhase)stage;
            rescueTaps=corrosion==CorrosionPhase.Recovering?20:Math.Min(taps,stage==1?9:stage==3?19:0);
            restoredAge=age;
        }
        void StartCorrosion(double age)
        {
            if(corrosion==CorrosionPhase.None) corrosion=CorrosionPhase.Kneeling;
            double now=watch.Elapsed.TotalSeconds;
            corrosionAt=now-age;landingAt=now;landingFrom=motion.Position.Y;landingLeft=motion.Position.X;
            if(GetCapture()==handle) ReleaseCapture();
            motion.State=DragMotion.Phase.Rest;motion.Velocity=new Vector();motion.Lift=motion.Follow=0;
            ChatActivity();FinishWandLead();StopWandPursuit();CancelFocus();dropped=false;
            dimRewardAt=double.PositiveInfinity;pendingGradeClip=null;
            moodStars.Clear();
            if(!SerpentActive){Repressed=false;repressionElapsed=0;}
            if(SerpentActive) BeginSerpent(); else ChangeClip("Idle");
            if(chat!=null && chat.IsVisible) chat.Hide();
            wand.Hide();
            if(swingWindow!=null && swingWindow.IsVisible) swingWindow.Hide();
            if(panel!=null) panel.ShowOrders();
        }
        void AdvanceCorrosion(double now)
        {
            if(corrosion==CorrosionPhase.Kneeling && now-corrosionAt>=RescueSeconds)
            {
                corrosion=CorrosionPhase.Transforming;corrosionAt+=RescueSeconds;
                rescueTaps=0;rescuePressed=false;
                if(GetCapture()==handle) ReleaseCapture();
                CancelFocus();
                if(chat!=null && chat.IsVisible) chat.Hide();
                if(panel!=null) panel.ShowOrders();
                SaveMoodClock();
            }
            if(corrosion==CorrosionPhase.Transforming && now-corrosionAt>=ChangeSeconds)
            {
                motion.Translate(new Vector(art.SerpentEntranceX*PetScale,0));
                corrosion=CorrosionPhase.Serpent;corrosionAt+=ChangeSeconds;
                BeginSerpent();
                SaveMoodClock();
            }
        }
        void BeginSerpent()
        {
            PlayMovement(BaseClip);turnDirection=art.Rig.FacingTarget;
            serpentPaintAt=watch.Elapsed.TotalSeconds;travelIn=2;actionIn=3.5;
            ResetSerpentRayTimer();
            if(panel!=null) panel.ShowOrders();
        }
        void ResetSerpentRayTimer()
        {
            serpentRayIn=(10+choices.NextDouble()*5)*60;
        }
        void PaintCorrosion(double now)
        {
            AdvanceCorrosion(now);
            if(SerpentActive){
                double dt=Tick(now);
                if(motion.State==DragMotion.Phase.Held){
                    if(art.Rig.Clip!="Drag") PlayMovement("Drag");
                }else if(motion.State!=DragMotion.Phase.Pressed) UpdateRoaming(now,dt);
                if(Repressed || panel!=null) serpentGestureUntil=0;
                double age=Math.Max(0,now-clipAt);
                art.Rig.UpdateFacing(age);
                art.SerpentMotion.Update(Math.Max(0,now-serpentPaintAt),art.Rig.Clip,age,grounded,Repressed,motion.Lift,motion.Follow,
                    now<serpentGestureUntil?serpentGesture:null,now-serpentGestureAt);
                serpentPaintAt=now;
                SyncWindowPosition();
                art.CorrosionFrame(corrosion,now-corrosionAt,now-hitAt,hitPoint);
                PlaceSerpentLight();
                UpdateMoodNotice(now);
                return;
            }
            last=now;
            if(castLight.IsVisible) castLight.Hide();
            if(corrosion==CorrosionPhase.Recovering && now-corrosionAt>=QueenArt.RecoverySeconds){
                art.CorrosionFrame(corrosion,QueenArt.RecoverySeconds,double.PositiveInfinity,hitPoint);
                RecoverCorrosion();
                return;
            }
            var area=ScreenRect(ScreenAt(motion.Position+Sole*PetScale).WorkingArea);
            double x=Limit(motion.Position.X,area.Left+QueenArt.LeftGutter*PetScale,area.Right-(QueenArt.RigWidth-14)*PetScale);
            double ground=area.Bottom-Sole.Y*PetScale;
            double u=EaseMood((now-landingAt)/.72);
            if(corrosion==CorrosionPhase.Recovering){
                x=Limit(landingLeft,area.Left+QueenArt.LeftGutter*PetScale,area.Right-(QueenArt.RigWidth-14)*PetScale);
                x=landingLeft+(x-landingLeft)*u;
            }
            motion.Position=new Point(x,landingFrom+(ground-landingFrom)*u);grounded=Math.Abs(motion.Position.Y-ground)<.5;
            // Finish any interrupted mirror turn before handing the revealed snake to pet motion.
            if(corrosion!=CorrosionPhase.Recovering) art.Rig.UpdateFacing(Math.Max(0,now-clipAt));
            art.CorrosionFrame(corrosion,now-corrosionAt,now-hitAt,hitPoint);
            SyncWindowPosition();
            UpdateMoodNotice(now);
        }
        void RecoverCorrosion()
        {
            corrosion=CorrosionPhase.None;rescueTaps=0;rescuePressed=false;
            hitAt=double.NegativeInfinity;art.EndCorrosion();
            Repressed=false;repressionElapsed=moodProgress=0;
            var area=ScreenRect(ScreenAt(motion.Position+Sole*PetScale).WorkingArea);
            motion.Position.Y=area.Bottom-Sole.Y*PetScale;grounded=true;
            ChangeMoodState(10,false);pendingGradeClip=null;
            ChangeClip(BaseClip);actionIn=Math.Max(3,actionIn);travelIn=Math.Max(2,travelIn);
            PlaceWand(0,0);wand.Show();
            if(panel!=null) panel.ShowOrders();
        }
        Point CorrosionPoint(IntPtr packed)
        {
            int xy=unchecked((int)packed.ToInt64());
            var client=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(
                new Point((short)xy,(short)(xy>>16)));
            return new Point(client.X/PetScale,client.Y/PetScale);
        }
        bool CorrosionPointer(int message,IntPtr packed)
        {
            double now=watch.Elapsed.TotalSeconds;
            AdvanceCorrosion(now);
            if(message==0x215 || message==0x1F) { rescuePressed=false;if(SerpentActive) ReleasePointer();return false; }
            if(message!=0x201 && message!=0x203 && message!=0x200 && message!=0x202) return false;
            var p=CorrosionPoint(packed);
            bool over=(corrosion==CorrosionPhase.Kneeling || corrosion==CorrosionPhase.Serpent) && art.HitsCorrosion(p);
            if(message==0x201 || message==0x203)
            {
                if(over)
                {
                    if(panel!=null) panel.Close();
                    if(SerpentActive){
                        Tick(now);InterruptAutomatic();motion.Press(Pointer(packed,true));
                    }
                    pressClient=p;SetCapture(handle);rescuePressed=GetCapture()==handle;
                    if(!rescuePressed && SerpentActive) ReleasePointer();
                }
            }
            else
            {
                if(SerpentActive && GetCapture()==handle){
                    Tick(now);motion.Move(Pointer(packed,false));
                    if(motion.State==DragMotion.Phase.Held) rescuePressed=false;
                }else if((p-pressClient).Length*PetScale>=5) rescuePressed=false;
                if(message==0x202)
                {
                    bool click=rescuePressed && over && GetCapture()==handle;
                    if(SerpentActive) click=ReleasePointer() && click;
                    rescuePressed=false;if(GetCapture()==handle) ReleaseCapture();
                    if(click)
                    {
                        hitAt=now;hitPoint=p;
                        art.RegisterCorrosionHit(p,corrosion==CorrosionPhase.Serpent,rescueTaps+1);
                        PlayMoodCue(MoodCue.CorrosionHit,stopWithAnimation:false);
                        rescueTaps++;
                        if(corrosion==CorrosionPhase.Kneeling && rescueTaps==10) RecoverCorrosion();
                        else{
                            if(corrosion==CorrosionPhase.Serpent && rescueTaps==20){
                                corrosion=CorrosionPhase.Recovering;
                                corrosionAt=landingAt=now;landingFrom=motion.Position.Y;landingLeft=motion.Position.X;
                                Repressed=false;repressionElapsed=0;automaticClip=false;
                                if(panel!=null) panel.ShowOrders();
                            }
                            SaveMoodClock();
                        }
                    }
                }
            }
            return true;
        }
    }
}
