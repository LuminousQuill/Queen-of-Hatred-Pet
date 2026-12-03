using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        static readonly double[] entranceStarts={0,.84,1.84,2.93};
        readonly CastSkeleton[] entrances=new CastSkeleton[4];
        int entranceIndex;
        internal double EntranceStart { get { return entranceStarts[entranceIndex]; } }

        List<Skin> HeartDanceLayers()
        {
            var figure=entrances[entranceIndex]??(entrances[entranceIndex]=new CastSkeleton(entranceIndex));
            return figure.Layers;
        }

        sealed partial class CastSkeleton
        {
            // Pelvis, spine, neck, skirt, two hair joints, clavicles, both arm
            // chains, tucked leg and support leg. Coordinates are local to the cel.
            static readonly Point[][] entrancePivots={
                Points(297,363,315,336,349,284,295,371,256,221,157,375,308,298,354,291,
                    252,300,208,329,166,356,391,265,425,246,464,224,256,442,256,524,263,632,302,448,286,528,291,630),
                Points(321,336,321,298,307,232,320,350,225,190,135,359,291,254,338,242,
                    249,287,222,328,192,367,345,227,363,169,382,101,279,435,261,515,267,612,325,439,297,518,291,621),
                Points(353,334,356,293,352,218,348,348,257,166,139,312,320,235,378,229,
                    272,266,246,307,215,339,388,236,429,225,473,213,310,422,317,478,221,465,354,432,326,533,322,632),
                Points(311,330,315,284,312,217,308,344,214,170,124,325,279,230,336,226,
                    243,245,167,237,187,196,350,264,380,321,415,366,277,413,286,482,192,474,328,430,285,530,272,627)
            };
            static readonly Point[] entranceSoles={new Point(282,670),new Point(281,670),new Point(327,668),new Point(277,668)};
            static readonly Dictionary<string,CastJoint> entranceOwners=new Dictionary<string,CastJoint>{
                {"hair",CastJoint.Hair},{"support",CastJoint.FrontHip},{"tucked",CastJoint.BackHip},{"skirt",CastJoint.Skirt},
                {"temples",CastJoint.Head},{"pink-arm",CastJoint.PinkArm},{"gold-arm",CastJoint.GoldArm},
                {"body",CastJoint.Spine},{"head",CastJoint.Head},{"pink-hand",CastJoint.PinkWrist},{"gold-hand",CastJoint.GoldWrist},
                {"pink-palm",CastJoint.PinkWrist}
            };

            internal CastSkeleton(int index):this("justice-"+index+"-",entrancePivots[index],entranceSoles[index],false) {}

            CastSkeleton(string prefix,Point[] pivots,Point sole,bool heldHem,bool riding=false,bool denseMesh=false)
            {
                SetPivots(pivots);
                Sole=sole;
                Layers=new List<Skin>();
                Func<CastJoint,Point,Weight[]> bind=EntranceWeights;
                if(heldHem) bind=HeldHemWeights;
                if(riding) bind=RiderWeights;
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(prefix+"layout.txt"))
                using(var reader=new StreamReader(stream))
                {
                    string line;
                    while((line=reader.ReadLine())!=null)
                    {
                        var fields=line.Split(' ');
                        Layers.Add(MeshLayer(prefix+fields[0],int.Parse(fields[1],CultureInfo.InvariantCulture),
                            int.Parse(fields[2],CultureInfo.InvariantCulture),entranceOwners[fields[0]],12,bind,riding || denseMesh));
                    }
                }
            }

            double JointDistance(Point p,CastJoint joint)
            {
                int i=(int)joint;
                Vector before=joints[i].Origin-joints[i-1].Origin;
                Vector after=joints[i+1].Origin-joints[i].Origin;
                before.Normalize(); after.Normalize();
                Vector axis=before+after;axis.Normalize();
                return Vector.Multiply(p-joints[i].Origin,axis);
            }

            Weight[] EntranceWeights(CastJoint joint,Point p)
            {
                if(joint==CastJoint.Hair)
                {
                    var axis=joints[(int)CastJoint.HairTip].Origin-joints[(int)joint].Origin;
                    double along=Vector.Multiply(p-joints[(int)joint].Origin,axis)/axis.LengthSquared;
                    if(along<.64) return ChargeBlend(p,CastJoint.Head,joint,(along+.08)/.71);
                    return ChargeBlend(p,joint,CastJoint.HairTip,(along-.64)/.75);
                }
                if(joint==CastJoint.Skirt) return ChargeBlend(p,CastJoint.Pelvis,joint,(p.Y-joints[(int)joint].Origin.Y+16)/56);
                if(joint==CastJoint.GoldArm || joint==CastJoint.PinkArm)
                    return ChargeBlend(p,joint,joint+1,(JointDistance(p,joint+1)+11)/22);
                if(joint==CastJoint.BackHip || joint==CastJoint.FrontHip)
                {
                    var knee=joint+1;var ankle=joint+2;
                    Vector shin=joints[(int)ankle].Origin-joints[(int)knee].Origin;
                    double along=Vector.Multiply(p-joints[(int)knee].Origin,shin)/shin.LengthSquared;
                    if(along>.64) return ChargeBlend(p,knee,ankle,(along-.77)/.28);
                    return ChargeBlend(p,joint,knee,(JointDistance(p,knee)+13)/26);
                }
                return new[]{ChargeWeight(joint,p,1)};
            }
        }

        void PoseEntranceFigure(List<Skin> layers,double time)
        {
            var body=entrances[entranceIndex];
            double t=time-EntranceStart;
            double accent=Gesture(t,0,.28,.37,.81), echo=Gesture(t,.23,.51,.58,1.00);
            double breath=Math.Sin(3.6*t),swing=Math.Sin(3.6*t-.65);
            double lift=0,drift=0;
            if(entranceIndex==0)
            {
                // The hips stay over the shoes while the chest dives and the arms fan out.
                body.Tilt(CastJoint.Spine,5*accent-1.5*echo);body.Tilt(CastJoint.Head,3*accent-2*echo);
                body.Chain(CastJoint.PinkArm,-6*accent,2*echo,-4*echo);
                body.Chain(CastJoint.GoldArm,6*accent,-2*echo,3*echo);
            }
            else if(entranceIndex==1)
            {
                body.Tilt(CastJoint.Spine,-3.7*accent+1.5*echo);body.Tilt(CastJoint.Head,-2.1*accent);
                body.Chain(CastJoint.PinkArm,-1.5+3*accent,-1.2*echo,2*echo);
                body.Chain(CastJoint.GoldArm,-6*accent,3*echo,3*swing);
                // Both pointed shoes brush together and rise on a shared arc.
                body.Chain(CastJoint.BackHip,.7*accent,.8*echo,1.2*accent);
                body.Chain(CastJoint.FrontHip,.7*accent,.8*echo,1.2*accent);
            }
            else if(entranceIndex==2)
            {
                body.Tilt(CastJoint.Spine,3.6*accent-1.3*echo);body.Tilt(CastJoint.Head,-3*accent+.9*echo);
                body.Chain(CastJoint.PinkArm,4-7*accent,2.5*echo,-3*echo);
                body.Chain(CastJoint.GoldArm,4*accent,-3*echo,2*echo);
                body.Chain(CastJoint.BackHip,-2+3*accent,-4*accent+3*echo,3*echo);
                drift=2.8*accent;
            }
            else
            {
                double settle=Math.Exp(-2.4*t)*Math.Sin(8*t);
                body.Tilt(CastJoint.Spine,-3*settle+.8*breath);
                // The gold hand frames the open eye; the pink arm settles beside the skirt.
                body.Tilt(CastJoint.Head,1.2*settle+.65*breath);
                body.Chain(CastJoint.PinkArm,-4.5*settle+1.5*swing,2.7*settle,2*breath);
                body.Chain(CastJoint.BackHip,3.2*breath,6*settle-3*swing,3*breath);
                lift=5*settle+1.2*breath;
            }
            lift+=13*Gesture(time,.77,1.37,1.57,2.15);
            if(DanceInAir) lift+=11+3.1*Math.Sin(Tau*(time+hoverOffset)/durations["Hover"]);
            body.Tilt(CastJoint.Skirt,1.8*swing-2.5*echo);
            body.Tilt(CastJoint.Hair,1.7*swing+1.8*echo);
            body.Tilt(CastJoint.HairTip,2.8*Math.Sin(3.6*t-1.1)+3.2*echo);
            body.Solve(entranceIndex==3);
            const double scale=.449;
            SetPaintedSpeechHead(body,141+drift,333-lift,scale,scale);
            foreach(var skin in layers) for(int i=0;i<skin.Posed.Length;i++)
            {
                Point uv=body.Deform(skin.Weights[i]);
                double x=141+drift+(uv.X-body.Sole.X)*scale, y=333-lift+(uv.Y-body.Sole.Y)*scale;
                var p=new Point((x-Root.X)/RootScale.X,(y-Root.Y)/RootScale.Y);
                skin.Posed[i]=facing==1?p:ProjectPaper(p);
            }
        }
    }
}
