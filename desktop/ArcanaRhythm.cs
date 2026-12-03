using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed class ArcanaRhythm
    {
        internal const string Clip="ArcanaRhythm";
        internal const double Duration=7.20;
        internal const double Leap=.74, Aim=1.62, ReleaseAt=Aim+.70, Impact=.18, ReleaseDuration=1.16;
        internal int Pose(double t) { return t>=ReleaseAt?3:t>=Aim?2:t>=Leap?1:0; }
        internal double PoseStart(double t) { return t>=ReleaseAt?ReleaseAt:t>=Aim?Aim:t>=Leap?Leap:0; }
        internal bool Finished(double t) { return t>=Duration; }
    }

    sealed partial class QueenRig
    {
        internal readonly ArcanaRhythm Rhythm=new ArcanaRhythm();
        readonly CastSkeleton[] rhythmBodies=new CastSkeleton[4];
        int rhythmIndex;
        CastSkeleton RhythmBody { get { return rhythmBodies[rhythmIndex]??(rhythmBodies[rhythmIndex]=CastSkeleton.ForRhythm(rhythmIndex)); } }
        internal Point WingRoot { get; private set; }

        sealed partial class CastSkeleton
        {
            // Markers are on the full painted sheet, in rig order from pelvis to ankles.
            static readonly Point[][] rhythmMarkers={
                Points(290,445,310,418,336,369,292,453,247,274,140,394,282,385,349,381,
                    242,398,189,433,143,463,379,325,408,291,439,257,246,473,281,505,204,590,364,462,410,486,354,581),
                Points(865,321,872,290,857,222,864,342,748,158,660,287,834,244,889,236,
                    806,284,774,325,742,372,900,217,925,147,941,95,834,400,823,454,752,585,891,405,859,478,814,595),
                Points(329,987,330,949,326,888,325,1006,231,828,98,952,298,919,350,906,
                    249,947,211,990,165,1031,371,904,416,896,469,888,277,1065,242,1152,187,1290,354,1070,359,1158,394,1290),
                Points(906,987,895,957,863,889,915,1013,750,828,651,979,843,916,900,904,
                    815,950,776,989,732,1025,924,904,956,872,954,804,893,1062,882,1155,779,1119,952,1074,889,1170,807,1318)
            };
            static readonly Point[] rhythmSoles={new Point(285,632),new Point(767,647),new Point(296,1352),new Point(802,1372)};
            internal static CastSkeleton ForRhythm(int k)
            {
                Vector offset=new Vector(k%2*561,k/2*680);
                var p=Array.ConvertAll(rhythmMarkers[k],v=>v-offset);
                return new CastSkeleton("rhythm-"+k+"-",p,rhythmSoles[k]-offset,false);
            }
            internal Point FeatherRoot { get { return joints[(int)CastJoint.Spine].At; } }
            internal void SolveRhythm(bool salute)
            {
                Solve(false);
                if(salute) { HoldContact(CastJoint.PinkArm,CastJoint.Head);Solve(false); }
            }
        }

        void PoseRhythm(double t)
        {
            var body=RhythmBody;
            double age=t-Rhythm.PoseStart(t),wave=Math.Sin(Tau*t/2.16),late=Math.Sin(Tau*t/2.16-.75);
            double dip=Gesture(t,.04,.42,.49,.78);
            double takeoff=Smooth((t-.53)/.55);
            double lift=takeoff*(21+3*wave)+7*Gesture(t,.65,1.18,1.28,1.76)-5*dip;
            double kick=rhythmIndex==3?Gesture(age,.14,.235,.26,.58):0;
            double spring=rhythmIndex==3?Gesture(age,.36,.57,.62,.87):0;
            lift+=3.4*kick-1.6*spring;
            double drift=1.4*takeoff*late-11*kick+3.6*spring;
            double spine=wave*.9+2.8*dip-4.8*kick+1.9*spring;
            body.Tilt(CastJoint.Spine,spine);
            body.Tilt(CastJoint.Head,-.58*spine+.45*late);
            body.Tilt(CastJoint.Hair,1.6*late+2.7*dip-3.4*kick);
            body.Tilt(CastJoint.HairTip,2.3*Math.Sin(Tau*t/2.16-1.24)+4*Gesture(t,.67,1.23,1.43,1.97)+4*kick);
            body.Tilt(CastJoint.Skirt,1.3*late-2.8*dip+2*kick);
            body.Chain(CastJoint.GoldArm,1.8*wave+4*dip-3*kick,-1.1*late,2.1*late);
            body.Chain(CastJoint.PinkArm,(rhythmIndex==2?-.85:1.4)*wave-3*dip,1.1*late,-1.2*late);
            body.Chain(CastJoint.FrontHip,.8*late-1.3*kick,1.2*wave,1.2*late);
            body.Chain(CastJoint.BackHip,1.6*late+3.3*kick,-1.8*wave+4*kick,1.7*late);
            const double scale=.444;
            if(rhythmIndex==0)
            {
                Vector drop=new Vector(drift,-lift)/scale;
                body.PlantShoe(CastJoint.BackHip,drop);body.PlantShoe(CastJoint.FrontHip,drop);
            }
            body.SolveRhythm(rhythmIndex==3);
            SetPaintedSpeechHead(body,141+drift,333-lift,scale,scale);
            Vector placement=new Vector(141+drift-scale*body.Sole.X,333-lift-scale*body.Sole.Y);
            foreach(var skin in body.Layers) for(int i=0;i<skin.Posed.Length;i++)
            {
                Point uv=body.Deform(skin.Weights[i]);
                var p=new Point((placement.X+uv.X*scale-Root.X)/RootScale.X,(placement.Y+uv.Y*scale-Root.Y)/RootScale.Y);
                skin.Posed[i]=facing==1?p:ProjectPaper(p);
            }
            Point root=body.FeatherRoot;
            double wx=placement.X+scale*root.X;
            if(facing!=1) wx=Root.X+RootScale.X*ProjectPaper(new Point((wx-Root.X)/RootScale.X,0)).X;
            WingRoot=new Point(wx,placement.Y+scale*root.Y-10);
        }
        void PoseRhythmStaff(double t)
        {
            double swept=Smooth((t-.25)/1.20),age=t-ArcanaRhythm.ReleaseAt;
            double recoil=Gesture(age,.14,.23,.26,.58);
            Staff(68*Smooth(t/.36)*(1-swept)+90*swept+12*Math.Sin(t*2.91)*swept-34*recoil,
                -125*swept-56*Gesture(t,.38,1.04,1.19,1.74)+8*Math.Cos(t*2.91)*swept,
                -353*swept+3*Math.Sin(t*2.91)*swept-14*recoil);
        }
    }
}

