using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        sealed partial class CastSkeleton
        {
            internal static CastSkeleton BindAche()
            {
                var body=new CastSkeleton("daily-ache-",Points(
                    259,412, 270,402, 320,278, 262,414, 234,180, 122,410,
                    281,293, 339,300, 246,322, 232,389, 292,354,
                    342,336, 339,397, 364,471, 207,500, 242,595, 184,709,
                    273,500, 318,596, 291,708),new Point(248,755),false);
                body.BindAcheKnee("daily-ache-tucked",CastJoint.BackHip);
                body.BindAcheKnee("daily-ache-support",CastJoint.FrontHip);
                return body;
            }

            // Distribute the deep bend across the stocking on either side of the knee.
            void BindAcheKnee(string layer,CastJoint hip)
            {
                var skin=Layers.Find(s=>s.Name==layer);
                for(int i=0;i<skin.Weights.Length;i++)
                {
                    var first=skin.Weights[i][0];
                    Point p=joints[first.Bone].Origin+first.Offset;
                    double along=JointDistance(p,hip+1);
                    if(Math.Abs(along)<32) skin.Weights[i]=ChargeBlend(p,hip,hip+1,(along+32)/64);
                }
            }

            internal Vector AnimateAche(double t,double hoverPhase)
            {
                // The chest catches first; the knees take her weight before the chin drops.
                double catchBreath=Gesture(t,.43,.65,.73,1.16);
                double brace=Gesture(t,.48,.89,2.16,5.84);
                double slump=Gesture(t,.63,1.17,2.45,6.18);
                double flinch=Gesture(t,1.88,2.09,2.13,2.61);
                double recover=Gesture(t,4.85,5.98,6.12,6.90);
                var root=new Vector(-34*brace-6*catchBreath,30*brace+7*catchBreath+3*flinch-2*recover);
                PlantShoe(CastJoint.BackHip,root);
                PlantShoe(CastJoint.FrontHip,root);
                Tilt(CastJoint.Spine,10*catchBreath+12*brace+2*flinch-2.6*recover);
                Tilt(CastJoint.Head,-2.8*catchBreath+9.3*slump+1.5*flinch-2.4*recover);
                Tilt(CastJoint.GoldClavicle,-8.5*catchBreath-5.3*brace+2*slump);
                Tilt(CastJoint.PinkClavicle,-4*catchBreath+4*slump);
                // The free arm reaches for balance. The forearm hangs back on the exhale.
                double reach=Gesture(t,.55,1.02,1.28,3.52);
                Chain(CastJoint.PinkArm,-14*reach-5*brace, -12*reach-2*flinch,8*reach-3*slump);
                Tilt(CastJoint.Skirt,-3*brace+1.7*slump);
                Tilt(CastJoint.Hair,-11*catchBreath-8*brace+4*slump);
                Tilt(CastJoint.HairTip,-5*catchBreath-4*brace+3.7*slump);
                Solve(false);
                HoldContact(CastJoint.GoldArm,CastJoint.Spine);
                return root;
            }
        }
    }
}
