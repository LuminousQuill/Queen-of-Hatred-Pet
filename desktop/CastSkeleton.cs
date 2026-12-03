using System;
using System.Collections.Generic;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        // Bind in each illustration's own pixel coordinates. Both wrist branches
        // and both leg branches have their own joint lengths in each pose.
        enum CastJoint { Pelvis, Spine, Head, Skirt, Hair, HairTip, GoldClavicle, PinkClavicle,
            GoldArm, GoldElbow, GoldWrist, PinkArm, PinkElbow, PinkWrist,
            BackHip, BackKnee, BackAnkle, FrontHip, FrontKnee, FrontAnkle }

        void SetPaintedSpeechHead(CastSkeleton body,double soleX,double soleY,double sx,double sy)
        {
            Vector offset=body.HeadFromSole;
            SetSpeechHead(soleX+offset.X*sx,soleY+offset.Y*sy);
        }

        sealed partial class CastSkeleton
        {
            static readonly int[] parents={-1,0,1,0,2,4,1,1,6,8,9,7,11,12,0,14,15,0,17,18};
            readonly Bone[] joints=new Bone[parents.Length];
            readonly double[] angles=new double[parents.Length];
            readonly Point[] ends;
            readonly CastStage pose;
            internal readonly List<Skin> Layers;
            internal readonly Point Sole;
            internal Vector HeadFromSole { get { return joints[(int)CastJoint.Head].At-Sole; } }
            internal readonly double ScaleX;

            static Point[] Points(params int[] xy)
            {
                var result=new Point[xy.Length/2];
                for(int i=0;i<result.Length;i++) result[i]=new Point(xy[2*i],xy[2*i+1]);
                return result;
            }
            internal static CastSkeleton Bind(int pose)
            {
                if(pose==0) return new CastSkeleton(CastStage.Chant,new Point(510,1501),.204,
                    Points(526,837, 542,751, 558,535, 525,804, 386,470, 227,767, 525,544, 565,544,
                        454,617, 540,657, 648,666, 609,613, 700,678, 838,666,
                        419,947, 374,1183, 305,1410, 605,949, 649,1182, 696,1411),
                    Points(723,568, 901,575, 343,1484, 740,1481));
                if(pose==1) return new CastSkeleton(CastStage.ChargeOne,new Point(511,1442),.204,
                    Points(481,865, 526,785, 620,659, 477,833, 472,498, 262,570, 546,617, 612,619,
                        508,711, 584,759, 683,767, 629,697, 749,727, 862,710,
                        364,949, 296,1140, 209,1352, 547,966, 620,1149, 699,1346),
                    Points(750,688, 948,623, 250,1415, 758,1407));
                return new CastSkeleton(CastStage.HeartPose,new Point(546,1487),.194,
                    Points(579,815, 575,722, 568,510, 576,792, 370,502, 229,777, 545,510, 600,534,
                        439,566, 263,552, 305,454, 652,620, 749,756, 834,858,
                        493,950, 548,1098, 355,1081, 637,957, 552,1180, 526,1401),
                    Points(443,397, 940,908, 311,1155, 577,1472));
            }
            void SetPivots(Point[] pivots)
            {
                for(int i=0;i<joints.Length;i++)
                    joints[i]=new Bone{Parent=parents[i],Origin=pivots[i],Rest=parents[i]<0?pivots[i]:(Point)(pivots[i]-pivots[parents[i]])};
            }
            CastSkeleton(CastStage pose,Point sole,double scaleX,Point[] pivots,Point[] tips)
            {
                this.pose=pose; Sole=sole; ScaleX=scaleX; ends=tips;
                SetPivots(pivots);
                if(pose==CastStage.ChargeOne)
                {
                    Layers=BindChargeLayers();
                    return;
                }
                var texture=new Texture(pose==CastStage.Chant?"cast-chant.png":"cast-pose.png");
                // Split along the transparent gap between bangs and palms, or between
                // flowing hair and tucked shoe. The two silhouettes can pass one another
                // without a strip of invisible cloth dragging the pixels between them.
                Point[] seam=pose==CastStage.HeartPose?Points(0,1040,288,1038,336,1018,360,1025,384,1034,432,1021,480,1026,512,1015,1024,1015):
                    Points(0,518,656,518,680,524,704,517,728,532,752,530,776,549,840,525,1024,500);
                const int cols=65;
                var uv=new List<Point>();var weights=new List<Weight[]>();var triangles=new List<int>();
                for(int band=0;band<2;band++)
                {
                    int rows=1+(int)Math.Ceiling((band==0?seam[0].Y:texture.Height-seam[0].Y)/30);
                    int first=uv.Count;
                    for(int y=0;y<rows;y++) for(int x=0;x<cols;x++)
                    {
                        double px=x*texture.Width/(cols-1.0),split=CutHeight(seam,px),f=y/(rows-1.0);
                        var p=new Point(px,band==0?f*split:split+f*(texture.Height-split));
                        uv.Add(p); weights.Add(BindVertex(p,band));
                        if(x==0 || y==0) continue;
                        int i=first+(y-1)*cols+x-1;
                        if(HasInk(texture,uv[i],uv[i+1],uv[i+cols],p))
                            triangles.AddRange(new[]{i,i+1,i+cols,i+1,i+cols+1,i+cols});
                    }
                }
                Layers=new List<Skin>{new Skin{Name="cast_figure",Art=texture,UV=uv.ToArray(),Weights=weights.ToArray(),
                    Posed=new Point[uv.Count],Triangles=triangles.ToArray()}};
            }
            static double CutHeight(Point[] line,double x)
            {
                int i=1;while(i<line.Length-1 && line[i].X<x) i++;
                Point a=line[i-1],b=line[i];return a.Y+(b.Y-a.Y)*(x-a.X)/(b.X-a.X);
            }
            static bool HasInk(Texture art,Point a,Point b,Point c,Point d)
            {
                int left=Math.Max(0,(int)a.X-1),right=Math.Min(art.Width-1,(int)Math.Ceiling(b.X)+1);
                int top=Math.Max(0,(int)Math.Min(a.Y,b.Y)-1),bottom=Math.Min(art.Height-1,(int)Math.Ceiling(Math.Max(c.Y,d.Y))+1);
                for(int y=top;y<=bottom;y++) for(int x=left;x<=right;x++)
                    if((uint)art.Pixels[y*art.Width+x]>>24!=0) return true;
                return false;
            }
            static void Paint(double[] weights,CastJoint joint,double amount)
            {
                if(amount<=0) return;
                for(int j=0;j<weights.Length;j++) weights[j]*=1-amount;
                weights[(int)joint]+=amount;
            }
            void BindLimb(double[] weights,Point p,CastJoint first,Point end,bool leg,double exposure,double isolation)
            {
                int j=(int)first; double length=0,along=0,total=0,distance=double.PositiveInfinity;
                Point a=joints[j].Origin,b=joints[j+1].Origin,c=joints[j+2].Origin;
                double upper=(b-a).Length,lower=(c-b).Length;
                for(int n=0;n<3;n++)
                {
                    Point start=joints[j+n].Origin;
                    Vector axis=(n<2?joints[j+n+1].Origin:end)-start;
                    double u=Math.Max(0,Math.Min(1,Vector.Multiply(p-start,axis)/axis.LengthSquared));
                    double d=(p-(start+u*axis)).Length;
                    distance=Math.Min(distance,d);
                    // The folded shin can lie alongside its thigh. Blend both
                    // projections continuously at their shared contour.
                    double proximity=1/(1+d*d/1600);
                    proximity=proximity*proximity*proximity;
                    along+=proximity*(length+u*axis.Length);total+=proximity;
                    length+=axis.Length;
                }
                along/=total;
                double radius=leg?64:40;
                double alpha=Math.Max(isolation,1-Smooth((distance-radius)/(leg?100:85)))*exposure;
                // The femurs start behind the hem. The short blend under the
                // lace keeps the skirt and the visible thigh joined when lifting.
                if(leg) alpha*=Smooth((p.Y-a.Y-12)/82);
                if(alpha<=0) return;
                double elbow=Smooth((along-upper+43)/86),wrist=Smooth((along-upper-lower+31)/62);
                for(int i=0;i<weights.Length;i++) weights[i]*=1-alpha;
                weights[j]+=alpha*(1-elbow);
                weights[j+1]+=alpha*elbow*(1-wrist);
                weights[j+2]+=alpha*elbow*wrist;
            }
            Weight[] BindVertex(Point p,int band)
            {
                var weights=new double[joints.Length]; weights[0]=1;
                Point hip=joints[0].Origin,neck=joints[(int)CastJoint.Head].Origin,hair=joints[(int)CastJoint.Hair].Origin;
                Paint(weights,CastJoint.Spine,Smooth((hip.Y+12-p.Y)/130));
                Paint(weights,CastJoint.Head,Smooth((neck.Y+54-p.Y)/96));
                Paint(weights,CastJoint.Skirt,Smooth((p.Y-hip.Y+34)/118)*(1-Smooth((p.Y-1010)/98)));
                double locks=Smooth((hair.X+48-p.X)/148)*Smooth((p.Y-hair.Y+38)/132);
                Paint(weights,CastJoint.Hair,locks);
                Point bend=joints[(int)CastJoint.HairTip].Origin;
                Vector axis=bend-hair;
                Paint(weights,CastJoint.HairTip,locks*Smooth((Vector.Multiply(p-hair,axis)/axis.LengthSquared-.47)/.96));
                bool tucked=pose==CastStage.HeartPose;
                double footGap=tucked?(1-Smooth((p.X-423)/60))*(1-Smooth((p.Y-1182)/80)):0;
                double leg=tucked && band==0?1-footGap:1;
                BindLimb(weights,p,CastJoint.FrontHip,ends[3],true,leg,0);
                BindLimb(weights,p,CastJoint.BackHip,ends[2],true,leg,band==1?footGap:0);
                if(tucked)
                {
                    // In the salute drawing the exposed calf turns back across the
                    // thigh. Its upper contour belongs to the shin all the way to the knee.
                    double calf=(1-Smooth((p.X-465)/108))*(1-Smooth((p.Y-1174)/75));
                    if(band==0) calf*=Smooth((p.X-448)/35)*Smooth((p.Y-958)/55);
                    double shoe=Smooth((389-p.X)/65);
                    for(int i=0;i<weights.Length;i++) weights[i]*=1-calf;
                    weights[(int)CastJoint.BackKnee]+=calf*(1-shoe);
                    weights[(int)CastJoint.BackAnkle]+=calf*shoe;
                }
                double crown=!tucked && band==0?Smooth((p.X-676)/45):0;
                double cuff=joints[(int)CastJoint.PinkWrist].Origin.X;
                double hand=Smooth((p.X-cuff+12)/55)*(1-Smooth((Math.Abs(p.Y-ends[1].Y)-137)/70));
                BindLimb(weights,p,CastJoint.PinkArm,ends[1],false,1-crown,hand);
                BindLimb(weights,p,CastJoint.GoldArm,ends[0],false,1-crown,0);
                Paint(weights,CastJoint.Head,crown);
                var result=new List<Weight>();
                for(int i=0;i<weights.Length;i++) if(weights[i]>0)
                    result.Add(new Weight{Bone=i,Value=weights[i],Offset=p-joints[i].Origin});
                return result.ToArray();
            }
            internal void Tilt(CastJoint joint,double degrees) { angles[(int)joint]=degrees*Rad; }
            internal void Chain(CastJoint first,double upper,double lower,double tip)
            {
                int i=(int)first;angles[i]=upper*Rad;angles[i+1]=lower*Rad;angles[i+2]=tip*Rad;
            }
            // Keep the victory sign registered to the eye as the head tips.
            // Solve in the chest's local axes with the painted elbow's bend sign.
            void SaluteHand()
            {
                int arm=(int)CastJoint.GoldArm,head=(int)CastJoint.Head;
                Vector hand=joints[arm+2].Origin-joints[head].Origin;
                double h=angles[head],cs=Math.Cos(h),sn=Math.Sin(h);
                Vector goal=joints[head].Origin-joints[arm].Origin+new Vector(cs*hand.X-sn*hand.Y,sn*hand.X+cs*hand.Y);
                Vector upper=(Vector)joints[arm+1].Rest,lower=(Vector)joints[arm+2].Rest;
                double elbow=Math.Sign(Vector.CrossProduct(upper,lower))*Math.Acos(Math.Max(-1,Math.Min(1,
                    (goal.LengthSquared-upper.LengthSquared-lower.LengthSquared)/(2*upper.Length*lower.Length))));
                angles[arm]=Math.Atan2(goal.Y,goal.X)-Math.Atan2(lower.Length*Math.Sin(elbow),upper.Length+lower.Length*Math.Cos(elbow))-Math.Atan2(upper.Y,upper.X);
                angles[arm+1]=elbow-Vector.AngleBetween(upper,lower)*Rad;
                angles[arm+2]=h-angles[arm]-angles[arm+1];
            }
            internal void Solve(bool salute)
            {
                if(salute) SaluteHand();
                for(int i=0;i<joints.Length;i++)
                {
                    var bone=joints[i];bone.Angle=angles[i];bone.At=bone.Rest;
                    if(bone.Parent>=0)
                    {
                        var parent=joints[bone.Parent]; var r=bone.Rest;
                        bone.At=parent.At+new Vector(parent.Cos*r.X-parent.Sin*r.Y,parent.Sin*r.X+parent.Cos*r.Y);
                        bone.Angle+=parent.Angle;
                    }
                    bone.Cos=Math.Cos(bone.Angle);bone.Sin=Math.Sin(bone.Angle);
                }
            }
            internal Point Deform(Weight[] weights)
            {
                double x=0,y=0;
                foreach(var w in weights)
                {
                    var b=joints[w.Bone];var r=w.Offset;
                    x+=w.Value*(b.At.X+b.Cos*r.X-b.Sin*r.Y);
                    y+=w.Value*(b.At.Y+b.Sin*r.X+b.Cos*r.Y);
                }
                return new Point(x,y);
            }
        }
    }
}
