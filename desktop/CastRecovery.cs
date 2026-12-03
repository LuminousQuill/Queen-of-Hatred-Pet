using System;
using System.Collections.Generic;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        internal bool OnRestingWand { get { return Clip==LoveHateCast.Clip && LoveHate.Stage==CastStage.CatchBreath; } }
        CastSkeleton restingRider;
        CastSkeleton RestingRider { get { return restingRider??(restingRider=CastSkeleton.BindRider(Wand)); } }

        sealed partial class CastSkeleton
        {
            internal static CastSkeleton BindRider(Texture wand)
            {
                var seat=new Point(321,496);
                var rider=new CastSkeleton("recovery-",Points(321,496,358,400,422,246,331,427,318,239,234,432,
                    435,277,363,275,448,298,455,366,446,334,350,301,357,370,379,437,
                    341,468,439,495,451,642,319,466,391,494,352,625),seat,false,true);
                var uv=new[]{new Point(0,0),new Point(wand.Width,0),new Point(0,wand.Height),new Point(wand.Width,wand.Height)};
                var staff=new Skin{Name="recovery-wand",Art=wand,UV=uv,Posed=new Point[4],
                    Triangles=new[]{0,1,2,1,3,2},Weights=new Weight[4][]};
                for(int i=0;i<uv.Length;i++)
                {
                    double along=(uv[i].Y-wand.Height*.53)*.54;
                    var corner=seat+new Vector(along,(wand.Width*.5-uv[i].X)*.54+.045*along);
                    staff.Weights[i]=new[]{rider.ChargeWeight(CastJoint.Pelvis,corner,1)};
                }
                // The pole passes in front of the trailing hair and below the skirt and thighs.
                rider.Layers.Insert(1,staff);
                return rider;
            }

            Weight[] RiderWeights(CastJoint layer,Point p)
            {
                if(layer==CastJoint.FrontHip || layer==CastJoint.BackHip)
                {
                    var knee=layer+1;
                    if(p.Y<550) return ChargeBlend(p,CastJoint.Pelvis,knee,(p.Y-487)/48);
                    return ChargeBlend(p,knee,layer+2,(p.Y-joints[(int)layer+2].Origin.Y+8)/22);
                }
                // Painted contacts share the same weights on either side of a cut.
                // The hand on the knee stays seated; the other follows the moving ribcage.
                var weights=new double[joints.Length]; weights[0]=1;
                Paint(weights,CastJoint.Spine,1-Smooth((p.Y-353)/103));
                Paint(weights,CastJoint.Head,1-Smooth((p.Y-246)/41));
                if(layer==CastJoint.Hair)
                {
                    double free=Smooth((292-p.X)/75)*Smooth((p.Y-254)/95);
                    Paint(weights,CastJoint.Hair,free);
                    Paint(weights,CastJoint.HairTip,free*Smooth((p.Y-332)/146));
                }
                var list=new List<Weight>();
                for(int i=0;i<weights.Length;i++)
                    if(weights[i]>0) list.Add(ChargeWeight((CastJoint)i,p,weights[i]));
                return list.ToArray();
            }
        }

        void PoseRestingRider(double t)
        {
            var body=RestingRider;
            double phase=Tau*(.36*t+1.82*(1-Math.Exp(-.48*t)));
            double breath=Math.Sin(phase),lag=Math.Sin(phase-.57),effort=.38+.62*Math.Exp(-t/3.8);
            double floatPhase=Tau*t/3.45;
            body.Tilt(CastJoint.Spine,1.2+(3.8*breath+.65*Math.Sin(2*phase))*effort);
            body.Tilt(CastJoint.Head,1.5+3*effort*lag);
            body.Tilt(CastJoint.Hair,-1.8*lag*effort);
            body.Tilt(CastJoint.HairTip,2.8*Math.Sin(floatPhase-.42)-1.8*Math.Sin(phase-.95)*effort);
            body.Tilt(CastJoint.BackKnee,3.5*Math.Sin(floatPhase-.55));
            body.Tilt(CastJoint.FrontKnee,4.3*Math.Sin(floatPhase-.92));
            body.Tilt(CastJoint.BackAnkle,-2.0*Math.Sin(floatPhase-.96));
            body.Tilt(CastJoint.FrontAnkle,-2.3*Math.Sin(floatPhase-1.18));
            body.Solve(false);
            const double size=.403;
            double x=136+1.6*Math.Sin(floatPhase-.5);
            double y=229+3.8*Math.Sin(floatPhase)+4.2*Math.Exp(-2.7*t)*Math.Sin(5*t);
            double rise=2.2*effort*breath;
            SetPaintedSpeechHead(body,x,y-rise,size,size);
            foreach(var skin in body.Layers)
            for(int i=0;i<skin.Posed.Length;i++)
            {
                var p=body.Deform(skin.Weights[i]);
                double ribs=skin.Name=="recovery-wand"?0:1-Smooth((p.Y-309)/140);
                var local=new Point((x+(p.X-body.Sole.X)*size-Root.X)/RootScale.X,
                    (y+(p.Y-body.Sole.Y)*size-rise*ribs-Root.Y)/RootScale.Y);
                skin.Posed[i]=facing==1?local:ProjectPaper(local);
            }
        }
    }
}
