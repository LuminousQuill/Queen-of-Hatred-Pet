using System;
using System.IO;
using System.Media;
using System.Security;
using Microsoft.Win32;

namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        const string PreferencesKey=@"Software\MagicGirlLove\Pet";
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ApprovalKey=@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        const string StartupName="MagicGirlLovePet";
        static readonly double[] PetScales={.75,1,1.3};
        readonly SoundPlayer chime=new SoundPlayer();
        double focusEnd=-1;
        int displayedSecond=-1;
        bool focusSalutePending;

        internal bool AutoMoveEnabled { get; private set; }
        internal bool SoundEnabled { get; private set; }
        internal int SoundVolume { get; private set; }
        internal int PetSize { get; private set; }
        internal double PetScale { get { return PetScales[PetSize]; } }
        internal string SettingsNotice { get; private set; }
        internal bool FocusRunning { get { return focusEnd>=0; } }
        internal int MoodBoxes { get { return art.Rig.MoodBoxes; } }
        internal MoodGrade Mood { get { return art.Rig.Mood; } }
        internal int FocusDurationSeconds { get; private set; }
        internal int FocusSecondsLeft
        {
            get { return Math.Max(0,(int)Math.Ceiling(focusEnd-watch.Elapsed.TotalSeconds)); }
        }

        static int ReadSetting(RegistryKey key,string name,int fallback,int max)
        {
            object value=key==null?null:key.GetValue(name);
            return value is int && (int)value>=0 && (int)value<=max?(int)value:fallback;
        }
        internal static bool IsSettingsAccessError(Exception ex)
        {
            return ex is UnauthorizedAccessException || ex is SecurityException || ex is IOException;
        }
        void InitializePetSettings()
        {
            RegistryKey key=null;
            try { key=Registry.CurrentUser.OpenSubKey(PreferencesKey); }
            catch(Exception ex)
            {
                if(!IsSettingsAccessError(ex)) throw;
                SettingsNotice="无法读取设置，本次使用默认值。";
            }
            using(key)
            {
                Topmost=ReadSetting(key,"Pinned",1,1)==1;
                AutoMoveEnabled=ReadSetting(key,"AutoMove",0,1)==1;
                SoundEnabled=ReadSetting(key,"Sound",1,1)==1;
                SoundVolume=ReadSetting(key,"Volume",100,100);
                PetSize=ReadSetting(key,"Size",1,2);
            }
            InitMoodClock();
            FocusDurationSeconds=25*60;
        }
        void SaveSetting(string name,int value)
        {
            try
            {
                using(var key=Registry.CurrentUser.CreateSubKey(PreferencesKey))
                    key.SetValue(name,value,RegistryValueKind.DWord);
            }
            catch(Exception ex)
            {
                if(!IsSettingsAccessError(ex)) throw;
                SettingsNotice="无法保存设置，当前修改仅在本次运行生效。";
            }
        }
        internal void SetAutoMove(bool enabled)
        {
            AutoMoveEnabled=enabled; SaveSetting("AutoMove",enabled?1:0);
        }
        internal void SetPinned(bool enabled)
        {
            Topmost=enabled; SaveSetting("Pinned",enabled?1:0);
        }
        internal void SetSound(bool enabled)
        {
            SoundEnabled=enabled; SaveSetting("Sound",enabled?1:0);
            if(!enabled) moodCues.SetVolume(0);
            if(actionTrack!=null) UpdateActionAudio(watch.Elapsed.TotalSeconds-clipAt);
            else if(enabled && !Corroded) PlayInteractionCue("Greet"); else chime.Stop();
            UpdateCorrosionAudio(watch.Elapsed.TotalSeconds);
        }
        internal void SetVolume(int value)
        {
            SoundVolume=Math.Max(0,Math.Min(100,value)); SaveSetting("Volume",SoundVolume);
            moodCues.SetVolume(SoundEnabled?SoundVolume:0);
            if(SoundVolume==0) chime.Stop();
            if(actionTrack!=null) UpdateActionAudio(watch.Elapsed.TotalSeconds-clipAt);
            UpdateCorrosionAudio(watch.Elapsed.TotalSeconds);
        }
        internal void SetPetSize(int index)
        {
            if(index==PetSize) return;
            double previous=PetScale; PetSize=index;
            ApplyPetScale(previous); SaveSetting("Size",index);
        }

        static string StartupCommand { get { return "\""+typeof(PetWindow).Assembly.Location+"\""; } }
        static bool StartupBlocked()
        {
            using(var key=Registry.CurrentUser.OpenSubKey(ApprovalKey))
            {
                var state=key==null?null:key.GetValue(StartupName) as byte[];
                return state!=null && state.Length>0 && (state[0]&1)!=0;
            }
        }
        internal bool StartupEnabled()
        {
            using(var key=Registry.CurrentUser.OpenSubKey(RunKey))
                return key!=null && string.Equals(key.GetValue(StartupName) as string,StartupCommand,
                    StringComparison.OrdinalIgnoreCase) && !StartupBlocked();
        }
        internal void SetStartup(bool enabled)
        {
            if(!enabled)
            {
                using(var key=Registry.CurrentUser.OpenSubKey(RunKey,true))
                    if(key!=null) key.DeleteValue(StartupName,false);
                return;
            }
            if(StartupCommand.Length>260) throw new PathTooLongException("请将桌宠移至较短的路径后重试。");
            using(var key=Registry.CurrentUser.CreateSubKey(RunKey))
                key.SetValue(StartupName,StartupCommand,RegistryValueKind.String);
            if(StartupBlocked())
                using(var key=Registry.CurrentUser.OpenSubKey(ApprovalKey,true))
                    if(key!=null) key.DeleteValue(StartupName,false);
        }

        internal void StartFocus(int seconds)
        {
            if(Corroded || FocusRunning || seconds<=0) return;
            FocusDurationSeconds=seconds;
            focusEnd=watch.Elapsed.TotalSeconds+seconds; displayedSecond=-1;
            focusSalutePending=false;
            BeginFocusIdle();
        }
        internal void CancelFocus()
        {
            focusEnd=-1;focusSalutePending=false;
            HideInsightMap();
            if(!Corroded && art.Rig.Clip==QueenRig.InsightCharge) EndClip();
        }
        void UpdateFocus()
        {
            if(FocusRunning)
            {
                int remaining=FocusSecondsLeft;
                if(remaining!=displayedSecond)
                {
                    displayedSecond=remaining;
                    if(remaining==0) {
                        focusEnd=-1;
                        int reward=FocusDurationSeconds<300?1:FocusDurationSeconds<600?3:5;
                        bool dim=Mood==MoodGrade.Poor;
                        moodStars.ShowInsight(InsightCenter(),PetScale,dim,reward);
                        PlayMoodCue(MoodCue.InsightComplete,false);
                        focusSalutePending=reward==5 && !dim;
                        HideInsightMap();
                        if(!focusSalutePending && art.Rig.Clip==QueenRig.InsightCharge) EndClip();
                    }
                    if(panel!=null) panel.RefreshFocus(remaining);
                }
            }
            if(focusSalutePending && !Repressed && !LongPerformance && !CastPointerBusy && !dropped && !WandLeading)
            {
                focusSalutePending=false;
                if(Mood!=MoodGrade.Poor) Play(QueenRig.InsightSalute);
                else if(art.Rig.Clip==QueenRig.InsightCharge) EndClip();
            }
        }

        // Two overlapping bell notes. Scale these PCM samples so the desktop audio mixer is untouched.
        void PlayInteractionCue(string clip)
        {
            if(!SoundEnabled || SoundVolume==0 || (clip!="Greet" && clip!="Cast")) return;
            const int rate=22050, count=11025;
            double pitch=clip=="Cast"?880:659.25;
            var stream=new MemoryStream(44+count*2);
            var writer=new BinaryWriter(stream);
            writer.Write("RIFF".ToCharArray()); writer.Write(36+count*2); writer.Write("WAVEfmt ".ToCharArray());
            writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(rate);
            writer.Write(rate*2); writer.Write((short)2); writer.Write((short)16);
            writer.Write("data".ToCharArray()); writer.Write(count*2);
            for(int i=0;i<count;i++)
            {
                double t=(double)i/rate;
                double sample=Bell(t,pitch)+.7*Bell(t-.085,pitch*1.5);
                writer.Write((short)(sample*85*SoundVolume*Math.Min(1,(count-i)/220.0)));
            }
            stream.Position=0;
            chime.Stop();
            var previous=chime.Stream;
            chime.Stream=stream;
            if(previous!=null) previous.Dispose();
            chime.Load(); chime.Play();
        }
        static double Bell(double time,double hz)
        {
            if(time<=0) return 0;
            return Math.Sin(2*Math.PI*hz*time)*Math.Min(1,time*200)*Math.Exp(-11*time);
        }
        void ClosePetSettings()
        {
            SaveMoodClock();
            CancelFocus();
            moodCues.Dispose();
            corrosionVoice.Dispose();serpentActionSound.Dispose();
            StopActionAudio(); actionPlayer.Dispose();
            chime.Stop();
            if(chime.Stream!=null) chime.Stream.Dispose();
            chime.Dispose();
        }
    }
}
