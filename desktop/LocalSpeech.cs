using System;
using System.Windows;
using System.Windows.Threading;

namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        readonly DispatcherTimer idleClock=new DispatcherTimer {Interval=TimeSpan.FromSeconds(3)};
        QueenChatWindow chat;
        string lastWhisper="";
        DateTime idleDue,compactUntil;
        string shownIdle="";
        void StartPetChat()
        {
            chat=new QueenChatWindow(this);
            ScheduleNextIdleLine(); idleClock.Tick+=CheckIdle; idleClock.Start();
        }
        void ClosePetChat()
        {
            idleClock.Stop();
        }
        void ChatActivity()
        {
        }
        void ScheduleNextIdleLine()
        {
            idleDue=DateTime.UtcNow.AddMinutes(6+choices.NextDouble()*4);
        }
        bool ActionPending { get { return false; } }
        bool HoldingWorkPose { get { return false; } }
        bool ChatOccupied { get { return false; } }
        bool DialogueFree() { return chat!=null && panel==null; }
        Point chatPetPosition;
        double chatPetScale;
        internal void PlaceChat(QueenChatWindow window)
        {
            if(PresentationSource.FromVisual(this)==null) return;
            chatPetPosition=motion.Position; chatPetScale=PetScale;
            var head=motion.Position+new Vector(135,90)*PetScale;
            var screenAnchor=window.ShowingWhisper?motion.Position+new Vector(ChestX,170)*PetScale:head;
            var area=ScreenRect(ScreenAt(screenAnchor).WorkingArea);
            if(window.ShowingWhisper)
            {
                PlaceWhisper(window,area);return;
            }
            double x=head.X+55*PetScale;
            if(x+window.Width>area.Right-5) x=head.X-55*PetScale-window.Width;
            window.Left=Limit(x,area.Left+4,area.Right-window.Width-4);
            window.Top=Limit(head.Y-Math.Max(90,window.ActualHeight),area.Top+4,area.Bottom-Math.Max(90,window.ActualHeight)-4);
        }
        void PlaceWhisper(QueenChatWindow window,Rect area)
        {
            bool cast=art.Rig.Clip==LoveHateCast.Clip || art.Rig.Clip==ArcanaRhythm.Clip;
            int heading=cast?castDirection:art.Rig.FacingTarget;
            var face=motion.Position+((Vector)art.Rig.SpeechHead-new Vector(0,motion.Lift))*PetScale;
            var portrait=new Rect(face.X-39*PetScale,face.Y-30*PetScale,78*PetScale,125*PetScale);
            var stage=Rect.Empty;
            if(cast)
            {
                stage=new Rect(new Point(castOrigin.X+heading*75*PetScale,castOrigin.Y-225*PetScale),
                    new Point(heading>0?area.Right:area.Left,castOrigin.Y+225*PetScale));
            }
            var size=new Size(window.Width,window.Height);
            double bestMiss=double.PositiveInfinity,bestCover=double.PositiveInfinity;
            Point best=new Point();int bestSide=1;bool bestAbove=true;
            for(int i=0;i<10;i++)
            {
                // Use the visible part of the character if all six usual head anchors are clipped.
                if(i==6 && bestMiss<.01) break;
                int side=i%2==0?-heading:heading;
                bool above=i<4 || i==6 || i==7;
                var ray=i<2?new Vector(.48*side,-1):new Vector(side,above?-.22:.12);
                Point edge=motion.Position+(Vector)art.SpeechEdge(ray)*PetScale;
                var tip=window.WhisperTip(side,above);
                double reach=0;
                if(i>=6)
                {
                    var min=new Point(area.Left+2+tip.X,area.Top+2+tip.Y);
                    var max=new Point(area.Right-size.Width-2+tip.X,area.Bottom-size.Height-2+tip.Y);
                    if(min.X>max.X || min.Y>max.Y) continue;
                    var bounds=new Rect((Point)((min-motion.Position)/PetScale),(Point)((max-motion.Position)/PetScale));
                    Point contact;
                    if(!art.TrySpeechContact(bounds,(Point)((edge-motion.Position)/PetScale),out contact)) continue;
                    var visible=motion.Position+(Vector)contact*PetScale;
                    reach=(visible-edge).LengthSquared;
                    edge=visible;
                }
                var at=new Point(Limit(edge.X-tip.X,area.Left+2,area.Right-size.Width-2),
                    Limit(edge.Y-tip.Y,area.Top+2,area.Bottom-size.Height-2));
                double miss=(at+(Vector)tip-edge).LengthSquared;
                var bubble=new Rect(at,size);
                var person=Rect.Intersect(bubble,portrait);var effects=Rect.Intersect(bubble,stage);
                double cover=(person.IsEmpty?0:4*person.Width*person.Height)+(effects.IsEmpty?0:effects.Width*effects.Height)+4*reach;
                if(miss<bestMiss-.01 || (miss<=bestMiss+.01 && cover<bestCover))
                {best=at;bestSide=side;bestAbove=above;bestMiss=miss;bestCover=cover;}
                if(bestMiss<.01 && bestCover==0) break;
            }
            window.PlaceWhisper(best,bestSide,bestAbove);
        }
        bool CanWhisper()
        {
            return !Corroded && DialogueFree() && !FocusRunning && panel==null && !WandHeld && !WandLeading && motion.State==DragMotion.Phase.Rest &&
                !ActionPending &&
                art.Rig.Clip==BaseClip && !(chat.IsVisible && compactUntil>DateTime.UtcNow);
        }
        void CheckIdle(object sender,EventArgs e)
        {
            if(chat==null) return;
            if(compactUntil!=DateTime.MinValue && DateTime.UtcNow>compactUntil)
            {
                if(shownIdle.Length>0
                ) { chat.Hide(); shownIdle=""; }
                compactUntil=DateTime.MinValue;
            }
            if(arrivalPending && DateTime.UtcNow>=arrivalDue && CanWhisper() && art.Rig.Clip==BaseClip)
            {
                DisplayIdle(art.Rig.Mood==MoodGrade.Poor?QueenVoice.QuietArrival:QueenVoice.Arrival,BubbleOrigin.Local,8);
                arrivalPending=false;
                return;
            }
            if(DateTime.UtcNow<idleDue || !CanWhisper()) return;
            ScheduleNextIdleLine();
            DisplayIdle(QueenVoice.Idle(art.Rig.Mood,lastWhisper,choices),BubbleOrigin.Local,10);
        }
        void DisplayIdle(string line,BubbleOrigin origin,double seconds)
        {
            if(Corroded) return;
            string words=line.Trim();
            if(words.Length>120 || (seconds==35 && words==lastWhisper)) return;
            lastWhisper=shownIdle=words;
            chat.Whisper(shownIdle,origin);
            compactUntil=DateTime.UtcNow.AddSeconds(seconds);
        }
    }
}
