using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        void PoseCheerBounce(double u)
        {
            double dip=Gesture(u,0,.14,.16,.28)+.77*Gesture(u,.35,.47,.49,.60);
            double spring=Gesture(u,.17,.29,.32,.44)+.82*Gesture(u,.50,.63,.67,.83);
            double catchStep=Gesture(u,.74,.83,.84,1);
            Shift(5*spring,40*dip-9*spring+13*catchStep);
            // Roll the ankles over the painted toe boxes. The far shoe has a
            // longer toe; its ankle must rise further for the same pitch.
            Plant(false,22*spring,16.4*spring); Plant(true,22*spring,13.3*spring);
            Turn(FarLeg+"/ShinFar/FootFar",24*spring); Turn(NearLeg+"/ShinNear/FootNear",24*spring);
            Turn(Spine,6*dip-4*spring); Turn(Head,-4*dip-4*spring);
            Turn(Arm,8*dip-32*spring); Turn(Elbow,-17*spring);
            Turn(FarArm,-6*dip+24*spring); Turn(FarArm+"/ForearmFar",12*spring);
            Turn(Hip+"/Skirt",-5*spring+3*catchStep);
            Turn(Head+"/HairNear",5*dip-6*catchStep);
            Staff(12*spring,15*dip-46*spring,8*spring-4*catchStep);
            Smile=u>.20 && u<.79;
        }

        void PoseStarPeek(double u)
        {
            double drawBack=Gesture(u,0,.12,.16,.31);
            double lean=Gesture(u,.16,.44,.66,.96), peer=Gesture(u,.24,.49,.72,.94);
            Shift(38*lean-8*drawBack,21*lean+8*drawBack);
            Plant(true,0,0); Plant(false,0,0);
            Turn(Spine,3.5*lean-4*drawBack); Turn(Chest,3*lean);
            Joint(Head).At+=new Vector(12*peer,-4*peer);
            Turn(Head,-12*peer); Turn(Arm,-47*peer); Turn(Elbow,-43*peer);
            Turn(Elbow+"/HandNear",16*peer); Turn(FarArm,18*lean);
            Turn(Hip+"/Skirt",2*lean); Turn(Head+"/HairFar",8*peer);
            Staff(-68*peer,92*peer,(-12*peer+4*drawBack)*Facing);
            Blink=u>.14 && u<.18;
        }

        void PoseHeadDroop(double u)
        {
            double brace=Gesture(u,0,.13,.18,.34);
            double slump=Gesture(u,.16,.44,.66,.97), hang=Gesture(u,.25,.54,.72,1);
            Shift(6*slump,29*slump+4*brace);
            Plant(true,0,0); Plant(false,0,0);
            Joint(Chest).At+=new Vector(0,-8*brace+11*slump);
            Joint(Head).At+=new Vector(10*slump,22*slump);
            Turn(Spine,-3*brace+6*slump); Turn(Head,9*slump);
            Turn(Arm,-7*brace-6*hang); Turn(Elbow,-8*brace+55*hang);
            Turn(Elbow+"/HandNear",17*hang); Turn(FarArm,-10*hang);
            Turn(Head+"/HairFar",-7*hang); Turn(Hip+"/Skirt",3*slump);
            Staff(-12*hang,43*hang-10*brace,-9*hang);
            Blink=u>.34 && u<.55;
        }

        void PoseAirLookAround(double u)
        {
            double listen=Gesture(u,0,.12,.17,.30);
            double behind=Gesture(u,.08,.24,.34,.54),ahead=Gesture(u,.40,.59,.73,.96);
            double shoulders=Gesture(u,.15,.29,.37,.58)-Gesture(u,.47,.65,.77,1);
            double gaze=ahead-behind;
            Shift(-13*shoulders,-7*listen);
            Turn(Chest,-4*shoulders); Joint(Head).At+=new Vector(20*gaze,-6*listen);
            Turn(Head,10*gaze); Turn(Arm,-24*ahead+7*behind); Turn(Elbow,-34*ahead);
            Turn(FarArm,17*behind); Turn(FarArm+"/ForearmFar",11*behind);
            Turn(NearLeg,5*shoulders); Turn(FarLeg,-4*shoulders);
            Turn(Head+"/HairNear",7*shoulders); Turn(Hip+"/Skirt",-4*shoulders);
            Staff(-23*shoulders,-19*ahead,8*shoulders);
            Blink=u>.373 && u<.408;
        }

        void PoseAirSigh(double u)
        {
            double inhale=Gesture(u,.01,.23,.29,.46);
            double exhale=Gesture(u,.30,.59,.69,.97),trail=Gesture(u,.40,.66,.76,1);
            Shift(0,-20*inhale+26*exhale);
            Joint(Chest).At+=new Vector(0,-10*inhale+8*exhale);
            Joint(Head).At+=new Vector(7*exhale,17*exhale);
            Turn(Spine,-5*inhale+5*exhale); Turn(Head,-4*inhale+7*exhale);
            Turn(Arm,-16*inhale+9*exhale); Turn(Elbow,-15*inhale+41*exhale);
            Turn(Elbow+"/HandNear",14*trail); Turn(FarArm,8*inhale-14*exhale);
            Turn(NearLeg,9*exhale); Turn(NearLeg+"/ShinNear",-14*exhale);
            Turn(FarLeg,7*trail); Turn(FarLeg+"/ShinFar",-10*trail);
            Turn(Head+"/HairNear",-6*trail); Turn(Hip+"/Skirt",4*trail);
            Staff(-16*trail,-18*inhale+45*trail,-8*trail);
            Blink=u>.32 && u<.61;
        }
    }
}
