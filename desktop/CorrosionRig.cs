using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace MagicGirlLove
{
    // Rest joints are drawn on a 440-unit-wide copy of each transparent key pose.
    // Each vertex blends nearby bone segments. Children inherit their parent's rotation.
    sealed class CorrosionRig
    {
        sealed class Bone
        {
            internal int Parent;
            internal Point Joint,End;
            internal double Swing,Phase,Recoil;
            internal Matrix Pose;
            internal Bone(int parent,double x,double y,double endX,double endY,double swing=0,double phase=0,double recoil=0)
            { Parent=parent;Joint=new Point(x,y);End=new Point(endX,endY);Swing=swing;Phase=phase;Recoil=recoil; }
            internal double DistanceSquared(Point p)
            {
                Vector axis=End-Joint;
                double f=Math.Max(0,Math.Min(1,Vector.Multiply(p-Joint,axis)/axis.LengthSquared));
                return (p-(Joint+axis*f)).LengthSquared;
            }
        }
        readonly Bone[] bones;
        readonly Arm nearArm,farArm;
        internal readonly QueenRig.Skin[] Layers;
        readonly Point[] rest;
        readonly double[,] weights;
        internal readonly QueenRig.Skin Skin;
        internal Point Muzzle,Sole;
        readonly QueenRig.Skin jaw;
        readonly QueenRig.Skin wing;
        readonly Point[] wingRest;
        readonly double[] featherWeights;
        const int bodyColumns=38,soleColumn=14,wingSocket=8*(bodyColumns+1)+13;
        const double bodySize=369.0/440,normalCentre=206;
        internal static double RestSoleX(int facing)
        {
            return normalCentre-facing*(440.0*soleColumn/bodyColumns-220)*bodySize;
        }
        internal CorrosionRig()
        {
            Skin=QueenRig.Skin.Grid("corrosion-serpent-body.png",bodyColumns,24);
            double unitsPerPixel=440.0/Skin.Art.Width;
            var shoulder=(Point)((Vector)Skin.UV[wingSocket]*unitsPerPixel);
            bones=new[]{
                new Bone(-1,147,232,188,235),                 // belly, planted
                new Bone(0,143,229,164,133,1.9,0,5),
                new Bone(1,164,133,150,76,2.4,.5,6),
                new Bone(2,150,76,82,60,-3.0,.8,-5),
                new Bone(3,82,60,14,100,3.2,1.5,-6),        // skull
                new Bone(3,104,74,105,138,5.1,2.4,9),       // dangling claws
                new Bone(2,shoulder.X,shoulder.Y,245,52,-4.0,.3,-8),
                new Bone(6,245,52,404,73,5.2,1.4,11),       // primaries lag the root
                new Bone(0,171,240,217,223,2.5,1,-4),
                new Bone(8,217,223,260,190,3.4,1.8,5),
                new Bone(9,260,190,312,183,4.8,2.6,7)
            };
            rest=new Point[Skin.UV.Length];weights=new double[rest.Length,bones.Length];
            for(int i=0;i<rest.Length;i++){
                rest[i]=(Point)((Vector)Skin.UV[i]*unitsPerPixel);
                // The lower curl runs diagonally away from the neck. Start the tail blend
                // across that bend, past the mesh cells supporting the heart-shaped neck fins.
                double tailBlend=Math.Max(0,Math.Min(1,(rest[i].X+rest[i].Y-402)/24));
                double total=0;
                for(int j=0;j<bones.Length;j++){
                    if(j==6 || j==7) continue;
                    double w=1/Math.Pow(1+bones[j].DistanceSquared(rest[i])/230,3.4);
                    if(j>=8) w*=tailBlend;
                    weights[i,j]=w;total+=w;
                }
                for(int j=0;j<bones.Length;j++) weights[i,j]/=total;
            }
            farArm=new Arm(false);nearArm=new Arm(true);
            jaw=QueenRig.Skin.Grid("corrosion-serpent-jaw.png",bodyColumns,24);
            var triangles=new List<int>();
            var mouthArea=new Rect(45,150,151,174);
            for(int i=0;i<jaw.Triangles.Length;i+=3){
                int a=jaw.Triangles[i],b=jaw.Triangles[i+1],c=jaw.Triangles[i+2];
                if(mouthArea.Contains(jaw.UV[a]) || mouthArea.Contains(jaw.UV[b]) || mouthArea.Contains(jaw.UV[c])){
                    triangles.Add(a);triangles.Add(b);triangles.Add(c);
                }
            }
            jaw.Triangles=triangles.ToArray();
            wing=QueenRig.Skin.Grid("corrosion-serpent-wing.png",27,15);
            wingRest=new Point[wing.UV.Length];featherWeights=new double[wingRest.Length];
            for(int i=0;i<wingRest.Length;i++){
                // The wing crop starts at x=296 on the full-size body drawing.
                Point p=(Point)(((Vector)wing.UV[i]+new Vector(296,0))*unitsPerPixel);
                wingRest[i]=p;
                double u=Math.Max(0,Math.Min(1,(p.X-bones[7].Joint.X+38)/76));
                featherWeights[i]=u*u*(3-2*u);
            }
            Layers=new[]{farArm.Skin,jaw,Skin,wing,nearArm.Skin};
        }

        // Separate shoulder, elbow and wrist chains on each side of the skull.
        // The far arm includes the segment normally hidden behind the neck.
        sealed class Arm
        {
            internal readonly QueenRig.Skin Skin;
            readonly Bone[] chain;
            readonly Point[] rest;
            readonly double[,] weights;
            readonly bool near;
            internal Arm(bool nearSide)
            {
                near=nearSide;
                Skin=QueenRig.Skin.Grid(near?"corrosion-serpent-near-arm.png":"corrosion-serpent-far-arm.png",24,29);
                chain=near?new[]{new Bone(-1,113,166,192,108),new Bone(0,192,108,247,225),new Bone(1,247,225,263,308)}:
                    new[]{new Bone(-1,100,149,158,86),new Bone(0,158,86,216,207),new Bone(1,216,207,203,290)};
                rest=new Point[Skin.UV.Length];weights=new double[rest.Length,3];
                for(int i=0;i<rest.Length;i++){
                    var p=Skin.UV[i]+new Vector(80,65);rest[i]=p;
                    double sum=0;
                    for(int j=0;j<3;j++){
                        double w=1/Math.Pow(1+chain[j].DistanceSquared(p)/130,3);
                        weights[i,j]=w;sum+=w;
                    }
                    for(int j=0;j<3;j++)weights[i,j]/=sum;
                }
            }
            internal void Pose(double t,double fold,double raise,double sway,double paw,double hit,Matrix parent,Matrix screen)
            {
                for(int j=0;j<3;j++){
                    var bone=chain[j];var m=Matrix.Identity;
                    double bend=j==0?(near?34:16):j==1?(near?-52:-76):(near?42:65);
                    double wave=Math.Sin(t*1.65-j*.62+(near?0:1.4));
                    double reach=j==0?(near?10:-4):j==1?(near?-135:-119):(near?32:45);
                    Point pivot=j==1?(near?new Point(186,120):new Point(157,96)):bone.Joint;
                    // Shoulder leads the sweep; the wrist trails and counter-rotates the claws.
                    double arc=Math.Sin(t*3.55+(near?0:-.92)-j*.56);
                    double swing=(j==0?7.6:j==1?5.5:-8.0)*sway*arc;
                    m.RotateAt(reach*raise+swing,pivot.X,pivot.Y);
                    double reachForward=(j==0?-8:j==1?59:-18)*paw;
                    m.RotateAt(bend*fold+reachForward+wave*(1.7+j)+hit*(3+j),bone.Joint.X,bone.Joint.Y);
                    if(j>0)m.Append(chain[j-1].Pose);
                    else{m.Scale(440.0/904,440.0/904);m.Append(parent);}
                    bone.Pose=m;
                }
                for(int i=0;i<rest.Length;i++){
                    Vector point=new Vector();
                    for(int j=0;j<3;j++)point+=(Vector)chain[j].Pose.Transform(rest[i])*weights[i,j];
                    Skin.Posed[i]=screen.Transform((Point)point);
                }
            }
        }
        static double Kick(double age)
        {
            if(age<=0 || age>=.58) return 0;
            if(age<.061) { double u=1-age/.061;return 1-u*u*u; }
            double t=age-.061;
            return Math.Cos(t*15.8)*Math.Exp(-6.6*t)*Math.Min(1,(.58-age)/.13);
        }
        internal void Pose(double t,double hitAge,Point contact,int facing,double pixelScale)
        { PoseCoiled(t,hitAge,contact,facing,pixelScale,0); }

        static readonly double[] coilBend={0,9,-19,-42,-43,-8,32,32,-13,-19,-30};
        internal void PoseCoiled(double t,double hitAge,Point contact,int facing,double pixelScale,double fold)
        { PosePet(t,hitAge,contact,facing,pixelScale,null,0,fold); }

        internal void OffsetX(double offset,double pixelScale)
        {
            if(offset==0) return;
            var translation=Matrix.Identity;
            translation.Translate(offset*pixelScale,0);
            foreach(var layer in Layers) translation.Transform(layer.Posed);
            Muzzle.X+=offset;Sole.X+=offset;
        }

        readonly double[] petAngles=new double[11];
        internal void PosePet(double t,double hitAge,Point contact,double facing,double pixelScale,SerpentPetMotion motion,double weight,double fold)
        {
            const double size=bodySize,centre=normalCentre;
            double direction=-(Math.Abs(facing)<.0125?(facing<0?-.0125:.0125):facing);
            double bottom=440.0*Skin.Art.Height/Skin.Art.Width;
            double compress=0,tuck=0,lift=0,jawAngle=0,raise=0,sway=0,armRecoil=0,farPaw=0,nearPaw=0;
            if(motion!=null){
                double crawl=motion.Crawl,walk=t*4.3,wing=t*4.1;
                fold+=(1-fold)*weight*motion.Coil;
                double flap=motion.Air*(.54+.46*motion.Flight)*(1-.75*motion.Held);
                double held=motion.Held,lean=motion.Lean*Math.Sign(direction);
                double neck=motion.Bite,look=motion.Look,pressure=motion.Tucked;
                petAngles[1]=3.5*crawl*Math.Sin(walk)-6.3*neck-3.4*look-2.5*lean+3.8*pressure;
                petAngles[2]=-5*crawl*Math.Sin(walk-.63)-5*neck-3.2*look-3*motion.Flight+3*lean-6*pressure;
                petAngles[3]=3*crawl*Math.Sin(walk-.92)+5.6*neck+8.2*look-3*held-5*pressure;
                petAngles[4]=4.2*neck+5.2*look+1.6*crawl*Math.Sin(walk-1.2);
                petAngles[2]+=5*motion.Raise;petAngles[4]-=4*motion.Raise;
                petAngles[3]+=5*motion.Yawn;petAngles[4]+=11*motion.Yawn;
                petAngles[1]-=14*motion.Thrust;petAngles[2]+=9*motion.Thrust;
                petAngles[3]+=8*motion.Thrust;petAngles[4]+=1*motion.Thrust;
                petAngles[1]+=5.6*motion.RayRecoil;
                petAngles[2]+=3.2*motion.RayRecoil;
                petAngles[3]-=2.6*motion.RayRecoil;
                petAngles[6]=11*flap*Math.Sin(wing)+6*held+6*pressure+2.5*motion.Land+motion.WingRoot;
                petAngles[7]=8*flap*Math.Sin(wing-.80)+5*held+5.3*pressure+motion.WingTip;
                petAngles[8]=4.4*crawl*Math.Sin(walk-.8)+4.2*held-6.5*motion.TailBase;
                petAngles[9]=6.0*crawl*Math.Sin(walk-1.45)+4.4*held-4*lean-10.5*motion.TailMiddle;
                petAngles[10]=7.2*crawl*Math.Sin(walk-2.1)+4.1*held-5*lean-16*motion.TailEnd;
                compress=weight*(.030*crawl*Math.Sin(walk)+.075*motion.Land);
                tuck=weight*(.14*held+.24*pressure+.12*neck);
                lift=weight*(motion.Lift+motion.LeapHeight+motion.Air*(4+2.5*Math.Sin(wing-.5)));
                jawAngle=weight*motion.Jaw;
                raise=weight*motion.Raise;
                sway=weight*motion.ArmSway;armRecoil=weight*motion.RayRecoil;
                farPaw=weight*motion.FarPaw;nearPaw=weight*motion.NearPaw;
            }
            var at=new Point(220+(contact.X-centre)/(size*direction),bottom+(contact.Y-334)/size);
            double push=at.X<165?1:-1;
            for(int j=0;j<bones.Length;j++)
            {
                var b=bones[j];var m=Matrix.Identity;
                double dist=Math.Sqrt(b.DistanceSquared(at));
                double delay=Math.Min(.112,.00038*dist)+.018*(j==7 || j==10?1:0);
                double impact=Kick(hitAge-delay)*(.52+.66*Math.Exp(-dist/100))*push;
                m.RotateAt(b.Swing*Math.Sin(t*1.60-b.Phase)*(1-.62*fold)+impact*b.Recoil+coilBend[j]*fold+petAngles[j]*weight,b.Joint.X,b.Joint.Y);
                if(j==0) m.ScaleAt(1+compress,1-compress,147,bottom);
                if(b.Parent>=0) m.Append(bones[b.Parent].Pose);
                b.Pose=m;
            }
            double stagger=Kick(hitAge)*push;
            var screen=new Matrix(size*direction*pixelScale,0,0,size*pixelScale,
                (centre-220*size*direction+direction*6*stagger)*pixelScale,(334-lift-bottom*size-2*Math.Abs(stagger))*pixelScale);
            farArm.Pose(t,fold*fold+tuck*.76,Math.Max(0,(raise-.12)/.88),sway*.86,farPaw,stagger+armRecoil*.80,bones[4].Pose,screen);
            nearArm.Pose(t,fold+tuck,raise,sway,nearPaw,stagger+armRecoil,bones[4].Pose,screen);
            var hinge=Matrix.Identity;hinge.RotateAt(jawAngle,154*440.0/904,203*440.0/904);
            for(int i=0;i<rest.Length;i++)
            {
                double x=0,y=0;
                for(int j=0;j<bones.Length;j++) {
                    double w=weights[i,j];if(w==0)continue;
                    var p=bones[j].Pose.Transform(rest[i]);
                    x+=w*p.X;y+=w*p.Y;
                }
                double height=Math.Max(0,Math.Min(1,(bottom-rest[i].Y)/140));
                Skin.Posed[i]=new Point((centre+direction*((x-220)*size+6*stagger*height))*pixelScale,
                    (334-lift+(y-bottom)*size-2*Math.Abs(stagger)*height)*pixelScale);
            }
            // Painted upper fang and belly contact, in local DIPs of the pet window.
            Muzzle=(Point)((Vector)Skin.Posed[9*(bodyColumns+1)+1]/pixelScale);
            Sole=(Point)((Vector)Skin.Posed[24*(bodyColumns+1)+soleColumn]/pixelScale);
            foreach(int i in jaw.Triangles){
                Vector swing=bones[4].Pose.Transform(hinge.Transform(rest[i])-rest[i]);
                jaw.Posed[i]=Skin.Posed[i]+new Vector(swing.X*direction,swing.Y)*(size*pixelScale);
            }
            // Pin the feather rosette to the painted shoulder. Only the two wing bones bend its mesh.
            Point mount=bones[6].Pose.Transform(rest[wingSocket]);
            for(int i=0;i<wingRest.Length;i++){
                Point root=bones[6].Pose.Transform(wingRest[i]),tip=bones[7].Pose.Transform(wingRest[i]);
                Point feather=root+(tip-root)*featherWeights[i];
                wing.Posed[i]=Skin.Posed[wingSocket]+screen.Transform(feather-mount);
            }
        }
    }
}
