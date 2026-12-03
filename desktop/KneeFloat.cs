using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        sealed partial class CastSkeleton
        {
            internal static CastSkeleton BindKnees()
            {
                var body=new CastSkeleton("daily-knees-",Points(
                    252,404, 277,354, 290,270, 246,396, 211,200, 129,361, 265,289, 325,286,
                    254,328, 275,383, 327,410, 339,330, 365,371, 397,373,
                    241,464, 352,361, 293,519, 255,473, 336,509, 284,640),
                    new Point(287,710),false);
                body.dailyHead=body.Layers.Find(s=>s.Name=="daily-knees-head");
                body.originalHead=body.dailyHead.Art;
                body.alternateHead=new Texture("daily-knees-head-alt.png");
                return body;
            }

            static double SeatedRock(double t)
            {
                return -7.5*Gesture(t,.30,1.66,1.97,3.54)
                    +9*Gesture(t,2.50,4.52,4.87,6.43)
                    -3.4*Gesture(t,5.46,6.67,6.82,7.53);
            }

            internal Vector AnimateKnees(double t,double hoverPhase)
            {
                double rock=SeatedRock(t),lag=SeatedRock(t-.22),tips=SeatedRock(t-.43);
                double hug=Gesture(t,0,.92,6.61,7.88);
                double breathe=Math.Sin(Tau*t/4)*hug;
                Tilt(CastJoint.Pelvis,rock);
                Tilt(CastJoint.Spine,-.18*rock-1.6*hug+.65*breathe);
                Tilt(CastJoint.Head,-.32*rock+1.6*hug-.60*breathe);
                Tilt(CastJoint.Skirt,.29*(lag-rock)+.85*breathe);
                Tilt(CastJoint.Hair,.60*(lag-rock));
                Tilt(CastJoint.HairTip,.95*(tips-lag)+.48*breathe);
                Chain(CastJoint.BackHip,-3.3*hug,-.12*rock+3*hug,.52*(tips-rock));
                Chain(CastJoint.FrontHip,-.65*lag,1.10*(lag-rock)+2*breathe,.98*(tips-rock)-2.4*breathe);
                Solve(false);
                HoldContact(CastJoint.GoldArm,CastJoint.BackKnee);
                HoldContact(CastJoint.PinkArm,CastJoint.BackKnee);
                Eyes((t>=2.02 && t<2.17) || (t>=5.74 && t<5.89));
                return new Vector(1.05*rock,-51+hug*(2.5*Math.Sin(hoverPhase)-2*breathe)-.30*Math.Abs(rock));
            }
        }
    }
}
