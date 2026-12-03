using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        sealed partial class CastSkeleton
        {
            internal static CastSkeleton BindTear()
            {
                var body=new CastSkeleton("daily-tear-",Points(
                    272,381, 281,340, 286,258, 272,379, 231,178, 162,409,
                    255,283, 309,281, 205,317, 174,366, 138,421, 347,313, 378,336, 380,275,
                    233,469, 249,547, 187,608, 293,471, 274,567, 254,684),
                    new Point(256,750),false);
                body.dailyHead=body.Layers.Find(s=>s.Name=="daily-tear-head");
                body.originalHead=body.dailyHead.Art;
                body.alternateHead=new Texture("daily-tear-head-alt.png");
                return body;
            }

            internal Vector AnimateTear(double t,double hoverPhase)
            {
                double inhale=Gesture(t,.12,1.02,1.22,2.56);
                double glance=Gesture(t,.48,1.55,1.76,2.86);
                double bow=Gesture(t,3.73,5.14,5.58,7.20);
                double settle=Gesture(t,4.05,5.55,5.91,7.20);
                double wipe=Gesture(t,2.90,3.68,4.08,4.96);
                double drift=Math.Sin(hoverPhase)*(1-.76*inhale);
                Tilt(CastJoint.Pelvis,1.3*drift+1.4*bow);
                Tilt(CastJoint.Spine,-3.3*inhale+3.1*settle);
                Tilt(CastJoint.Head,-4.7*glance+6.6*bow+1.25*wipe);
                Tilt(CastJoint.PinkClavicle,-4.2*inhale+2.7*settle);
                Tilt(CastJoint.GoldClavicle,3.4*inhale-2.6*settle);
                Chain(CastJoint.GoldArm,-4.6*inhale+3.2*settle,3.1*glance-3.1*bow,2.4*drift+3.8*settle);
                Chain(CastJoint.BackHip,-3.5*inhale+2.4*drift,4.7*glance+3.2*settle,2.2*drift);
                Chain(CastJoint.FrontHip,2.2*inhale-1.8*drift,-2.1*bow+2.4*drift,-1.9*drift);
                Tilt(CastJoint.Skirt,1.1*drift-2.3*inhale+1.8*settle);
                Tilt(CastJoint.Hair,-1.9*glance-1.5*bow+2.5*settle);
                Tilt(CastJoint.HairTip,2.5*Math.Sin(hoverPhase-.65)-2.1*glance+2.4*settle);

                // Lift the knuckle from the bow. At full reach the painted tip
                // touches the lower lash, then slides outward toward the temple.
                Solve(false);
                HoldContact(CastJoint.PinkArm,CastJoint.Head);
                double lift=Gesture(t,.84,2.47,4.63,6.52);
                double unfold=Gesture(t,1.02,2.55,4.74,6.47);
                double uncurl=Gesture(t,1.18,2.57,4.94,6.75);
                double cheek=Gesture(t,1.35,1.91,2.13,2.57);
                // Lead the release with the elbow. This clears the lashes before
                // the wrist folds and the hand returns below the cheek.
                double release=Gesture(t,4.08,4.85,5.13,6.37);
                angles[(int)CastJoint.PinkArm]+=Rad*(-18*(1-lift)+6*cheek+5*wipe+17*release);
                angles[(int)CastJoint.PinkElbow]+=Rad*(-24*(1-unfold)+6*wipe+6*release);
                angles[(int)CastJoint.PinkWrist]+=Rad*(-10*(1-uncurl)-9.5*cheek-6.5*wipe-26*release);
                Eyes(t>=3.40 && t<3.64);
                return new Vector(2.6*drift-3.1*bow,-47+4.3*drift-6.3*inhale+5.4*settle);
            }
        }
    }
}
