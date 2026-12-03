using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        internal const string ShrugRefusalClip="MagicRefusalShrug", SadRefusalClip="MagicRefusalSad";
        internal const double RefusalDuration=2.34;
        internal bool IsMagicRefusal { get { return Clip==ShrugRefusalClip || Clip==SadRefusalClip; } }

        CastSkeleton shrugRefusal,sadRefusal;
        Vector refusalRoot;
        CastSkeleton RefusalBody
        {
            get
            {
                return Clip==SadRefusalClip?(sadRefusal??(sadRefusal=CastSkeleton.BindRefusal(true))):
                    (shrugRefusal??(shrugRefusal=CastSkeleton.BindRefusal(false)));
            }
        }

        sealed partial class CastSkeleton
        {
            internal static CastSkeleton BindRefusal(bool sad)
            {
                var pivots=sad?
                    Points(333,429,339,358,339,287,329,434,325,273,306,510,273,327,400,329,
                        263,351,270,404,318,381,395,353,395,401,354,390,
                        370,541,355,625,350,730,287,541,290,621,289,728):
                    Points(335,414,339,352,344,281,333,424,324,264,306,501,270,318,398,318,
                        263,344,247,394,205,358,402,346,410,396,451,358,
                        371,540,355,626,349,731,293,540,293,621,292,731);
                // Sample the neck taper across the face and bodice as well as the flexible hair.
                string prefix=sad?"refusal-sad-":"refusal-shrug-";
                var body=new CastSkeleton(prefix,pivots,new Point(321,760),false,denseMesh:true);
                foreach(var skin in body.Layers)
                {
                    string part=skin.Name.Substring(prefix.Length);
                    if(part!="body" && part!="gold-arm" && part!="pink-arm") continue;
                    for(int i=0;i<skin.Weights.Length;i++)
                    {
                        var bind=skin.Weights[i][0];
                        Point p=body.joints[bind.Bone].Origin+bind.Offset;
                        if(part=="body") skin.Weights[i]=body.RefusalBodiceWeights(p,sad);
                        else
                        {
                            bool gold=part=="gold-arm";
                            CastJoint wrist=gold?CastJoint.GoldWrist:CastJoint.PinkWrist;
                            double along=(p.X-body.joints[(int)wrist].Origin.X)*(gold?-1:1);
                            if(along>-8) skin.Weights[i]=body.ChargeBlend(p,wrist-1,wrist,(along+8)/16);
                        }
                    }
                }
                return body;
            }

            Weight[] RefusalBodiceWeights(Point p,bool sad)
            {
                double across=Math.Abs(p.X-(sad?340:344));
                if(sad)
                {
                    // Both clasped palms share one wrist transform. Fade its
                    // pull along the folded forearms and into the fitted bodice.
                    double forearmY=368+.44*Math.Min(across,76);
                    double hands=(1-Smooth((Math.Abs(p.Y-forearmY)-24)/16))*(1-Smooth((across-27)/53));
                    if(hands>0) return ChargeBlend(p,CastJoint.Spine,CastJoint.GoldWrist,hands);
                }
                var shoulder=p.X<(sad?340:344)?CastJoint.GoldClavicle:CastJoint.PinkClavicle;
                double wing=Smooth((across-38)/34)*(1-Smooth((p.Y-333)/24));
                return ChargeBlend(p,CastJoint.Spine,shoulder,wing);
            }

            void OffsetRefusalJoint(CastJoint joint,double x,double y)
            {
                var b=joints[(int)joint];
                b.Rest=(Point)(b.Origin-joints[b.Parent].Origin+new Vector(x,y));
            }

            internal void ShrugRefusal(double t)
            {
                double lead=Gesture(t,.10,.64,1.10,1.92);
                double follow=Gesture(t,.27,.85,1.29,2.12);
                double settle=Gesture(t,.39,.93,1.40,2.24);
                OffsetRefusalJoint(CastJoint.GoldClavicle,-lead,-7*lead);
                OffsetRefusalJoint(CastJoint.PinkClavicle,follow,-4*follow);
                Chain(CastJoint.GoldArm,-3+6*lead,-4+10*lead,5-11*settle);
                Chain(CastJoint.PinkArm,2-5*follow,4-8*follow,-4+8*settle);
                Tilt(CastJoint.Spine,-.55*lead);
                Tilt(CastJoint.Head,-1.55*follow);
                Tilt(CastJoint.Hair,.65*follow);
                Tilt(CastJoint.HairTip,.85*settle);
                Tilt(CastJoint.Skirt,.45*settle);
            }

            internal void BowRefusal(double t)
            {
                double clasp=Gesture(t,.09,.64,1.39,2.08);
                double bow=Gesture(t,.29,1.02,1.55,2.25);
                double drape=Gesture(t,.47,1.15,1.65,RefusalDuration);
                OffsetRefusalJoint(CastJoint.GoldClavicle,2*clasp,bow);
                OffsetRefusalJoint(CastJoint.PinkClavicle,-2*clasp,bow);
                OffsetRefusalJoint(CastJoint.GoldWrist,-2*clasp,-8*clasp);
                OffsetRefusalJoint(CastJoint.Head,0,9*bow);
                Tilt(CastJoint.Spine,.85*bow);
                Tilt(CastJoint.Head,.85*bow);
                Tilt(CastJoint.Hair,-.55*bow);
                Tilt(CastJoint.HairTip,-.85*drape);
                Tilt(CastJoint.Skirt,.35*drape);
            }
        }

        void PoseMagicRefusal(double t)
        {
            var body=RefusalBody;
            if(Clip==SadRefusalClip) body.BowRefusal(t);
            else body.ShrugRefusal(t);

            refusalRoot=new Vector(-24,0);
            if(MoodActionInAir)
            {
                double drift=Math.Sin(Tau*(t+hoverOffset)/durations["Hover"]);
                refusalRoot.Y=-47+2.6*drift;
                body.Chain(CastJoint.BackHip,-20-drift,43+drift,-9);
                body.Chain(CastJoint.FrontHip,-12+.6*drift,27-.6*drift,-6);
            }
            else
            {
                body.Chain(CastJoint.BackHip,0,0,0);
                body.Chain(CastJoint.FrontHip,0,0,0);
            }
            Staff(13*Gesture(t,0,.50,1.65,RefusalDuration),MoodActionInAir?-58:0,0);
        }

        void SkinMagicRefusal()
        {
            var body=RefusalBody;
            body.Solve(false);
            Point neck=body.Sole+body.HeadFromSole;
            const double headScale=.85;
            SetPaintedSpeechHead(body,141+refusalRoot.X*.398,333+refusalRoot.Y*.398,.398,.398);
            foreach(var skin in body.Layers)
            {
                for(int i=0;i<skin.Posed.Length;i++)
                {
                    Point p=body.Deform(skin.Weights[i]);
                    // Taper through the collar on every overlapping layer so hair and neck stay joined.
                    double upper=1-Smooth((p.Y-neck.Y)/58);
                    p+=(neck-p)*((1-headScale)*upper);
                    skin.Posed[i]=DailyPoint(p,body.Sole,refusalRoot);
                }
            }
        }
    }
}
