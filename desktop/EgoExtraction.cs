namespace MagicGirlLove
{
    sealed partial class PetWindow
    {
        EgoWandWindow extractedWand;
        internal bool EgoOnDesktop { get { return extractedWand!=null; } }
        internal bool CanExtractEgo { get { return !EgoOnDesktop && (EgoUnlocked || AvailablePeBoxes>=EgoCost); } }

        internal string ExtractEgo()
        {
            if(!CanExtractEgo) return EgoOnDesktop?"星杖已取出。":"首次提取需要 70 PE-BOX。";
            var wand=new EgoWandWindow(this);
            wand.Closed+=delegate {
                extractedWand=null;
                if(panel!=null) panel.RefreshMood();
            };
            extractedWand=wand;
            try { wand.Show(); }
            catch { extractedWand=null; throw; }
            if(!EgoUnlocked)
            {
                EgoUnlocked=true;
                if(!SaveMoodClock())
                {
                    EgoUnlocked=false;
                    wand.Close();
                    return "无法保存提取记录，PE-BOX 已保留。";
                }
            }
            if(panel!=null) panel.RefreshMood();
            return null;
        }
    }
}
