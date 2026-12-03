using System;
using System.Collections.Generic;
using System.Linq;

namespace MagicGirlLove
{
    static class SpontaneousActions
    {
        sealed class Gesture
        {
            internal readonly string Category;
            internal readonly bool Grounded;
            internal Gesture(string category,bool grounded) { Category=category; Grounded=grounded; }
        }

        static readonly Dictionary<string,Gesture> byClip=new Dictionary<string,Gesture>(StringComparer.Ordinal)
        {
            {"CheerBounce",new Gesture("高兴",grounded:true)},
            {"Look",new Gesture("张望",grounded:true)},
            {"StarPeek",new Gesture("张望",grounded:true)},
            {"AirLookAround",new Gesture("张望",grounded:false)},
            {"HeadDroop",new Gesture("失落",grounded:true)},
            {"AirSigh",new Gesture("失落",grounded:false)},
            {"WandCheck",new Gesture("好奇",grounded:true)},
            {"Curtsy",new Gesture("礼仪",grounded:true)},
            {"ToeTap",new Gesture("玩耍",grounded:true)},
            {"Twirl",new Gesture("玩耍",grounded:false)},
            {"StarCircle",new Gesture("玩耍",grounded:false)},
            {"HeelFlick",new Gesture("玩耍",grounded:false)},
            {"RibbonRehearsal",new Gesture("礼仪",grounded:true)},
            {"BeatPractice",new Gesture("玩耍",grounded:true)},
            {"StarMap",new Gesture("好奇",grounded:false)},
            {"SkirtSalute",new Gesture("礼仪",grounded:true)},
            {"StarWish",new Gesture("好奇",grounded:false)},
            {"EarListen",new Gesture("张望",grounded:true)},
            {"KneeFloat",new Gesture("玩耍",grounded:false)},
            {"BreezeGlide",new Gesture("玩耍",grounded:false)},
            {"SideSit",new Gesture("休息",grounded:true)},
            {"BrushTear",new Gesture("失落",grounded:false)},
            {"HeartAche",new Gesture("痛苦",grounded:true)}
        };

        internal static string CategoryOf(string clip)
        {
            Gesture gesture;
            return clip!=null && byClip.TryGetValue(clip,out gesture)?gesture.Category:null;
        }
        internal static IEnumerable<string> ClipsForPosture(bool grounded)
        {
            return byClip.Where(entry=>entry.Value.Grounded==grounded).Select(entry=>entry.Key);
        }
        internal static string[] CreateDeck(bool grounded,bool lowSpirits)
        {
            return ClipsForPosture(grounded).Where(id=>{
                string category=byClip[id].Category;
                return (category=="失落" || category=="痛苦")==lowSpirits;
            }).ToArray();
        }
    }
}
