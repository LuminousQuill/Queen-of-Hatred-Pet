using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    // Bind positions are pixels of the approved 1134 x 702 side-lying drawing.
    sealed class SideSleepPose
    {
        internal readonly List<QueenRig.Skin> Layers=new List<QueenRig.Skin>();
        static readonly Point hip=new Point(765,424),cheek=new Point(310,481),brooch=new Point(490,417);
        static readonly Rect mouthInk=new Rect(391,408,29,25);
        static readonly Point lipCenter=new Point(405.5,420.5);
        readonly Limb support=new Limb(475,421,432,534,311,521);
        readonly Limb loose=new Limb(593,335,658,392,587,464);
        readonly Limb farLeg=new Limb(788,412,728,624,990,628);
        readonly Limb nearLeg=new Limb(861,349,782,548,1029,552);

        internal SideSleepPose()
        {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("sleep-layers.txt"))
            using(var reader=new StreamReader(stream)){
                string line;
                while((line=reader.ReadLine())!=null){
                    string[] row=line.Split(' ');string name=row[0];
                    var offset=new Vector(int.Parse(row[1]),int.Parse(row[2]));
                    var skin=name=="head"?FaceMesh(offset):QueenRig.Skin.Grid("sleep-"+name+".png",20,15);
                    skin.Name=name;skin.Vertices=new Point[skin.UV.Length];
                    for(int i=0;i<skin.UV.Length;i++) skin.Vertices[i]=skin.UV[i]+offset;
                    Layers.Add(skin);
                }
            }
        }
        // The inner quad carries the original painted mouth. The surrounding ring pins the cheek in place.
        static QueenRig.Skin FaceMesh(Vector offset)
        {
            var skin=QueenRig.Skin.Grid("sleep-head.png",5,5);
            double left=mouthInk.Left-offset.X,right=mouthInk.Right-offset.X;
            double top=mouthInk.Top-offset.Y,bottom=mouthInk.Bottom-offset.Y;
            double[] xs={0,left-9,left,right,right+9,skin.Art.Width};
            double[] ys={0,top-8,top,bottom,bottom+7,skin.Art.Height};
            for(int y=0;y<ys.Length;y++)for(int x=0;x<xs.Length;x++)
                skin.UV[y*xs.Length+x]=new Point(xs[x],ys[y]);
            return skin;
        }
        static double Ease(double u){u=Math.Max(0,Math.Min(1,u));return u*u*(3-2*u);}
        static Point Blend(Point a,Point b,double t){return a+(b-a)*t;}
        static Matrix Joint(Point at,double angle,Matrix parent)
        {
            var local=Matrix.Identity;local.RotateAt(angle,at.X,at.Y);local.Append(parent);return local;
        }

        sealed class Limb
        {
            readonly Point root,hinge,end;
            readonly Vector acrossHinge,alongEnd;
            Matrix upper,lower,tip;
            internal Limb(double x,double y,double hx,double hy,double ex,double ey)
            {
                root=new Point(x,y);hinge=new Point(hx,hy);end=new Point(ex,ey);
                Vector a=hinge-root,b=end-hinge;a.Normalize();b.Normalize();
                var tangent=a+b;tangent.Normalize();acrossHinge=tangent;alongEnd=b;
            }
            internal void Bend(Matrix parent,double rootAngle,double hingeAngle,double tipAngle)
            {
                upper=Joint(root,rootAngle,parent);lower=Joint(hinge,hingeAngle,upper);tip=Joint(end,tipAngle,lower);
            }
            static Matrix Aim(Point a,Point b,Point toA,Point toB)
            {
                var m=Matrix.Identity;m.RotateAt(Vector.AngleBetween(b-a,toB-toA),a.X,a.Y);
                m.Translate(toA.X-a.X,toA.Y-a.Y);return m;
            }
            internal void PlantHand(Matrix chest,Vector drift,double palmAngle)
            {
                Point a=chest.Transform(root),c=end+drift;
                Vector axis=c-a;double d=axis.Length;axis.Normalize();
                double upperLength=(hinge-root).Length,lowerLength=(end-hinge).Length;
                double along=(upperLength*upperLength-lowerLength*lowerLength+d*d)/(2*d);
                double height=Math.Sqrt(Math.Max(0,upperLength*upperLength-along*along));
                Vector normal=new Vector(-axis.Y,axis.X)*Math.Sign(Vector.CrossProduct(end-root,hinge-root));
                Point b=a+axis*along+normal*height;
                upper=Aim(root,hinge,a,b);lower=Aim(hinge,end,b,c);
                tip=Joint(end,palmAngle,Matrix.Identity);tip.Translate(drift.X,drift.Y);
            }
            internal Point At(Point p)
            {
                double bend=Ease(.5+Vector.Multiply(p-hinge,acrossHinge)/48);
                double hand=Ease(.5+Vector.Multiply(p-end,alongEnd)/30);
                return Blend(Blend(upper.Transform(p),lower.Transform(p),bend),tip.Transform(p),hand);
            }
        }

        // A shorter intake and longer release. Secondary bones sample the same breath with a delay.
        static double Breath(double phase){return Math.Sin(phase)+.12*Math.Sin(2*phase-.40);}
        internal void Pose(double t,double air,int facing,double pixelScale)
        {
            double phase=t*1.85-1.18,wave=Breath(phase),lag=Breath(phase-.24),tips=Breath(phase-.48);
            double ends=Breath(phase-.84),mouthScale=1+.29*Breath(phase-.32);
            double sway=air*Math.Sin(t*1.55+.33);
            // One small compression under the upper body's weight as it comes to rest.
            double contact=Math.Max(0,t)/.22,settle=contact*contact*Math.Exp(2-2*contact);
            var chest=Joint(hip,.76*wave-.28*settle,Matrix.Identity);
            chest.Translate(-.30*wave,-1.8*wave+1.0*settle);
            var head=Joint(cheek,.13*lag-.13*settle+.55*sway,Matrix.Identity);
            head.Translate(.8*sway,air*1.5*lag);
            var waist=Joint(hip,.09*lag,Matrix.Identity);
            var hem=Joint(new Point(759,368),.70*tips+1.4*sway-.38*settle,waist);
            var feathers=Joint(new Point(575,344),.84*lag+.8*sway,chest);
            // The brooch sits at the throat. Let the chest lift the trailing ribbon without pushing the knot over the mouth.
            var knot=Joint(brooch,.16*lag,Matrix.Identity);
            var throat=Blend(head.Transform(brooch),chest.Transform(brooch),.30)-brooch;
            knot.Translate(throat.X,throat.Y);
            var ribbon=Joint(brooch,-1.15*tips+.95*sway,knot);
            var hairBack=Joint(new Point(695,223),1.30*lag+1.2*sway,waist);
            var hairEnds=Joint(new Point(886,272),1.70*ends-1.4*sway,hairBack);
            var floorCurl=Joint(new Point(260,528),1.05*lag+1.7*sway-.45*settle,head);
            var floorEnds=Joint(new Point(321,600),.95*ends+.95*sway,floorCurl);
            floorEnds.Translate(-4.3*ends,0);
            var sideCurl=Joint(new Point(80,311),1.50*lag+sway,head);
            var sideEnds=Joint(new Point(119,465),1.35*tips+.65*sway,sideCurl);
            support.PlantHand(chest,new Vector(1.4*sway,air*2.0*lag),air*.85*lag);
            loose.Bend(chest,-.48*lag+1.4*sway,.84*tips-2.0*sway,-1.10*ends+1.1*air);
            farLeg.Bend(Matrix.Identity,-1.1*air+.4*sway,2.4*air-.6*sway,-1.4*air);
            nearLeg.Bend(Matrix.Identity,1.4*air+.55*sway,-3.3*air+.7*sway,1.9*air);

            double span=239-68*air,tilt=-.39*air;
            var world=Matrix.Identity;world.Translate(-567,-702);world.Scale(span/1134,span/1134);
            world.Rotate(tilt*180/Math.PI);world.Scale(-facing,1);world.Translate(206,333-199*air);
            world.Scale(pixelScale,pixelScale);

            foreach(var skin in Layers){
                for(int i=0;i<skin.Posed.Length;i++){
                    Point p=skin.Vertices[i],posed;
                    switch(skin.Name){
                        case "head":
                            posed=head.Transform(mouthInk.Contains(p)?lipCenter+(p-lipCenter)*mouthScale:p);break;
                        case "support-arm": posed=support.At(p);break;
                        case "loose-arm": posed=loose.At(p);break;
                        case "near-leg": posed=nearLeg.At(p);break;
                        case "far-leg": posed=farLeg.At(p);break;
                        case "bodice":
                            posed=Blend(chest.Transform(p),waist.Transform(p),Ease((p.X-550)/210));
                            posed=Blend(posed,support.At(p),Ease((474-p.X)/70)*Ease((p.Y-437)/53));break;
                        case "epaulet": posed=Blend(chest.Transform(p),feathers.Transform(p),Ease((351-p.Y)/97));break;
                        case "bow": posed=Blend(knot.Transform(p),ribbon.Transform(p),Ease(((p-brooch).Length-26)/69));break;
                        case "skirt": posed=Blend(waist.Transform(p),hem.Transform(p),Ease((p.Y-317)/208));break;
                        case "side-lock":
                            posed=Blend(head.Transform(p),sideCurl.Transform(p),Ease((p.Y-224)/205));
                            posed=Blend(posed,sideEnds.Transform(p),Ease((p.Y-425)/130));break;
                        case "back-hair":
                            posed=Blend(head.Transform(p),hairBack.Transform(p),Ease((p.X-480)/259));
                            posed=Blend(posed,hairEnds.Transform(p),Ease((p.X-775)/218));break;
                        case "pooled-hair":
                            posed=Blend(head.Transform(p),floorCurl.Transform(p),Ease((p.Y-459)/153));
                            posed=Blend(posed,floorEnds.Transform(p),Ease((p.Y-562)/111)*Ease((p.X-224)/120));
                            // The ends fan out on contact; keep their floor-facing edge at rest height.
                            posed.Y+=(p.Y-posed.Y)*(1-air)*Ease((p.Y-592)/86);
                            break;
                        default:throw new InvalidDataException("Unknown sleep layer: "+skin.Name);
                    }
                    skin.Posed[i]=world.Transform(posed);
                }
            }
        }
    }
}
