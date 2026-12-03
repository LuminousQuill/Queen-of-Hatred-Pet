using System;
using System.Windows;

namespace MagicGirlLove
{
    static class LoveShot
    {
        internal const string Clip="LoveShot";
        internal const string Scatter="ScatterStars";
        internal static bool UsesSwing(string clip) { return clip==Clip || clip==Scatter; }
        internal const double SwingStart=.30, PoseChange=.52, SwingEnd=.73, FireAt=.76, Flight=.88, Duration=1.82;
        // Positive along the handle from its centre, toward the heart-shaped pommel.
        internal const double GripOffset=.35;
    }

    sealed partial class QueenRig
    {
        internal bool ShotInAir;
        CastSkeleton[] shotBodies;
        internal Point ShotWandCenter, ShotWandTip;
        internal double ShotWandAngle;
        int shotPose;
        Vector shotPlacement;
        const double ShotFigureScale=.449;
        CastSkeleton ShotBody { get { PrepareLoveShot();return shotBodies[shotPose]; } }
        internal void PrepareLoveShot()
        {
            if(shotBodies==null)
                shotBodies=new[]{CastSkeleton.ForLoveShot(0),CastSkeleton.ForLoveShot(1)};
        }

        sealed partial class CastSkeleton
        {
            internal static CastSkeleton ForLoveShot(int pose)
            {
                var markers=pose==0?
                    Points(315,369,326,334,331,252,311,381,243,218,139,430,282,284,352,278,
                        242,308,202,358,164,393,375,253,410,202,455,151,268,461,263,547,263,632,331,461,320,546,320,632):
                    Points(351,357,373,324,423,262,338,376,318,209,157,408,338,269,425,292,
                        294,275,237,292,178,296,439,321,471,372,516,412,278,448,275,542,286,627,350,458,363,548,403,632);
                return new CastSkeleton("shot-"+pose+"-",markers,new Point(292,672),false);
            }
            internal Point SolveShotGrip(Point wrist,double palmDegrees,double bindPalmDegrees,double gripDistance)
            {
                Solve(false);
                ReachWrist(CastJoint.PinkArm,wrist,(palmDegrees-bindPalmDegrees)*Rad);
                Solve(false);
                return joints[(int)CastJoint.PinkWrist].At+
                    gripDistance*new Vector(Math.Cos(palmDegrees*Rad),Math.Sin(palmDegrees*Rad));
            }
        }

        void PoseLoveShot(double t)
        {
            var body=ShotBody;
            double sweep=Smooth((t-LoveShot.SwingStart)/(LoveShot.SwingEnd-LoveShot.SwingStart));
            double recover=Smooth((t-1.06)/.69), settle=Smooth((t-LoveShot.FireAt)/.24);
            double wind=Smooth(t/.26)*(1-sweep),kick=Gesture(t,LoveShot.FireAt,.86,.89,1.14);
            double echo=Gesture(t,.84,1.00,1.04,1.28),wave=Math.Sin(Tau*(t+hoverOffset)/durations["Hover"]);
            body.Tilt(CastJoint.Spine,-3*wind+2*sweep-7*kick-8*recover);
            body.Tilt(CastJoint.Head,-1.6*wind-1.2*sweep+3*kick+2.6*recover);
            body.Tilt(CastJoint.Hair,2*wind-4*sweep+4.3*echo+3*recover);
            body.Tilt(CastJoint.HairTip,4*wind-5*sweep+6*echo+5*recover);
            body.Tilt(CastJoint.Skirt,2*wind-4*sweep+3*echo+3*recover);
            body.Chain(CastJoint.GoldArm,4*wind+3*kick-18*recover,-4*kick-5*recover,3*wind+6*echo);
            double lift=0;
            if(ShotInAir)
            {
                lift=12+3.5*wave+3*kick;
                body.Chain(CastJoint.BackHip,-14+2*wave,28-3*wave+8*kick,-9);
                body.Chain(CastJoint.FrontHip,-7-3*wave,15+4*wave,-6);
            }
            // At the drawing change the wrist path lies within reach of both
            // arms. An overextended elbow would snap to a different grip here.
            double arc=Math.Sin(Math.PI*sweep);
            var wrist=new Point(455+61*sweep+8*arc-2*kick-38*recover,
                151+261*sweep-8*wind-12*arc+2*settle-50*recover);
            var grip=body.SolveShotGrip(wrist,-52+93*sweep-16*recover,shotPose==0?-52:41,24+4.5*sweep);
            shotPlacement=new Vector(141,333-lift)-(Vector)body.Sole*ShotFigureScale;
            var hand=(Point)(shotPlacement+(Vector)grip*ShotFigureScale);
            double angle=(-104-7*wind+206*sweep+2.5*settle-75.5*recover)*Rad;
            var localHand=new Point((hand.X-Root.X)/RootScale.X,(hand.Y-Root.Y)/RootScale.Y);
            var projected=ProjectPaper(localHand);
            hand=new Point(Root.X+projected.X*RootScale.X,Root.Y+projected.Y*RootScale.Y);
            ShotWandAngle=angle*facingTarget;
            var axis=new Vector(Math.Sin(ShotWandAngle),-Math.Cos(ShotWandAngle));
            double length=Wand.Height*WandScale*RootScale.X;
            ShotWandCenter=hand+axis*(length*LoveShot.GripOffset);
            ShotWandTip=ShotWandCenter+axis*(length*.49);
        }

        void SkinLoveShot()
        {
            var body=ShotBody;
            var sole=shotPlacement+(Vector)body.Sole*ShotFigureScale;
            SetPaintedSpeechHead(body,sole.X,sole.Y,ShotFigureScale,ShotFigureScale);
            foreach(var skin in body.Layers) for(int i=0;i<skin.Posed.Length;i++)
            {
                Vector v=shotPlacement+(Vector)body.Deform(skin.Weights[i])*ShotFigureScale;
                var p=new Point((v.X-Root.X)/RootScale.X,(v.Y-Root.Y)/RootScale.Y);
                skin.Posed[i]=facing==1?p:ProjectPaper(p);
            }
        }
    }
}
