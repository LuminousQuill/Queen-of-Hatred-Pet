using System;
using System.Collections.Generic;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        internal const double DimStarSurpriseDuration=2.70;
        CastSkeleton dimStarHoldBody;
        CastSkeleton DimStarBody
        {
            get { return dimStarHoldBody??(dimStarHoldBody=CastSkeleton.BindDimStar()); }
        }
        Vector dimStarRoot;
        double dimStarHoldTime;
        Skin dimStarHead;
        Texture dimStarRestFace,dimStarLiftedFace;
        int dimStarEyeStep=-1;
        internal Point DimStarHand { get; private set; }
        internal List<Skin> DimStarLayers
        {
            get { return DimStarBody.Layers; }
        }

        sealed partial class CastSkeleton
        {
            internal static CastSkeleton BindDimStar()
            {
                var pivots=Points(246,392,255,356,263,274,244,403,185,245,91,433,
                    236,292,281,291,211,322,252,381,335,362,294,321,291,355,345,334,
                    207,491,213,578,194,700,271,491,267,576,258,700);
                return new CastSkeleton("dimstar-",pivots,new Point(239,740),false);
            }

            internal Point CupDimStar(Point target,double degrees)
            {
                var seat=new Point(386,295);
                double angle=degrees*Rad,cs=Math.Cos(angle),sn=Math.Sin(angle);
                Solve(false);
                Vector gold=joints[(int)CastJoint.GoldWrist].Origin-seat;
                ReachWrist(CastJoint.GoldArm,target+new Vector(cs*gold.X-sn*gold.Y,sn*gold.X+cs*gold.Y),angle);
                var wrist=joints[(int)CastJoint.PinkWrist];
                Vector pink=wrist.Origin-seat;
                ReachWrist(CastJoint.PinkArm,target+new Vector(cs*pink.X-sn*pink.Y,sn*pink.X+cs*pink.Y),angle);
                Solve(false);
                return wrist.At-new Vector(wrist.Cos*pink.X-wrist.Sin*pink.Y,wrist.Sin*pink.X+wrist.Cos*pink.Y);
            }
        }

        internal void PoseDimStar(double t)
        {
            bool surprised=Clip=="DimStarSurprise";
            if(!surprised) dimStarHoldTime=t;
            // Clicking starts a new clip clock, even in the middle of a breath.
            double phase=Tau*(surprised?dimStarHoldTime+t:t)/5;
            double breath=Math.Sin(phase),trail=Math.Sin(phase-.70);
            double glance=surprised?Gesture(t,.04,.28,.78,1.86):0;
            double rise=surprised?Gesture(t,.09,.46,1.08,2.49):0;
            double echo=surprised?Gesture(t,.29,.64,.71,1.43):0;

            var body=DimStarBody;
            body.Tilt(CastJoint.Spine,1.1*breath-.75*rise);
            body.Tilt(CastJoint.Head,2.3*breath-2.8*rise+.32*echo);
            body.Tilt(CastJoint.GoldClavicle,.7*breath-.55*rise);
            body.Tilt(CastJoint.PinkClavicle,-.6*breath+.50*rise);
            body.Tilt(CastJoint.Hair,-1.5*trail+.95*echo);
            body.Tilt(CastJoint.HairTip,-2.4*Math.Sin(phase-1.2)+.8*echo);
            body.Tilt(CastJoint.Skirt,-.8*trail+.35*echo);
            if(MoodActionInAir)
            {
                dimStarRoot=new Vector(2.1*trail,-33+8.2*breath-1.1*rise);
                body.Chain(CastJoint.BackHip,-13-2.8*breath,31+4*trail,-9+2*breath);
                body.Chain(CastJoint.FrontHip,-8+2.3*trail,16-3*breath,1+2*breath);
            }
            else
            {
                dimStarRoot=new Vector(1.1*breath,2+1.4*breath);
                body.PlantShoe(CastJoint.BackHip,dimStarRoot);
                body.PlantShoe(CastJoint.FrontHip,dimStarRoot);
            }
            Point target=body.Sole+new Vector(147-1.5*breath+2.2*rise,-445+2.1*breath-3.3*rise);
            Point seat=body.CupDimStar(target,1.3*trail+.65*rise);
            Point p=DailyPoint(seat,body.Sole,dimStarRoot);
            DimStarHand=new Point(Root.X+p.X*RootScale.X,Root.Y+p.Y*RootScale.Y);
            LiftDimStarGaze(body,glance);
        }

        void LiftDimStarGaze(CastSkeleton body,double amount)
        {
            int step=(int)Math.Round(12*amount);
            if(step==dimStarEyeStep) return;
            dimStarEyeStep=step;
            if(dimStarHead==null)
            {
                dimStarHead=body.Layers.Find(s=>s.Name=="dimstar-head");
                dimStarRestFace=dimStarHead.Art;
            }
            if(step==0) { dimStarHead.Art=dimStarRestFace; return; }
            if(dimStarLiftedFace==null) dimStarLiftedFace=new Texture(dimStarRestFace);
            LiftDimStarEye(168,231,197,235,step/12.0);
            LiftDimStarEye(239,285,207,243,step/12.0);
            dimStarHead.Art=dimStarLiftedFace;
        }

        void LiftDimStarEye(int left,int right,int top,int bottom,double amount)
        {
            // Ease into the surrounding skin at the corners. The upper lash
            // rises by about two screen pixels at normal pet size.
            for(int y=top;y<bottom;y++) for(int x=left;x<right;x++)
            {
                double sides=Smooth((x-left)/12.0)*Smooth((right-x)/12.0);
                double lids=Smooth((y-top)/9.0)*Smooth((bottom-y)/18.0);
                dimStarLiftedFace.Pixels[y*dimStarRestFace.Width+x]=
                    QueenArt.Sample(dimStarRestFace,x,y+5.7*amount*sides*lids);
            }
        }

        internal void SkinDimStar()
        {
            var body=DimStarBody;
            SetPaintedSpeechHead(body,141+dimStarRoot.X*.398,333+dimStarRoot.Y*.398,.398,.398);
            foreach(var skin in body.Layers)
                for(int i=0;i<skin.Posed.Length;i++)
                    skin.Posed[i]=DailyPoint(body.Deform(skin.Weights[i]),body.Sole,dimStarRoot);
        }
    }
}
