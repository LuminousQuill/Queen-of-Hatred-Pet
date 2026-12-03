using System;
using System.Collections.Generic;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        sealed partial class CastSkeleton
        {
            // Back to front. Origins register the cropped paintings to the charge drawing.
            List<Skin> BindChargeLayers()
            {
                return new List<Skin>{
                    ChargeLayer("hair",0,128,CastJoint.Hair),
                    ChargeLayer("leg-front",462,882,CastJoint.FrontHip),
                    ChargeLayer("leg-back",135,895,CastJoint.BackHip),
                    ChargeLayer("skirt",188,771,CastJoint.Skirt),
                    ChargeLayer("arm-pink",589,553,CastJoint.PinkArm),
                    ChargeLayer("hand-pink",828,553,CastJoint.PinkWrist),
                    ChargeLayer("feathers-pink",617,617,CastJoint.Spine),
                    ChargeLayer("bodice",344,570,CastJoint.Spine),
                    ChargeLayer("head",125,125,CastJoint.Head),
                    ChargeLayer("arm-gold",436,641,CastJoint.GoldArm),
                    ChargeLayer("hand-gold",628,641,CastJoint.GoldWrist),
                    ChargeLayer("feathers-gold",326,544,CastJoint.Spine)
                };
            }

            Skin ChargeLayer(string part,int x,int y,CastJoint joint)
            {
                return MeshLayer("charge-"+part,x,y,joint,24,ChargeWeights);
            }

            Skin MeshLayer(string part,int x,int y,CastJoint joint,int step,Func<CastJoint,Point,Weight[]> bind,bool sharedMesh=false)
            {
                var art=new Texture(part+".png");
                bool flexible=sharedMesh || joint==CastJoint.Hair || joint==CastJoint.BackHip || joint==CastJoint.FrontHip
                    || joint==CastJoint.GoldArm || joint==CastJoint.PinkArm || joint==CastJoint.Skirt;
                int cols=flexible?(art.Width+step-1)/step:1, rows=flexible?(art.Height+step-1)/step:1;
                int count=(cols+1)*(rows+1);
                var skin=new Skin{Name=part,Art=art,UV=new Point[count],Posed=new Point[count],Weights=new Weight[count][]};
                var triangles=new List<int>();
                for(int row=0;row<=rows;row++) for(int col=0;col<=cols;col++)
                {
                    int i=row*(cols+1)+col;
                    var uv=new Point((double)col*art.Width/cols,(double)row*art.Height/rows);
                    skin.UV[i]=uv;
                    skin.Weights[i]=bind(joint,new Point(x+uv.X,y+uv.Y));
                    if(row==0 || col==0) continue;
                    int a=i-cols-2,b=a+1,c=i-1;
                    if(!flexible || HasInk(art,skin.UV[a],skin.UV[b],skin.UV[c],uv))
                        triangles.AddRange(new[]{a,b,c,b,i,c});
                }
                skin.Triangles=triangles.ToArray();
                return skin;
            }

            Weight ChargeWeight(CastJoint joint,Point p,double value)
            {
                return new Weight{Bone=(int)joint,Value=value,Offset=p-joints[(int)joint].Origin};
            }

            Weight[] ChargeBlend(Point p,CastJoint first,CastJoint second,double u)
            {
                double t=Smooth(u);
                if(t<=0 || t>=1) return new[]{ChargeWeight(t<=0?first:second,p,1)};
                return new[]{ChargeWeight(first,p,1-t),ChargeWeight(second,p,t)};
            }

            Weight[] ChargeWeights(CastJoint joint,Point p)
            {
                if(joint==CastJoint.GoldArm || joint==CastJoint.PinkArm)
                {
                    var elbow=joint+1;
                    return ChargeBlend(p,joint,elbow,(p.X-joints[(int)elbow].Origin.X+37)/74);
                }
                if(joint==CastJoint.BackHip || joint==CastJoint.FrontHip)
                {
                    var knee=joint+1;var ankle=joint+2;
                    if(p.Y<joints[(int)ankle].Origin.Y-55)
                        return ChargeBlend(p,joint,knee,(p.Y-joints[(int)knee].Origin.Y+55)/110);
                    return ChargeBlend(p,knee,ankle,(p.Y-joints[(int)ankle].Origin.Y+55)/83);
                }
                if(joint==CastJoint.Hair)
                {
                    double along=520-p.X+.40*(p.Y-480);
                    return along<180?ChargeBlend(p,CastJoint.Head,joint,along/165):
                        ChargeBlend(p,joint,CastJoint.HairTip,(along-180)/235);
                }
                if(joint==CastJoint.Skirt) return ChargeBlend(p,CastJoint.Pelvis,joint,(p.Y-785)/124);
                return new[]{ChargeWeight(joint,p,1)};
            }
        }
    }
}
