using System;

namespace MagicGirlLove
{
    // Continuous weights keep a hit, a new drag, or the recovery spell from cutting between poses.
    sealed class SerpentPetMotion
    {
        internal const string Ray="Ray";
        internal const string WingLeap="WingLeap",Pounce="Pounce",TailDisplay="TailDisplay";
        internal const double ShortGestureSeconds=1.80;
        internal static double Duration(string gesture)
        {
            if(gesture==Ray) return RayDuration;
            if(gesture==WingLeap || gesture==Pounce || gesture==TailDisplay) return 2.80;
            return ShortGestureSeconds;
        }
        internal const double RaiseAt=5,SealAt=6.05,ChargeSeconds=5,BeamSeconds=5;
        internal const double FireAt=SealAt+ChargeSeconds,RayEnd=FireAt+BeamSeconds,RayDuration=RayEnd+.75;
        internal double RayAge=-1,Raise,ArmSway,RayRecoil;
        internal double Crawl,Air,Flight,Held,Tucked,Lean,Lift,Land;
        internal double Bite,Jaw,Look,TailBase,TailMiddle,TailEnd;
        internal double WingRoot,WingTip,NearPaw,FarPaw,Yawn;
        internal double Coil,LeapHeight,Thrust;

        static double Ease(double u){u=Math.Max(0,Math.Min(1,u));return u*u*(3-2*u);}
        static double Beat(double t,double start,double peak,double release,double end)
        { return Ease((t-start)/(peak-start))*(1-Ease((t-release)/(end-release))); }

        internal void Update(double dt,string clip,double clipAge,bool grounded,bool repressed,
            double lift,double follow,string gesture,double age)
        {
            double blend=1-Math.Exp(-10*dt);
            Crawl+=((clip=="Walk"?1:0)-Crawl)*blend;
            Air+=((!grounded || clip=="Drag"?1:0)-Air)*blend;
            Flight+=((clip=="Fly"?1:0)-Flight)*blend;
            Held+=((clip=="Drag"?1:0)-Held)*blend;
            Tucked+=((repressed?1:0)-Tucked)*blend;
            Lean=follow;Lift=lift;
            Land=clip=="Land"?Beat(clipAge,0,.09,.11,.46):0;
            RayAge=gesture==Ray?age:-1;
            double bite=0,jaw=0,look=0,baseFlick=0,midFlick=0,endFlick=0,raise=0;
            double sway=0,recoil=0;
            double wingRoot=0,wingTip=0,nearPaw=0,farPaw=0,yawn=0;
            double coil=0,leapHeight=0,thrust=0;
            if(gesture=="Bite"){
                bite=Beat(age,.21,.38,.47,.92)-.33*Beat(age,0,.17,.21,.35);
                jaw=39*Beat(age,.33,.46,.54,.88)-5*Beat(age,.03,.19,.24,.39);
            }else if(gesture=="Look"){
                look=Beat(age,0,.48,1.05,1.76);
            }else if(gesture=="Tail"){
                baseFlick=Beat(age,0,.24,.26,.68)-.40*Beat(age,.45,.71,.75,1.16);
                midFlick=Beat(age,.11,.36,.40,.82)-.46*Beat(age,.57,.86,.92,1.32);
                endFlick=Beat(age,.23,.46,.52,.99)-.56*Beat(age,.70,1.02,1.08,1.57);
            }else if(gesture=="Ruffle"){
                wingRoot=-12*Beat(age,0,.32,.42,.85)+5*Beat(age,.52,.76,.82,1.22);
                wingTip=-8*Beat(age,.14,.48,.56,.98)+6*Beat(age,.71,.96,1.03,1.40);
            }else if(gesture=="Paw"){
                nearPaw=Beat(age,.05,.42,.56,1.02);
                farPaw=Beat(age,.61,.96,1.07,1.58);
            }else if(gesture=="Yawn"){
                yawn=Beat(age,0,.57,.98,1.70);
                jaw=-25*Beat(age,.22,.75,1.00,1.43);
            }else if(gesture==WingLeap){
                double tuck=Beat(age,0,.37,.44,.72);
                double landing=Beat(age,1.67,1.91,1.96,2.56);
                coil=.32*tuck+.25*landing;
                double u=Math.Max(0,Math.Min(1,(age-.49)/1.30));
                leapHeight=46*4*u*(1-u);
                wingRoot=-24*tuck+22*Beat(age,.42,.72,.80,1.14)
                    -16*Beat(age,.93,1.23,1.31,1.62)+15*Beat(age,1.42,1.70,1.79,2.30);
                wingTip=-13*Beat(age,.10,.46,.51,.77)+12*Beat(age,.53,.84,.90,1.23)
                    -9*Beat(age,1.05,1.34,1.42,1.73)+9*Beat(age,1.55,1.84,1.91,2.45);
                endFlick=-.65*Beat(age,.56,1.02,1.13,1.53)+.75*Beat(age,1.38,1.84,1.95,2.55);
            }else if(gesture==Pounce){
                coil=.50*Beat(age,0,.47,.62,.87);
                thrust=-.80*Beat(age,0,.42,.59,.84)+.45*Beat(age,.60,.87,1.04,1.74)
                    -.18*Beat(age,1.49,1.85,1.95,2.55);
                nearPaw=1.16*Beat(age,.62,.89,1.14,1.69);
                farPaw=.95*Beat(age,.69,.97,1.20,1.81);
                jaw=-22*Beat(age,.37,.65,.78,.99)+27*Beat(age,.85,1.00,1.11,1.55);
                wingRoot=-16*Beat(age,.55,.86,1.05,1.70);
                wingTip=-9*Beat(age,.67,.98,1.17,1.85);
            }else if(gesture==TailDisplay){
                double curl=Beat(age,0,.73,1.29,2.36);
                coil=.57*curl;
                // Lift the feathers clear of the star as the neck folds towards it.
                wingRoot=-41*curl;wingTip=-17*Beat(age,.12,.81,1.36,2.46);
                baseFlick=-.20*Beat(age,.12,.69,1.30,2.13);
                midFlick=.65*Beat(age,.27,.86,1.45,2.32);
                endFlick=1.20*Beat(age,.44,1.01,1.54,2.44)-.38*Beat(age,2.07,2.35,2.41,2.66);
            }else if(gesture==Ray){
                raise=Beat(age,RaiseAt,SealAt,RayEnd,RayDuration);
                jaw=-30*Beat(age,RaiseAt+.19,SealAt,RayEnd-.12,RayDuration-.13);
                double shot=age-FireAt;
                double brace=Beat(shot,0,.15,BeamSeconds-.08,BeamSeconds+.36);
                sway=Beat(age,SealAt-.06,SealAt+.49,RayEnd-.12,RayDuration-.15)*(1-.23*brace);
                // Lean in, kick back at ignition, then catch the sustained thrust.
                recoil=-.18*Beat(shot,-.32,-.09,-.03,.08)
                    +Beat(shot,0,.09,.105,.32)-.25*Beat(shot,.17,.36,.39,.68)
                    +brace*(.29+.055*Math.Sin(shot*7.4));
            }
            double snap=1-Math.Exp(-30*dt);
            Bite+=(bite-Bite)*snap;Jaw+=(jaw-Jaw)*snap;Look+=(look-Look)*snap;
            Raise+=(raise-Raise)*snap;
            ArmSway+=(sway-ArmSway)*snap;RayRecoil+=(recoil-RayRecoil)*snap;
            TailBase+=(baseFlick-TailBase)*snap;TailMiddle+=(midFlick-TailMiddle)*snap;TailEnd+=(endFlick-TailEnd)*snap;
            WingRoot+=(wingRoot-WingRoot)*snap;WingTip+=(wingTip-WingTip)*snap;
            NearPaw+=(nearPaw-NearPaw)*snap;FarPaw+=(farPaw-FarPaw)*snap;Yawn+=(yawn-Yawn)*snap;
            Coil+=(coil-Coil)*snap;LeapHeight+=(leapHeight-LeapHeight)*snap;Thrust+=(thrust-Thrust)*snap;
        }
    }
}
