using System;
using System.Globalization;
using Microsoft.Win32;

namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        // Both editions can run at once and advance their own pet's clock.
        const string MoodClockSetting="MoodClock";
        bool moodClockReady;
        double moodProgress; // Fraction of one loss interval, retained when its rate changes.
        double repressionElapsed;
        internal const int EgoCost=70;
        internal long EarnedPeBoxes { get; private set; }
        internal bool EgoUnlocked { get; private set; }
        internal long AvailablePeBoxes { get { return EarnedPeBoxes-(EgoUnlocked?EgoCost:0); } }
        internal long RepressionSeconds { get { return (long)repressionElapsed; } }
        internal bool Repressed { get; private set; }

        internal void InitMoodClock()
        {
            if(moodClockReady) return;
            moodClockReady=true;
            try
            {
                using(var key=Registry.CurrentUser.OpenSubKey(PreferencesKey))
                {
                    art.Rig.MoodBoxes=ReadSetting(key,"MoodBoxes",QueenRig.InitialMoodBoxes,QueenRig.MoodCapacity);
                    var state=key==null?null:key.GetValue(MoodClockSetting) as string[];
                    int boxes; double progress;
                    if(state==null || (state.Length!=3 && state.Length!=4 && state.Length!=6 && state.Length!=9) ||
                       !int.TryParse(state[0],NumberStyles.None,CultureInfo.InvariantCulture,out boxes) || boxes>QueenRig.MoodCapacity ||
                       (state[1]!="1" && state[1]!="0") ||
                       !double.TryParse(state[2],NumberStyles.Float,CultureInfo.InvariantCulture,out progress) ||
                       !(progress>=0 && progress<1)) return;
                    art.Rig.MoodBoxes=boxes; Repressed=state[1]=="1"; moodProgress=boxes==0?0:progress;
                    double active;
                    if(Repressed && state.Length>=4 && double.TryParse(state[3],NumberStyles.Float,CultureInfo.InvariantCulture,out active)
                        && active>=0 && active<long.MaxValue) repressionElapsed=active;
                    long total;
                    if(state.Length>=6 && long.TryParse(state[4],NumberStyles.None,CultureInfo.InvariantCulture,out total))
                    {
                        EarnedPeBoxes=total;
                        EgoUnlocked=state[5]=="1" && total>=EgoCost;
                        ReadCorrosion(state);
                    }
                }
            }
            catch(Exception ex)
            {
                if(!IsSettingsAccessError(ex)) throw;
                SettingsNotice="无法读取心情记录，本次使用默认值。";
            }
        }
        bool SaveMoodClock()
        {
            if(!moodClockReady) return false;
            try
            {
                // One registry write keeps the opening cost, mode and clock in sync.
                var state=new[]{MoodBoxes.ToString(CultureInfo.InvariantCulture),Repressed?"1":"0",
                    moodProgress.ToString("R",CultureInfo.InvariantCulture),repressionElapsed.ToString("R",CultureInfo.InvariantCulture),
                    EarnedPeBoxes.ToString(CultureInfo.InvariantCulture),EgoUnlocked?"1":"0",
                    ((int)corrosion).ToString(CultureInfo.InvariantCulture),rescueTaps.ToString(CultureInfo.InvariantCulture),
                    (Corroded?Math.Max(0,Math.Min(RescueSeconds,watch.Elapsed.TotalSeconds-corrosionAt)):0).ToString("R",CultureInfo.InvariantCulture)};
                using(var key=Registry.CurrentUser.CreateSubKey(PreferencesKey))
                    key.SetValue(MoodClockSetting,state,RegistryValueKind.MultiString);
                return true;
            }
            catch(Exception ex)
            {
                if(!IsSettingsAccessError(ex)) throw;
                SettingsNotice="无法保存心情记录，当前修改仅在本次运行生效。";
                return false;
            }
        }
        internal void TickMoodClock(double elapsedSeconds)
        {
            if(!moodClockReady || !(elapsedSeconds>0) || double.IsInfinity(elapsedSeconds)) return;
            if(Corroded && !SerpentActive) return;
            if(FocusRunning && !Repressed) return;
            if(Repressed)
            {
                long previous=RepressionSeconds;
                repressionElapsed+=elapsedSeconds;
                if(panel!=null && previous!=RepressionSeconds) panel.RefreshRepressionTime();
            }
            while(MoodBoxes>0 && elapsedSeconds>0)
            {
                int period=!Repressed?300:Mood==MoodGrade.Poor?60:180;
                double remaining=(1-moodProgress)*period;
                if(elapsedSeconds+1e-9<remaining)
                {
                    moodProgress+=elapsedSeconds/period;
                    return;
                }
                elapsedSeconds-=remaining;
                moodProgress=0;
                ChangeMoodState(MoodBoxes-1,Repressed);
                if(Corroded && elapsedSeconds>0)
                { corrosionAt-=elapsedSeconds;AdvanceCorrosion(watch.Elapsed.TotalSeconds); }
            }
        }
        internal void RewardMood(int amount)
        {
            if(Corroded || amount<=0 || MoodBoxes==QueenRig.MoodCapacity) return;
            ChangeMoodState(MoodBoxes+Math.Min(amount,QueenRig.MoodCapacity-MoodBoxes),Repressed);
        }
        internal void SetRepression(bool enabled)
        {
            if((OrdersLocked && !SerpentActive) || enabled==Repressed) return;
            int boxes=MoodBoxes;
            if(enabled && boxes>0) { boxes--; moodProgress=0; }
            ChangeMoodState(boxes,enabled);
        }
        void ChangeMoodState(int boxes,bool repressed)
        {
            int oldValue=MoodBoxes; bool oldRepressed=Repressed;
            art.Rig.MoodBoxes=boxes; Repressed=repressed;
            if(repressed!=oldRepressed) repressionElapsed=0;
            int change=MoodBoxes-oldValue;
            if(change>0) EarnedPeBoxes+=Math.Min((long)change,long.MaxValue-EarnedPeBoxes);
            if(change!=0) moodNotices.Enqueue(change);
            if(MoodBoxes==0 && !Corroded && moodStars!=null) StartCorrosion(0);
            SaveMoodClock();
            if(!Corroded) OnMoodStateChanged(oldValue,oldRepressed);
            if(panel!=null) panel.RefreshMood();
        }
    }
}
