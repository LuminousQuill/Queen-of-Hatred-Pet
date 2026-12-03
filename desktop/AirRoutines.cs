using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        void PoseStarMap(double u)
        {
            double mark=Gesture(u,.025,.15,.78,.98);
            double climb=Smooth((u-.18)/.14),cross=Smooth((u-.35)/.14),close=Smooth((u-.52)/.15);
            double height=climb-.47*cross-.53*close,reach=.44*climb+.56*cross-close;
            double inspect=Gesture(u,.66,.74,.83,.97);
            // The wand pauses at each corner. Steady its hover bob while tracing
            // so the closing stroke meets the first point at either hover phase.
            Point corner=wandRest+new Vector(-100+210*reach,-34-145*height);
            WandPosition+=(corner-WandPosition)*mark;
            WandAngle+=(wandRestAngle+(-4+4*reach-6*height)*Facing*Rad-WandAngle)*mark;

            Shift(14*reach-12*inspect,-12*height);
            Turn(Spine,4*reach-5*inspect); Turn(Chest,3*mark+3*reach);
            Joint(Head).At+=new Vector(10*mark+7*reach,-5*height);
            Turn(Head,3*mark-11*height+6*inspect);
            Turn(Arm,-24*mark-36*height-15*reach+16*inspect);
            Turn(Elbow,-6*mark-8*height+37*reach+12*inspect);
            Turn(Elbow+"/HandNear",-8*height+6*reach);
            Turn(FarArm,8*mark+6*reach); Turn(FarArm+"/ForearmFar",-9*inspect);
            Turn(NearLeg,-8*height); Turn(NearLeg+"/ShinNear",10*height);
            Turn(FarLeg,-5*reach); Turn(FarLeg+"/ShinFar",7*reach);
            Turn(Hip+"/Skirt",3*height-4*reach);
            Turn(Head+"/HairFar",3*reach-4*inspect); Turn(Head+"/HairNear",-4*height+3*inspect);
        }

    }
}
