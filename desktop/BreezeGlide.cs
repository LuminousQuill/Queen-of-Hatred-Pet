using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        sealed partial class CastSkeleton
        {
            internal static CastSkeleton BindGlide()
            {
                var body=new CastSkeleton("daily-glide-",Points(
                    343,328, 365,292, 393,209, 341,322, 304,117, 153,265,
                    364,229, 414,229, 303,249, 246,251, 183,251, 450,250, 499,253, 546,252,
                    250,370, 196,469, 125,423, 305,393, 253,503, 164,548),
                    new Point(331,618),false);
                body.dailyHead=body.Layers.Find(s=>s.Name=="daily-glide-head");
                body.originalHead=body.dailyHead.Art;
                body.alternateHead=new Texture("daily-glide-head-alt.png");
                return body;
            }

            static double GlidePitch(double t)
            {
                return -2.4*Gesture(t,.05,.62,.76,1.52)
                    +8.0*Gesture(t,.75,2.50,3.54,5.50)
                    -3.1*Gesture(t,4.35,5.68,5.93,7.37);
            }

            internal Vector AnimateGlide(double t,double hoverPhase)
            {
                double pitch=GlidePitch(t), wake=GlidePitch(t-.24), tips=GlidePitch(t-.52);
                double ease=Gesture(t,.0,.65,6.65,7.80);
                double bank=Gesture(t,.62,1.93,3.15,4.94);
                double brake=Gesture(t,4.25,5.62,5.96,7.36);
                double travel=Gesture(t,.60,4.44,4.67,7.76);
                double breeze=ease*Math.Sin(t*2.35);

                Tilt(CastJoint.Pelvis,.60*pitch);
                Tilt(CastJoint.Spine,.40*pitch+.45*breeze);
                Tilt(CastJoint.Head,-.50*pitch+.65*brake);
                // The two wings trim at different angles as the body banks.
                Chain(CastJoint.GoldArm,6.2*bank-3.1*brake,1.2*breeze-1.6*bank,-3.0*bank+2.6*brake);
                Chain(CastJoint.PinkArm,-7.0*bank+3.4*brake,-1.7*bank-.8*breeze,3.0*bank-2.2*brake);
                Chain(CastJoint.BackHip,3.7*bank-2.3*brake,6.8*bank-3.0*brake,2.7*brake-1.2*breeze);
                Chain(CastJoint.FrontHip,-2.8*bank+1.6*brake,4.0*bank+1.1*breeze,-2.4*bank+1.3*brake);
                Tilt(CastJoint.Skirt,.60*(wake-pitch)+1.85*bank+.65*breeze);
                Tilt(CastJoint.Hair,.75*(wake-pitch)+3.0*bank+.70*breeze);
                Tilt(CastJoint.HairTip,1.05*(tips-wake)+2.8*bank+ease*Math.Sin(t*2.35-.8));
                Eyes((t>=.48 && t<.62) || (t>=3.55 && t<3.70) || (t>=6.49 && t<6.63));
                return new Vector(29*travel-3.5*brake,-53+1.25*pitch+2.2*ease*Math.Sin(hoverPhase));
            }
        }
    }
}
