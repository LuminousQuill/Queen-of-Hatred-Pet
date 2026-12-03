using System;
using System.Windows;

namespace MagicGirlLove
{
    // Optional audition clips. The live desktop pursuit keeps its selected animation.
    sealed partial class QueenRig
    {
        internal bool IsRunStudy { get { return Clip=="RunStudyA" || Clip=="RunStudyB" || Clip=="RunStudyC"; } }
        // Wrist positions relative to the shoulder: contact, compression, passing,
        // flight, opposite contact, and recovery. Tangents wrap across the loop.
        static readonly Point[] shortPump={new Point(-38,157),new Point(-33,166),new Point(5,152),new Point(55,128),
            new Point(80,112),new Point(68,121),new Point(31,155),new Point(-13,172)};
        static readonly Point[] drivePump={new Point(-85,152),new Point(-75,160),new Point(0,148),new Point(85,104),
            new Point(122,72),new Point(99,83),new Point(28,133),new Point(-49,160)};
        static readonly Point[] skipPump={new Point(-46,150),new Point(-60,159),new Point(-30,166),new Point(39,151),
            new Point(72,115),new Point(77,99),new Point(54,121),new Point(-2,143)};
        static Point WristTarget(Point[] keys,double phase)
        {
            double scaled=phase*keys.Length;
            int i=(int)scaled,mask=keys.Length-1;
            Point a=keys[i&mask],b=keys[(i+1)&mask];double t=scaled-i,h=Smooth(t);
            return a+(b-a)*h+(b-keys[(i-1)&mask])*(.5*t*(1-t)*(1-t))
                +(keys[(i+2)&mask]-a)*(.5*t*t*(t-1));
        }
        void StudyArm(bool near,double phase,double torso,Point[] keys)
        {
            var at=WristTarget(keys,phase);
            if(!near) { at.X=at.X*1.12-7; at.Y+=30; }
            var a=RunElbow-RunShoulder(near);var b=RunWrist-RunElbow;
            double bend=-Math.Acos(Math.Max(-1,Math.Min(1,(((Vector)at).LengthSquared-a.LengthSquared-b.LengthSquared)/(2*a.Length*b.Length))));
            double aim=Math.Atan2(at.Y,at.X)-Math.Atan2(b.Length*Math.Sin(bend),a.Length+b.Length*Math.Cos(bend));
            string upper=near?Arm:FarArm,lower=upper+(near?"/ForearmNear":"/ForearmFar");
            var elbow=Joint(lower); var wrist=Joint(lower+(near?"/HandNear":"/HandFar"));
            elbow.At=(Point)a; wrist.At=(Point)b;
            Joint(upper).Angle=aim-Math.Atan2(a.Y,a.X)-torso*Rad;
            elbow.Angle=bend+Math.Atan2(a.Y,a.X)-Math.Atan2(b.Y,b.X);
            wrist.Angle=(Clip=="RunStudyC"?15-12*Math.Cos(Tau*phase):4+5*Math.Sin(Tau*phase-.5))*Rad;
        }
        void StudyFoot(bool near,double phase,double direction,double contact,double lift)
        {
            double swing=Math.Max(0,(phase-contact)/(1-contact));
            double arc=Math.Sin(Math.PI*swing), travel=126*Duration/RootScale.X;
            double stride=travel*(contact*.5-phase+Smooth(swing));
            PlantStride(near,stride*direction,lift*arc*arc*(1+.33*Math.Sin(Tau*swing)));
            Turn(near?NearLeg+"/ShinNear/FootNear":FarLeg+"/ShinFar/FootFar",arc*arc*(22-40*swing));
        }
        void PoseRunStudy(double phase,double direction)
        {
            bool drive=Clip=="RunStudyB",skip=Clip=="RunStudyC";
            double beat=Tau*phase,compression=Math.Cos(2*beat-1.23);
            double contact=drive?.38:skip?.29:.46,lift=drive?107:skip?139:61;
            Shift(0,(skip?11:18)+(skip?29:drive?18:7)*compression);
            StudyFoot(true,phase,direction,contact,lift);StudyFoot(false,(phase+.5)%1,direction,contact,lift);
            double lean=(drive?17:skip?5:7)+(drive?3:1.8)*compression;
            double chest=(drive?4:skip?3.5:2)*Math.Cos(beat-.22);
            Turn(Spine,lean);Turn(Chest,chest);Turn(Head,-lean*.73-2*Math.Cos(2*beat-1.7));
            var keys=drive?drivePump:skip?skipPump:shortPump;
            StudyArm(true,phase,lean+chest,keys);StudyArm(false,(phase+.5)%1,lean+chest,keys);
            Turn(Hip+"/Skirt",(drive?5:2)+(skip?7:drive?4:2.5)*Math.Cos(2*beat-1.85));
            Turn(Head+"/HairFar",(drive?8:3)+(skip?7:4)*Math.Cos(2*beat-2.1));
            Turn(Head+"/HairNear",2+(skip?4:2)*Math.Cos(2*beat-2.4));
        }
    }
}
