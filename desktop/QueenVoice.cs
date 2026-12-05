using System;

namespace MagicGirlLove
{
    static class QueenVoice
    {
        const string ChargeOne="比正义更为湛蓝者、比爱更为殷红者，";
        const string ChargeTwo="以埋葬于命运之人的名义，我于此光芒中起誓，";
        const string ChargeThree="向阻于我们身前的可憎之存在们，集合你我之力，展现伟大的爱之力吧！";
        const string Fire="阿卡纳光破斩！";
        internal const string Entrance="以爱与正义之名～此时此地，闪亮登场！";
        const string Chosen="为了维护世界的和平……我被选中了。";
        const string Lost="我是……怎么到这里来的？";
        static readonly string[] arrivals={"这里是什么地方呀？",Entrance,"异界……？这里也充满了魔法吗？",Chosen};
        static readonly string[] quietArrivals={"……这里也是，这么安静。",Lost,"我讨厌这个安静的地方，世界不可能这么和平……"};
        static readonly string[] happy={
            "你知道胜利意味着什么吗？哎嘿嘿~世界真是美好！",
            "有什么需要尽管通知我！我可以帮上忙的！",
            "当你陷入危险时，记得向我呼救噢！",
            "任何时候都可以向我求助噢~！",
            "别担心！我会助你一臂之力的！",
            "大家都平安？嘿嘿，那我就放心了！",
            "你知道我最喜欢听到什么消息吗？就是大家都平安啦！"};
        static readonly string[] calm={
            "当你陷入危险时，记得向我呼救噢！",
            "有什么需要尽管通知我！我可以帮上忙的！",
            Chosen,
            Lost,
            "昨晚发生了什么……我不记得了……",
            "这里很安静，也很和平。这样很好，对吧？",
            "你觉得，坏蛋也会有想保护的人吗？"};
        static readonly string[] down={
            "还好吧，世界依旧很和平……这里也是……",
            "轮到我了……吗？",
            "我到底为何而存在……",
            "为什么大家都那么幸福？这样一来我什么都做不了。",
            "有人告诉我，世界上已经没有坏蛋了，这是真的吗……",
            "明明是我一直盼着的和平。为什么我却……",
            "如果大家都用不上魔法了……那我呢？"};
        internal static string ChantFor(CastStage stage)
        {
            switch(stage)
            {
                case CastStage.ChargeOne: return ChargeOne;
                case CastStage.ChargeTwo: return ChargeTwo;
                case CastStage.ChargeThree: return ChargeThree;
                case CastStage.Fire: return Fire;
                default: return null;
            }
        }
        static string Pick(string[] lines,string previous,Random random)
        {
            int last=Array.IndexOf(lines,previous);
            if(last<0) return lines[random.Next(lines.Length)];
            return lines[(last+1+random.Next(lines.Length-1))%lines.Length];
        }
        internal static string Idle(MoodGrade mood,string previous,Random random)
        {
            return Pick(mood==MoodGrade.Poor?down:mood==MoodGrade.Good?happy:calm,previous,random);
        }
        internal static string Opening(MoodGrade mood,string previous,Random random)
        {
            return Pick(mood==MoodGrade.Poor?quietArrivals:arrivals,previous,random);
        }

    }

    sealed partial class PetWindow
    {
        int voiceBeat=-1;
        bool arrivalPending=true;
        readonly DateTime arrivalDue=DateTime.UtcNow.AddSeconds(12);
        void UpdateVoice(double t)
        {
            var rig=art.Rig;
            if(rig.IsMagicRefusal)
            {
                if(voiceBeat==0 || t<.18) return;
                voiceBeat=0;
                if(chat!=null && panel==null && !(chat.IsVisible && !chat.ShowingWhisper))
                    DisplayIdle(rig.Clip==QueenRig.SadRefusalClip?"呜~不行":"还不可以哦~",BubbleOrigin.Local,3);
                return;
            }
            int beat=0;string line;
            if(rig.Clip==LoveHateCast.Clip)
            {
                beat=(int)rig.LoveHate.Stage;
                if(voiceBeat==beat || rig.LoveHate.Age(t)<(rig.LoveHate.Stage==CastStage.Fire?.45:.80)) return;
                line=QueenVoice.ChantFor(rig.LoveHate.Stage);
            }
            else if(rig.Clip==ArcanaRhythm.Clip)
            {
                if(t<.55) return;
                beat=t<3.20?0:1;
                if(voiceBeat==beat) return;
                line=beat==1?"阿卡纳律动！":justiceShot?"以正义之名！":"要用爱！";
            }
            else if(rig.Clip=="HeartDance")
            {
                if(voiceBeat==0 || t<1.05) return;
                line=QueenVoice.Entrance;
            }
            else return;
            voiceBeat=beat;
            if(line==null || !DialogueFree()) return;
            double seconds=5;
            if(rig.Clip==LoveHateCast.Clip && rig.LoveHate.Stage>=CastStage.ChargeOne && rig.LoveHate.Stage<=CastStage.ChargeThree)
                seconds=-rig.LoveHate.ChargeHoldAge(t);
            if(seconds<=0) return;
            DisplayIdle(line,BubbleOrigin.Local,seconds);
        }
    }
}
