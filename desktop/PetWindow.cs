using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace MagicGirlLove
{
    sealed partial class PetWindow : Window
    {
        const double ArtWidth=QueenArt.CanvasWidth, ArtHeight=QueenArt.CanvasHeight;
        // Shoe contact in the neutral pose, measured on the unscaled alpha image.
        static readonly Vector Sole=new Vector(142,334);
        readonly QueenArt art=new QueenArt();
        readonly DragMotion motion=new DragMotion();
        readonly Stopwatch watch=Stopwatch.StartNew();
        internal readonly ImageSource Portrait=QueenRig.LoadImage("portrait.png");
        double last, clipAt, painted=-1, nextPaint;
        Matrix pressScale;
        IntPtr handle;
        ControlWindow panel;
        WandWindow wand;
        readonly WandSpell spell=new WandSpell();
        readonly HeartDanceLight heartLight=new HeartDanceLight();
        readonly StarMapLight starMapLight=new StarMapLight();
        CastLightWindow castLight;
        int castDirection;
        Point castOrigin;
        internal bool WandLeading { get; private set; }
        internal bool WandHeld { get { return wand!=null && wand.Held; } }
        internal bool LongPerformance { get { return art.Rig.Clip==ArcanaRhythm.Clip || art.Rig.Clip==LoveHateCast.Clip; } }
        bool CastPointerBusy { get { return motion.State!=DragMotion.Phase.Rest || (wand!=null && wand.Pressed); } }
        internal int WandLookDirection { get; private set; }
        const double ChestX=127;
        double leadReach=121, leadHeight=190;
        internal Point WandLeadTarget
        {
            get { return wand.Center-new Vector(ChestX+WandLookDirection*leadReach,leadHeight)*PetScale; }
        }
        [StructLayout(LayoutKind.Sequential)] struct NativePoint { public int X,Y; }
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window,ref NativePoint point);
        [DllImport("user32.dll")] static extern IntPtr SetCapture(IntPtr window);
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr GetCapture();

        void SizeArtStage()
        {
            Width=ArtWidth*PetScale; Height=ArtHeight*PetScale;
        }
        public PetWindow()
        {
            moodMagicIn=NextMoodMagicDelay(choices);
            Title="憎恶女王"; Width=ArtWidth; Height=ArtHeight;
            WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true; Background=Brushes.Transparent;
            ShowInTaskbar=false; Topmost=true; ShowActivated=false;
            WindowStartupLocation=WindowStartupLocation.Manual;
            art.Width=ArtWidth; art.Height=ArtHeight;
            art.Opacity=0;
            stage.Children.Add(art);
            Content=new Viewbox { Child=stage, ClipToBounds=true };
            InitializePetSettings();
            SizeArtStage();
            var work=SystemParameters.WorkArea;
            Left=work.Right-Width-18; Top=work.Bottom-Sole.Y*PetScale;
            motion.Position=new Point(Left+QueenArt.LeftGutter*PetScale,Top);
            SourceInitialized+=delegate {
                var source=(HwndSource)PresentationSource.FromVisual(this);
                handle=source.Handle; source.AddHook(Observe);
            };
            Loaded+=delegate {
                wand=new WandWindow(this,art.Rig.WandScale*art.Rig.RootScale.X);
                wand.Opacity=0;
                wand.Effects.Children.Add(heartLight);
                wand.Effects.Children.Add(starMapLight);
                wand.Effects.Children.Add(spell);
                art.UpdateFace(0); art.Frame(0,0,0);
                PlaceWand(0,0);
                wand.Show();
                castLight=new CastLightWindow(this);
                castLight.SetBounds(ScreenRect(ScreenAt(motion.Position+Sole*PetScale).Bounds));
                WindowPlacement.PrepareHidden(castLight);
                StartMoodPerformance();
                StartPetChat();
                if(MoodBoxes==0) { StartCorrosion(restoredAge);PaintCorrosion(watch.Elapsed.TotalSeconds); }
                else if(Repressed) art.Frame(0,0,0);
                AddCurtain();appearanceAt=watch.Elapsed.TotalSeconds;
                SampleAppearance(appearanceAt);
                last=watch.Elapsed.TotalSeconds;
                CompositionTarget.Rendering+=Frame;
            };
            Closing+=BeginDeparture;
            Closed+=delegate {
                if(departureTimer!=null) departureTimer.Stop();
                CompositionTarget.Rendering-=Frame;
                ClosePetChat(); ClosePetSettings();
            };
            PreviewKeyDown+=Keys;
        }

        void EndClip()
        {
            ChangeClip(BaseClip);
        }

        internal void ApplyPetScale(double previousScale)
        {
            motion.Translate(Sole*(previousScale-PetScale));
            SizeArtStage();
            if(LoveShot.UsesSwing(art.Rig.Clip)) FitLoveShot();
            SyncWindowPosition();
            if(panel!=null && panel.IsLoaded) PlacePanel(panel);
        }
        void SyncWindowPosition()
        {
            double offset=corrosion==CorrosionPhase.Transforming?art.ChangeWindowX:0;
            WindowPlacement.Move(this,handle,motion.Position.X+(offset-QueenArt.LeftGutter)*PetScale,motion.Position.Y);
        }
        internal void Keys(object sender,KeyEventArgs e)
        {
            if(departing) {e.Handled=true;return;}
            if((Corroded || Repressed) && e.Key!=Key.Escape) return;
            if(LongPerformance)
            {
                var key=e.Key==Key.System?e.SystemKey:e.Key;
                if(key==Key.F11 && art.Rig.Clip==LoveHateCast.Clip && !art.Rig.LoveHate.FullScore && !e.IsRepeat) AdvanceLoveHate();
                e.Handled=(key>=Key.F2 && key<=Key.F12) || (key==Key.Escape && panel==null);
                return;
            }
            if(e.Key==Key.F11)
            {
                if(!e.IsRepeat) BeginLoveHate((Keyboard.Modifiers&ModifierKeys.Shift)==0);
            }
            else if(e.Key==Key.F2 || (e.Key==Key.System && e.SystemKey==Key.F2))
            {
                bool altPreview=Keyboard.Modifiers==ModifierKeys.Alt || Keyboard.Modifiers==(ModifierKeys.Alt|ModifierKeys.Shift);
                if(e.Key==Key.System && !altPreview) return;
                bool second=(Keyboard.Modifiers&ModifierKeys.Shift)!=0;
                bool painted=(Keyboard.Modifiers&ModifierKeys.Control)!=0;
                if(second && !painted && !altPreview && !grounded) return;
                if(!e.IsRepeat && !FocusRunning && motion.State!=DragMotion.Phase.Held && !WandHeld)
                {
                    FinishWandLead();
                    if(panel!=null) { panel.Close(); Activate(); }
                    if(altPreview && second) Play(grounded?"HeartAche":"BrushTear");
                    else if(altPreview) Play(grounded?"SideSit":"BreezeGlide");
                    else if(painted && second) Play(grounded?"EarListen":"KneeFloat");
                    else if(painted) Play(grounded?"SkirtSalute":"StarWish");
                    else Play(grounded ? (second?"BeatPractice":"RibbonRehearsal") : "StarMap");
                    automaticClip=true;
                    actionIn=Math.Max(actionIn,art.Rig.Duration+3);
                }
            }
            else if(e.Key==Key.F3 || e.Key==Key.F4 || e.Key==Key.F5 || e.Key==Key.F9)
            {
                if(motion.State==DragMotion.Phase.Held || WandHeld) return;
                FinishWandLead();
                if(panel!=null) panel.Close();
                if(e.Key!=Key.F9 || !e.IsRepeat)
                    Play(e.Key==Key.F3?"Greet":e.Key==Key.F4?"Hop":e.Key==Key.F5?"Cast":"HeartDance");
            }
            else if(e.Key==Key.F6 || e.Key==Key.F7 || e.Key==Key.F8)
            {
                if(!e.IsRepeat)
                {
                    if(art.Rig.IsPaintedGesture) Play(BaseClip);
                    art.PlayFace(e.Key==Key.F6?FaceMood.Cheer:e.Key==Key.F7?FaceMood.Surprise:FaceMood.Focus,watch.Elapsed.TotalSeconds);
                }
            }
            else if(e.Key==Key.F10 || (e.Key==Key.System && e.SystemKey==Key.F10 && Keyboard.Modifiers==ModifierKeys.None))
            {
                if(!e.IsRepeat) BeginLoveShot();
            }
            else if(e.Key==Key.F12)
            {
                if(!e.IsRepeat) BeginRhythm();
            }
            else if(e.Key==Key.Escape && panel==null && art.Rig.Clip==LoveShot.Clip) Play(BaseClip);
            else if(e.Key==Key.Escape && panel==null) Close();
            else return;
            e.Handled=true;
        }
        void Play(string clip)
        {
            if(Corroded || (LongPerformance && !Repressed)) return;
            ChangeClip(clip);
        }
        void ChangeClip(string clip)
        {
            if(Repressed && clip!="RepressHold" && clip!="RepressCry") return;
            LeaveMoodClip(clip);
            if(art.Rig.Clip==LoveShot.Clip) ClearLoveShot();
            if(clip==LoveShot.Clip) PrepareLoveShot();
            StopActionAudio();
            if(clip==ArcanaRhythm.Clip) justiceShot=!justiceShot;
            voiceBeat=-1;
            automaticClip=false;
            if(castLight!=null && castLight.IsVisible && clip!=LoveHateCast.Clip && clip!=ArcanaRhythm.Clip) castLight.Hide();
            if(clip=="HeartDance") art.Rig.DanceInAir=!grounded;
            art.Rig.Clip=clip=="Greet" && !grounded?"GreetAir":clip;
            clipAt=watch.Elapsed.TotalSeconds;
            PlayInteractionCue(clip);
        }
        internal void BeginLoveHate(bool timed)
        {
            if(Repressed || CastPointerBusy || LongPerformance) return;
            FinishWandLead();
            if(panel!=null) { panel.Close(); Activate(); }
            LocateCast(720); art.Rig.LoveHate.Begin(timed); Play(LoveHateCast.Clip);
        }
        void BeginRhythm()
        {
            if(Repressed || CastPointerBusy || LongPerformance) return;
            FinishWandLead();
            if(panel!=null) { panel.Close(); Activate(); }
            LocateCast(520);
            castOrigin.Y=motion.Position.Y+(104-motion.Lift)*PetScale;
            Play(ArcanaRhythm.Clip);
        }
        void LocateCast(double reach)
        {
            var torso=motion.Position+new Vector(ChestX,170)*PetScale;
            var screen=ScreenRect(ScreenAt(torso).Bounds);
            castDirection=art.Rig.Facing<0?-1:1;
            double left=torso.X-screen.Left,right=screen.Right-torso.X;
            if((castDirection<0?left:right)<reach*PetScale) castDirection=left>right?-1:1;
            turnDirection=castDirection;
            art.Rig.SetFacing(castDirection);
            castOrigin=motion.Position+((Vector)art.Rig.CastAnchor(castDirection)-new Vector(0,motion.Lift))*PetScale;
        }
        internal void AdvanceLoveHate()
        {
            if(art.Rig.Clip==LoveHateCast.Clip)
                art.Rig.LoveHate.Advance(watch.Elapsed.TotalSeconds-clipAt);
        }
        void PlaceCastLight(double t)
        {
            bool rhythm=art.Rig.Clip==ArcanaRhythm.Clip;
            if(!rhythm && art.Rig.Clip!=LoveHateCast.Clip) return;
            if(art.EffectRange==0 || art.Rig.OnRestingWand) { if(castLight!=null && castLight.IsVisible) castLight.Hide();return; }
            var torso=motion.Position+new Vector(ChestX,170)*PetScale;
            var screen=ScreenRect(ScreenAt(torso).Bounds);
            castLight.Place(screen);
            double margin=Math.Min(34*PetScale,screen.Height/2);
            if(rhythm)
            {
                Point origin=castOrigin-new Vector(screen.Left,screen.Top);
                Point pet=motion.Position-new Vector(screen.Left,screen.Top);
                castLight.Light.SampleRhythm(art.Rig,t,pet,origin,castDirection,PetScale,art.EffectRange,motion.Lift);
                return;
            }
            castLight.Light.Sample(art.Rig.LoveHate,t,new Point(castOrigin.X-screen.Left,Limit(castOrigin.Y-screen.Top,margin,screen.Height-margin)),
                castDirection,PetScale,art.EffectRange);
        }
        double Tick(double now)
        {
            double dt=now-last;
            motion.Advance(dt); last=now;
            return Math.Min(dt,.12);
        }
        Point Pointer(IntPtr lp,bool first)
        {
            int bits=unchecked((int)lp.ToInt64());
            var p=new NativePoint {X=(short)(bits&65535),Y=(short)(bits>>16)};
            ClientToScreen(handle,ref p);
            if(first) pressScale=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
            // Window motion and the 5-DIP threshold use desktop DIPs at every pet size.
            return pressScale.Transform(new Point(p.X,p.Y));
        }
        void MovePointer(IntPtr lp)
        {
            bool wasHeld=motion.State==DragMotion.Phase.Held;
            motion.Move(Pointer(lp,false));
            if(!wasHeld && motion.State==DragMotion.Phase.Held) Play("Drag");
        }
        internal void OnWandGrab(Point gripCenter)
        {
            ChatActivity();
            if(panel!=null) panel.Close();
            InterruptAutomatic();
            var socket=(gripCenter-motion.Position)/PetScale;
            leadHeight=Limit(socket.Y,148,218);
            leadReach=Limit(Math.Abs(socket.X-ChestX),88,138);
            WandLookDirection=socket.X<ChestX?-1:1;
            WandLeading=true;
        }
        internal void OnWandRelease()
        {
            // The staff retains its own momentum. The follower releases the lead when it arrives.
            UpdateWandLook();
        }
        internal void OnWandClick()
        {
            ChatActivity();
            if(panel!=null) panel.Close();
            FinishWandLead();
            InterruptAutomatic();
            PlayTouchReaction();
        }
        void PlayTouchReaction()
        {
            if(FocusRunning) return;
            Play(Mood==MoodGrade.Poor?QueenRig.WithdrawTap:QueenRig.KissTap);
        }
        internal void OnWandMenu() { OpenPanel(); }
        internal void FinishWandLead()
        {
            if(!WandLeading) return;
            WandLeading=false;
            wand.EndLead();
        }
        void UpdateWandLook()
        {
            if(!WandLeading) return;
            double dx=(wand.Center.X-motion.Position.X)/PetScale-ChestX;
            if(Math.Abs(dx)>40) WandLookDirection=dx<0?-1:1;
        }
        void PlaceWand(double t,double elapsed)
        {
            var rig=art.Rig;
            var local=new Vector(rig.Root.X+rig.WandPosition.X*rig.RootScale.X,
                rig.Root.Y+rig.WandPosition.Y*rig.RootScale.Y-motion.Lift);
            var home=motion.Position+local*PetScale;
            bool shot=LoveShot.UsesSwing(rig.Clip);
            bool localWand=rig.Clip=="RepressHold" || rig.OnRestingWand;
            double step=Math.Max(0,elapsed)/.32;
            moodWandFade=localWand?Math.Min(1,moodWandFade+step):Math.Max(0,moodWandFade-step);
            wand.BlendShot(Math.Max(art.ShotOpacity,moodWandFade),shot || localWand || Repressed);
            if(rig.Clip=="RepressCry") PlaceFallenWand(t);
            else if(!shot && !localWand) wand.UpdatePose(home,rig.WandAngle,PetScale,motion.Position,
                motion.State==DragMotion.Phase.Held,elapsed,rig.Clip);
            spell.Update(wand,rig,t,PetScale,art.EffectRange);
            starMapLight.Update(wand,rig,t,PetScale,art.EffectRange);
            heartLight.Update(wand,rig,t,PetScale,art.EffectRange,
                motion.Position+new Vector(ChestX+9*rig.Facing,170-motion.Lift)*PetScale);
        }
        bool ReleasePointer()
        {
            if(motion.State==DragMotion.Phase.Held) dropped=true;
            return motion.Release();
        }
        IntPtr Observe(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled)
        {
            if(departing && msg==0x84) {handled=true;return new IntPtr(-1);}
            if(departing && msg>=0x200 && msg<=0x20E) {handled=true;return IntPtr.Zero;}
            if(Corroded && msg==0x84 && GetCapture()!=hwnd)
            {
                int packed=unchecked((int)lp.ToInt64());
                var local=art.PointFromScreen(new Point((short)packed,(short)(packed>>16)));
                handled=true;return new IntPtr(art.HitsCorrosion(local)?1:-1);
            }
            if(Corroded && CorrosionPointer(msg,lp)) {handled=true;return IntPtr.Zero;}
            switch(msg)
            {
                case 0x201: // WM_LBUTTONDOWN
                    if(LongPerformance) { handled=true; break; }
                    ChatActivity();
                    if(panel!=null) panel.Close();
                    FinishWandLead();
                    Activate(); Tick(watch.Elapsed.TotalSeconds); InterruptAutomatic();
                    motion.Press(Pointer(lp,true)); SetCapture(hwnd); handled=true; break;
                case 0x200:
                    if(GetCapture()==hwnd) { Tick(watch.Elapsed.TotalSeconds); MovePointer(lp); handled=true; }
                    break;
                case 0x202:
                    if(GetCapture()==hwnd)
                    {
                        Tick(watch.Elapsed.TotalSeconds); MovePointer(lp);
                        bool click=ReleasePointer(); ReleaseCapture(); if(click) PlayTouchReaction();
                        handled=true;
                    }
                    break;
                case 0x215: // WM_CAPTURECHANGED
                    ReleasePointer(); break;
                case 0x205: OpenPanel(); handled=true; break;
            }
            return IntPtr.Zero;
        }
        void Frame(object sender,EventArgs e)
        {
            double now=watch.Elapsed.TotalSeconds;
            // Schedule paints by WPF's presentation timestamp. Mouse messages and
            // native window moves can delay callback delivery, especially at 120 Hz.
            var rendering=e as RenderingEventArgs;
            double present=rendering==null?now:rendering.RenderingTime.TotalSeconds;
            double period=motion.State==DragMotion.Phase.Held || WandLeading?1.0/120:1.0/60;
            if(present<nextPaint-.1) nextPaint=present;
            if(present+.0005<nextPaint) return;
            nextPaint=present-nextPaint>=period?present+period:nextPaint+period;
            if(starCurtain!=null) SampleAppearance(now);
            if(departing) return;
            double elapsed=painted<0?0:now-painted;
            painted=now;
            TickMoodClock(elapsed);
            moodCues.CollectFinished();
            if(Corroded) { PaintCorrosion(now);UpdateCorrosionAudio(now);return; }
            if(corrosionVoice.Active || serpentActionSound.Active) UpdateCorrosionAudio(now);
            moodStars.Update(elapsed);
            double dt=Tick(now);
            UpdateWandLook();
            UpdateFocus();
            UpdateDesktop(now,dt);
            SyncWindowPosition();
            double t=Math.Max(0,now-clipAt);
            // The ground chase samples idle arms by time and footsteps by distance.
            if(!art.Rig.IsMoodPerformance && !art.Rig.IsInsightPose && art.Rig.Clip!="FollowWandGround" && art.Rig.Clip!=LoveHateCast.Clip && art.Rig.Clip!=ArcanaRhythm.Clip && art.Rig.Clip!=LoveShot.Clip) t%=art.Rig.Duration;
            UpdateActionAudio(t);
            art.UpdateFace(now);
            art.Frame(t,motion.Lift,motion.Follow);
            UpdateMoodNotice(now);
            if(chat!=null && chat.IsVisible && (chat.ShowingWhisper || chatPetPosition!=motion.Position || chatPetScale!=PetScale))
                PlaceChat(chat);
            PlaceWand(art.Rig.DrawingTime,elapsed);
            PlaceInsightMap(now);
            PlaceSwingOverhang();
            DrawMoodStars(t);
            if(art.Rig.Clip==LoveShot.Clip) PlaceLoveShot(t);
            PlaceCastLight(art.Rig.DrawingTime);
            UpdateVoice(t);
        }
        internal void PlacePanel(Window w)
        {
            var space=ScreenAt(motion.Position+Sole*PetScale);
            var work=ScreenRect(space.WorkingArea);
            double x=motion.Position.X+QueenArt.RigWidth*PetScale*.79;
            if(x+w.Width>work.Right-6) x=motion.Position.X+QueenArt.RigWidth*PetScale*.21-w.Width;
            w.Left=Math.Max(work.Left+4,Math.Min(x,work.Right-w.Width-4));
            w.Top=Math.Max(work.Top+4,Math.Min(Top+Height*.35-w.ActualHeight/2,work.Bottom-w.ActualHeight-4));
        }
        void OpenPanel()
        {
            ChatActivity();
            InterruptAutomatic();
            if(panel!=null) {panel.ShowOrders();panel.Activate();return;}
            panel=new ControlWindow(this);
            panel.PreviewKeyDown+=Keys; panel.Closed+=delegate { panel=null; };
            panel.Show(); if(panel!=null) panel.Activate();
        }
    }
}
