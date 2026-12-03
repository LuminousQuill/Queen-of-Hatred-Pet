using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    // Joints are marked on the original 904 x 472 drawing. UVs belong to the cropped layers.
    sealed class KneelingPose
    {
        internal readonly List<QueenRig.Skin> Layers=new List<QueenRig.Skin>();
        static readonly Point hip=new Point(239,294),neck=new Point(490,201);
        struct Arm
        {
            readonly Point shoulder,elbow,wrist;
            Matrix upper,lower;
            internal Arm(Point a,Point b,Point c)
            {shoulder=a;elbow=b;wrist=c;upper=lower=Matrix.Identity;}
            static Matrix Align(Point a,Point b,Point targetA,Point targetB)
            {
                var m=Matrix.Identity;
                m.RotateAt(Vector.AngleBetween(b-a,targetB-targetA),a.X,a.Y);
                m.Translate(targetA.X-a.X,targetA.Y-a.Y);return m;
            }
            internal void Solve(Matrix spine)
            {
                var a=spine.Transform(shoulder);var axis=wrist-a;
                double d=axis.Length,l1=(elbow-shoulder).Length,l2=(wrist-elbow).Length;
                axis.Normalize();
                double along=Math.Min(l1,(l1*l1-l2*l2+d*d)/(2*d));
                double height=Math.Sqrt(Math.Max(0,l1*l1-along*along));
                var normal=new Vector(-axis.Y,axis.X)*Math.Sign(Vector.CrossProduct(wrist-shoulder,elbow-shoulder));
                var b=a+axis*along+normal*height;
                upper=Align(shoulder,elbow,a,b);lower=Align(elbow,wrist,b,wrist);
            }
            internal Point At(Point p)
            {
                var bent=Blend(upper.Transform(p),lower.Transform(p),Ease((p.Y-elbow.Y+17)/34));
                return Blend(bent,p,Ease((p.Y-wrist.Y+12)/15));
            }
        }
        Arm pink=new Arm(new Point(431,230),new Point(416,304),new Point(464,419));
        Arm gold=new Arm(new Point(539,314),new Point(554,362),new Point(570,412));

        internal KneelingPose()
        {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("kneel-layers.txt"))
            using(var reader=new StreamReader(stream))
            {
                string line;
                while((line=reader.ReadLine())!=null)
                {
                    var row=line.Split(' ');string name=row[0];
                    var tex=new QueenRig.Texture("kneel-"+name+".png");
                    bool rigid=name=="head" || name=="legs";
                    int cols=rigid?1:(tex.Width+31)/32,rows=rigid?1:(tex.Height+30)/31,count=(cols+1)*(rows+1);
                    var skin=new QueenRig.Skin {Name=name,Art=tex,UV=new Point[count],Posed=new Point[count],Vertices=new Point[count]};
                    var triangles=new List<int>();int left=int.Parse(row[1]),top=int.Parse(row[2]);
                    for(int y=0;y<=rows;y++)
                    for(int x=0;x<=cols;x++){
                        int i=y*(cols+1)+x;
                        var uv=new Point(x*tex.Width/(double)cols,y*tex.Height/(double)rows);
                        skin.UV[i]=uv;skin.Vertices[i]=new Point(left+uv.X,top+uv.Y);
                        if(x==0 || y==0) continue;
                        int a=i-cols-2,b=a+1,c=i-1;
                        if(!rigid && !HasInk(tex,skin.UV[a],uv))continue;
                        triangles.AddRange(new[]{a,b,i,a,i,c});
                    }
                    skin.Triangles=triangles.ToArray();Layers.Add(skin);
                }
            }
        }
        static bool HasInk(QueenRig.Texture tex,Point a,Point b)
        {
            for(int y=Math.Max(0,(int)a.Y-1);y<Math.Min(tex.Height,(int)b.Y+2);y++)
            for(int x=Math.Max(0,(int)a.X-1);x<Math.Min(tex.Width,(int)b.X+2);x++)
                if((uint)tex.Pixels[y*tex.Width+x]>>24!=0)return true;
            return false;
        }
        static double Ease(double v){v=Math.Max(0,Math.Min(1,v));return v*v*(3-2*v);}
        static Point Blend(Point a,Point b,double weight){return a+(b-a)*weight;}
        internal void Pose(double t,double hitAge,int facing,double dpi)
        {
            double breath=Math.Sin(2.72*t)+.26*Math.Sin(5.44*t-.6);
            double shiver=Math.Pow(Math.Max(0,Math.Sin(t*2.1)),5)*Math.Sin(19*t);
            double flinch=hitAge>=0 && hitAge<.55?Math.Sin(hitAge*15)*Math.Exp(-7*hitAge):0;
            var spine=Matrix.Identity;
            spine.RotateAt(1.25*breath+.35*shiver-4.8*flinch,hip.X,hip.Y);
            spine.Translate(0,.65*breath);
            var head=Matrix.Identity;
            head.RotateAt(1.35*Math.Sin(2.72*t-.45)+.36*shiver-2.8*flinch,neck.X,neck.Y);
            head.Append(spine);
            pink.Solve(spine);gold.Solve(spine);
            double k=276.0/904;
            foreach(var skin in Layers)
            for(int i=0;i<skin.Vertices.Length;i++){
                var rest=skin.Vertices[i];Point p=rest;
                switch(skin.Name){
                    case "head": p=head.Transform(rest);break;
                    case "bodice": p=Blend(rest,spine.Transform(rest),1-Ease((rest.Y-247)/143));break;
                    case "pink-arm": p=pink.At(rest);break;
                    case "gold-arm": p=gold.At(rest);break;
                    case "hair":
                        // The dark locks directly beneath the chin travel with the head.
                        // Only the free lengths settle against the floor; the hair over the back follows the torso.
                        double fall=Ease((rest.Y-322)/123);
                        var root=Blend(spine.Transform(rest),head.Transform(rest),Ease((rest.X-337)/188));
                        p=Blend(root,rest,.88*fall);
                        p.X+=fall*(2.1*Math.Sin(2.72*t-.82)+2.6*flinch);
                        break;
                }
                skin.Posed[i]=new Point((185+facing*(p.X-452)*k)*dpi,(334+(p.Y-472)*k)*dpi);
            }
        }
    }
}