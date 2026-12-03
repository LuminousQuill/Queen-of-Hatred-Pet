using System;

namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        // The snake can bite while the one-shot sound from the cracked heart is still ringing.
        readonly CorrosionCue corrosionVoice=new CorrosionCue(),serpentActionSound=new CorrosionCue();

        void UpdateCorrosionAudio(double now)
        {
            if(!Corroded && !corrosionVoice.Active && !serpentActionSound.Active) return;
            int volume=SoundEnabled?SoundVolume:0;
            string voice=null,action=null;
            double start=corrosionAt;
            if(corrosion==CorrosionPhase.Kneeling) voice="CorrosionCry";
            else if(corrosion==CorrosionPhase.Recovering){
                if(now-start<QueenArt.RecoverySealEnd) voice="SerpentRecovery";
            }else if(corrosion==CorrosionPhase.Transforming || SerpentActive){
                start+=QueenArt.HeartSplit-(SerpentActive?ChangeSeconds:0);
                if(now>=start && now-start<1.48) voice="CorrosionReveal";
                if(SerpentActive && now<serpentGestureUntil){
                    if(serpentGesture=="Bite") action="SerpentBite";
                    else if(serpentGesture==SerpentPetMotion.Ray) action="SerpentRay";
                }
            }
            corrosionVoice.Sync(voice,start,now,volume,Corroded?0:.30);
            serpentActionSound.Sync(action,serpentGestureAt,now,volume,0);
        }

        sealed class CorrosionCue : IDisposable
        {
            readonly MoodCueAudio player=new MoodCueAudio();
            string track;
            double started,fadeAt=-1;
            int gain;
            internal bool Active { get { return track!=null; } }

            internal void Sync(string next,double start,double now,int volume,double release)
            {
                if(next==null && track==null) return;
                player.CollectFinished();
                if(next==null && release>0 && gain>0 && volume>0){
                    if(fadeAt<0) fadeAt=now;
                    int tail=(int)(volume*Math.Max(0,1-(now-fadeAt)/release));
                    if(tail>0){
                        if(tail!=gain) player.SetVolume(tail);
                        gain=tail;return;
                    }
                }
                fadeAt=-1;
                if(track!=next || (next!=null && Math.Abs(start-started)>.001)){
                    player.EndAnimation();track=next;started=start;gain=0;
                }
                if(track==null || gain==volume) return;
                if(gain==0) player.PlayTrack(track,Math.Max(0,now-started),volume,true);
                else player.SetVolume(volume);
                gain=volume;
            }

            public void Dispose() { player.Dispose(); }
        }
    }
}
