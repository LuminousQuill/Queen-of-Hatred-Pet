using System;
using System.IO;
using System.Media;

namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        readonly SoundPlayer actionPlayer=new SoundPlayer();
        string actionTrack;
        int actionVolume;
        long holdCycle;
        bool justiceShot;

        void StopActionAudio()
        {
            if(actionTrack==null) return;
            actionPlayer.Stop();
            var previous=actionPlayer.Stream;
            actionPlayer.Stream=null;
            if(previous!=null) previous.Dispose();
            actionTrack=null;
        }

        void UpdateActionAudio(double age)
        {
            var rig=art.Rig;
            if(rig.OnRestingWand) { StopActionAudio();return; }
            string track;
            long cycle=0;
            if(rig.Clip=="HeartDance") track="Entrance";
            else if(rig.Clip==QueenRig.KissTap) track=QueenRig.KissTap;
            else if(rig.Clip==ArcanaRhythm.Clip) track=justiceShot?"RhythmJustice":"RhythmLove";
            else if(rig.Clip==LoveHateCast.Clip && rig.LoveHate.FullScore) track=LoveHateCast.Clip;
            else if(rig.Clip==LoveHateCast.Clip)
            {
                var cast=rig.LoveHate;
                track=cast.Stage.ToString();
                double stageAge=cast.Age(age);
                if(cast.Stage<CastStage.HeartPose && cast.ChargeHoldAge(age)>=0)
                {
                    track="ChargeHold";
                    double holdAge=cast.ChargeHoldAge(age);
                    cycle=(long)(holdAge/7.92);
                    stageAge=holdAge%7.92;
                }
                age=stageAge;
            }
            else { StopActionAudio(); return; }

            int volume=SoundEnabled?SoundVolume:0;
            bool changed=track!=actionTrack || cycle!=holdCycle || volume!=actionVolume;
            holdCycle=cycle;
            if(!changed) return;
            StopActionAudio();
            actionTrack=track; actionVolume=volume;
            if(volume==0) return;

            // Restart at the displayed frame after a manual advance, mute or volume change.
            using(var resource=typeof(PetWindow).Assembly.GetManifestResourceStream("action-"+track+".wav"))
            using(var reader=new BinaryReader(resource))
            {
                const int headerSize=44,rate=44100;
                byte[] header=reader.ReadBytes(headerSize);
                long skip=2*(long)(rate*Math.Max(0,age));
                if(skip>=resource.Length-headerSize) return;
                resource.Position=headerSize+skip;
                byte[] data=reader.ReadBytes((int)(resource.Length-resource.Position));
                BitConverter.GetBytes(data.Length+36).CopyTo(header,4);
                BitConverter.GetBytes(data.Length).CopyTo(header,40);
                if(volume!=100)
                {
                    for(int i=0;i<data.Length;i+=2)
                    {
                        int sample=(short)(data[i]|data[i+1]<<8)*volume/100;
                        data[i]=(byte)sample; data[i+1]=(byte)(sample>>8);
                    }
                }
                var wave=new MemoryStream(header.Length+data.Length);
                wave.Write(header,0,header.Length); wave.Write(data,0,data.Length); wave.Position=0;
                actionPlayer.Stream=wave; actionPlayer.Load(); actionPlayer.Play();
            }
        }
    }
}
