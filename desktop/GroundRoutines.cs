using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        void PoseRibbonRehearsal(double u)
        {
            double t=8.8*u;
            double survey=Gesture(t,0,.62,.88,1.56);
            double invite=Gesture(t,.92,1.98,2.40,3.20);
            double palm=Gesture(t,1.16,2.12,2.56,3.34);
            double poised=Gesture(t,2.43,3.17,6.63,7.76);
            double nod=Gesture(t,3.16,3.73,3.89,4.46);
            double bow=Gesture(t,4.68,5.65,6.12,7.16);
            double headBow=Gesture(t,4.85,5.85,6.20,7.28);
            double thanks=Gesture(t,6.48,7.40,7.71,8.80);

            // Draw the pink hand out palm-up; bend the knees under the two bows.
            Shift(-13*survey+15*invite-9*bow,5*survey+6*invite+4*poised+19*nod+56*bow);
            Plant(true,0,0); Plant(false,0,0);
            Turn(Spine,-3*survey+3*invite-2*poised+7*nod+16*bow);
            Turn(Chest,2*invite+3*bow);
            Joint(Head).At+=new Vector(-9*survey,7*nod+16*headBow);
            Turn(Head,-8*survey-4*invite+7*nod+11*headBow-5*thanks);
            Turn(Arm,5*survey-55*invite+9*poised+8*bow-27*thanks);
            Turn(Elbow,-13*survey+39*palm-25*poised+35*bow+13*thanks);
            Turn(Elbow+"/HandNear",-8*palm+7*bow);
            Turn(FarArm,19*invite+9*poised+13*bow+9*thanks);
            Turn(FarArm+"/ForearmFar",13*palm+7*bow);
            Turn(Hip+"/Skirt",3*invite-5*bow+3*thanks);
            Turn(Head+"/HairFar",4*survey-9*headBow);
            Turn(Head+"/HairNear",-4*palm-5*headBow+3*thanks);
            Staff(24*invite+16*bow,-29*palm+17*nod+51*headBow-22*thanks,
                Facing*(9*palm-6*nod-17*headBow+6*thanks));
        }

        void PoseBeatPractice(double u)
        {
            double t=10.2*u;
            double listen=Gesture(t,0,.62,.96,1.61);
            double ready=Gesture(t,1.08,1.58,9.24,10.20);

            // Step out, out, in, in. Horizontal travel ends before each landing.
            double nearOut=Gesture(t,1.66,2.06,3.12,3.49);
            double farOut=Gesture(t,2.39,2.78,3.86,4.24);
            double near=Gesture(t,1.54,1.81,1.91,2.22)+Gesture(t,3.00,3.24,3.36,3.66);
            double far=Gesture(t,2.26,2.52,2.64,2.95)+Gesture(t,3.74,3.99,4.10,4.42);
            double miss=Gesture(t,4.53,4.87,5.86,6.48);
            double check=Gesture(t,4.88,5.21,5.68,6.37);
            // Pick up the beat with one quiet tap, then answer with higher ones.
            double farTap=.52*Gesture(t,6.56,6.80,6.87,7.16)+Gesture(t,7.92,8.20,8.27,8.59);
            double nearTap=Gesture(t,7.18,7.44,7.51,7.83)+Gesture(t,8.63,8.97,9.05,9.46);
            double farLift=far+farTap,nearLift=near+nearTap;
            double weight=farLift-nearLift;
            double accent=farLift+nearLift;
            double finish=Gesture(t,9.12,9.49,9.63,10.20);

            Shift(6*listen+31*weight-28*miss,5*listen+13*ready+12*accent+15*miss+10*finish);
            Plant(true,64*nearOut+26*nearTap+21*miss,52*near+65*nearTap+67*miss);
            Plant(false,-45*farOut-22*farTap,48*far+59*farTap);
            Turn(Spine,3*listen-4*weight-5*miss+4*finish);
            Turn(Chest,3*weight+2*check);
            Turn(Head,-13*listen-5*weight+14*check-6*finish);
            Turn(Arm,-17*listen-13*ready-26*farLift+12*nearLift-37*miss-13*finish);
            Turn(Elbow,-23*listen+20*ready+19*farLift-24*nearLift-15*miss);
            Turn(Elbow+"/HandNear",-6*weight+6*check);
            Turn(FarArm,5*ready+21*nearLift-9*farLift+17*miss+11*finish);
            Turn(FarArm+"/ForearmFar",10*nearLift+10*miss);
            Turn(Head+"/HairNear",4*weight-4*check); Turn(Hip+"/Skirt",-5*weight+4*miss);
            Staff(8*listen+16*weight+14*miss,-17*listen-36*accent-43*miss+11*finish,
                Facing*(4*listen+8*weight+12*miss-4*finish));
        }
    }
}
