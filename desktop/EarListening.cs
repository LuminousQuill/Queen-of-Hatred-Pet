using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        sealed partial class CastSkeleton
        {
            internal static CastSkeleton BindListen()
            {
                var body=new CastSkeleton("daily-listen-",
                    Points(280,389,281,344,285,240,279,394,217,167,135,421,
                        252,271,313,271,179,308,139,337,174,383,350,291,419,296,381,237,
                        215,499,190,581,135,716,278,500,286,591,285,714),
                    new Point(242,752),false);
                body.dailyHead=body.Layers.Find(s=>s.Name=="daily-listen-head");
                body.originalHead=body.dailyHead.Art;
                body.alternateHead=new Texture("daily-listen-head-alt.png");
                return body;
            }

            // The hand cups the ear throughout the head tilt. Solve the painted
            // shoulder and elbow to the moving wrist, then roll the palm at its cuff.
            void CupEar(double gap,double roll)
            {
                int arm=(int)CastJoint.PinkArm,head=(int)CastJoint.Head;
                double h=angles[head],cs=Math.Cos(h),sn=Math.Sin(h);
                Vector hand=joints[arm+2].Origin-joints[head].Origin;
                Vector goal=joints[head].Origin-joints[arm].Origin+
                    new Vector(cs*hand.X-sn*hand.Y+gap,sn*hand.X+cs*hand.Y);
                Vector upper=(Vector)joints[arm+1].Rest,lower=(Vector)joints[arm+2].Rest;
                double cosine=(goal.LengthSquared-upper.LengthSquared-lower.LengthSquared)/(2*upper.Length*lower.Length);
                double elbow=Math.Sign(Vector.CrossProduct(upper,lower))*Math.Acos(Math.Max(-1,Math.Min(1,cosine)));
                angles[arm]=Math.Atan2(goal.Y,goal.X)-Math.Atan2(lower.Length*Math.Sin(elbow),upper.Length+lower.Length*Math.Cos(elbow))-Math.Atan2(upper.Y,upper.X);
                angles[arm+1]=elbow-Vector.AngleBetween(upper,lower)*Rad;
                angles[arm+2]=h+roll*Rad-angles[arm]-angles[arm+1];
            }

            internal Vector AnimateListen(double t,double hoverPhase)
            {
                double notice=Gesture(t,.05,.48,.61,1.10);
                double lean=Gesture(t,.58,2.18,3.55,4.68);
                double heard=Gesture(t,3.57,4.10,4.37,5.22);
                double nod=Gesture(t,4.67,5.10,5.24,6.20);
                double trail=Gesture(t,.83,2.46,3.72,4.93);
                double breathe=Gesture(t,0,.62,5.86,6.8)*(1-.88*lean)*Math.Sin(t*2.35);
                var root=new Vector(6.5*lean-2.2*heard,7.2*lean+2.8*nod+1.4*notice);
                PlantShoe(CastJoint.BackHip,root); PlantShoe(CastJoint.FrontHip,root);
                Tilt(CastJoint.Spine,-2.1*notice+4.4*lean-2.6*heard+1.7*nod+.5*breathe);
                Tilt(CastJoint.Head,-2.9*notice+8.1*lean-5.3*heard+4.1*nod-.45*breathe);
                CupEar(3.8*notice+2.6*heard,3.4*notice-2.6*lean+3.1*heard);
                Chain(CastJoint.GoldArm,-4*notice+4.6*lean-3.1*heard,
                    2.4*notice-5.1*lean+2.5*nod,3.4*lean-4.1*heard);
                Tilt(CastJoint.Skirt,-2.4*lean+1.6*heard+.45*breathe);
                Tilt(CastJoint.Hair,-6.8*lean-2.0*trail+3.1*heard+.6*breathe);
                Tilt(CastJoint.HairTip,-1.8*trail+2.7*nod-.7*breathe);
                Eyes((t>2.59 && t<3.36) || (t>5.09 && t<5.24));
                return root;
            }
        }
    }
}
