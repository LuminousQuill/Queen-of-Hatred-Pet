using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        sealed partial class CastSkeleton
        {
            internal static CastSkeleton BindSit()
            {
                return new CastSkeleton("daily-sit-",Points(
                    308,480, 321,402, 353,253, 309,428, 290,154, 207,370,
                    329,287, 376,288, 274,328, 247,398, 202,491,
                    397,330, 405,380, 400,405,
                    336,458, 417,455, 590,490, 312,480, 378,502, 568,521),
                    new Point(380,547),false);
            }

            internal Vector AnimateSit(double t,double hoverPhase)
            {
                double prepare=Gesture(t,.03,.50,.63,1.15);
                double lean=Gesture(t,.47,1.83,4.52,6.53);
                double gather=Gesture(t,1.08,2.14,2.38,3.54);
                double smoothHem=Gesture(t,2.41,3.60,3.93,5.25);
                double settle=Gesture(t,5.71,6.49,6.63,7.53);
                double trail=Gesture(t,.78,2.10,4.84,6.83);

                // She draws her free hand in, shifts weight onto the planted
                // palm, then strokes the pleats out toward the folded knee.
                Tilt(CastJoint.Spine,-9.6*lean-1.6*prepare-1.4*settle);
                Tilt(CastJoint.Head,5.3*prepare-4.9*gather+4.4*smoothHem+2.6*settle);
                Chain(CastJoint.PinkArm,4*prepare+14*gather-23*smoothHem,
                    32*gather+11*smoothHem,-26*gather+7*smoothHem);
                Tilt(CastJoint.Hair,1.4*lean+3.0*trail-2.2*prepare-2.1*smoothHem);
                Tilt(CastJoint.HairTip,3.2*trail+2.4*gather-3.1*smoothHem-1.8*settle);
                Solve(false);
                // Fix the entire supporting palm to its point on the grounded hem.
                HoldContact(CastJoint.GoldArm,CastJoint.Pelvis);
                return new Vector();
            }
        }
    }
}
