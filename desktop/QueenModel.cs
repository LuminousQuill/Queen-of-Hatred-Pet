using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        // Bind-space landmarks in the authored standing drawing. Hold crown and
        // sole height while bringing crown-to-chin length to the chant model.
        static Vector ModelOffset(Point p)
        {
            const double center=416,crown=40,neck=506,hip=891,shrink=.12;
            if(p.Y<=neck) return shrink*new Vector(center-p.X,crown-p.Y);
            double torso=Math.Max(0,(hip-p.Y)/(hip-neck));
            return shrink*new Vector((center-p.X)*(1-Smooth((p.Y-neck)/140)),(crown-neck)*torso);
        }

        void FitModel()
        {
            foreach(var bone in Bones) bone.BindShift=ModelOffset(bone.Origin);
            // The painted hand and both arm segments move together from the shoulder.
            foreach(var upper in new[]{Arm,FarArm})
                foreach(var part in boneIndex)
                    if(part.Key.StartsWith(upper+"/",StringComparison.Ordinal))
                        Bones[part.Value].BindShift=Joint(upper).BindShift;
            // Apply the fit to the bind mesh once. Costume and expression layers
            // reuse this mesh, so facial features and skirt overlays stay registered.
            foreach(var skin in Skins)
            {
                if(skin.Name=="arm_far" || skin.Name=="arm_near") continue;
                for(int i=0;i<skin.Vertices.Length;i++)
                {
                    Vector shift=ModelOffset(skin.Vertices[i]);
                    skin.Vertices[i]+=shift;
                    var weights=skin.Weights[i];
                    for(int j=0;j<weights.Length;j++)
                        weights[j].Offset+=shift-Bones[weights[j].Bone].BindShift;
                }
            }
        }

        Skin CreateBracelet(Skin arm,Point center,Size size,double degrees)
        {
            // Register to the narrow part of this arm drawing, then use the arm's own
            // mesh. The hand bone pivot in the standing drawing lies inside the palm.
            var m=Matrix.Identity;
            m.Translate(-30,-17);m.Scale(size.Width/60,size.Height/34);
            m.Rotate(degrees);m.Translate(center.X,center.Y);
            var placement=new MatrixTransform(m);
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen())
            {
                dc.PushTransform(placement);
                var border=new Pen(Brush("#553243"),2.6){LineJoin=PenLineJoin.Round};
                dc.DrawGeometry(Brush("#AC6230"),border,Geometry.Parse("M 6,13 Q 28,3 53,11 L 54,23 Q 30,34 6,24 Z"));
                string[] petals={
                    "M 13,23 Q 4,28 2,19 Q 1,12 6,9 Q 11,8 15,17 Z",
                    "M 22,25 Q 13,31 8,22 Q 2,12 8,6 Q 16,2 22,14 Z",
                    "M 34,26 Q 27,33 20,26 Q 12,17 16,7 Q 21,0 28,6 Q 33,11 34,26 Z",
                    "M 44,25 Q 39,32 32,27 Q 25,20 27,10 Q 29,2 35,3 Q 43,5 44,25 Z",
                    "M 51,24 Q 47,29 41,25 Q 37,18 40,11 Q 45,1 50,7 Q 54,13 51,24 Z",
                    "M 55,22 Q 52,26 48,24 Q 46,15 50,11 Q 55,7 57,13 Q 59,17 55,22 Z"};
                var gold=new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#FFF098"),
                    (Color)ColorConverter.ConvertFromString("#DA8F23"),new Point(.2,0),new Point(.65,1));
                var crease=new Pen(Brush("#814929"),1.85){LineJoin=PenLineJoin.Round};
                foreach(string path in petals) dc.DrawGeometry(gold,crease,Geometry.Parse(path));
                Paint(dc,"M 17,10 Q 18,4 22,5 Q 25,6 26,9 Q 20,7 17,12 Z M 29,9 Q 30,4 34,5 Q 37,6 38,9 Q 33,7 29,11 Z","#FFF6BC");
                dc.Pop();
            }
            var bmp=new RenderTargetBitmap(arm.Art.Width,arm.Art.Height,96,96,PixelFormats.Pbgra32);
            bmp.Render(visual);
            return CostumeLayer(arm,new Texture(bmp),"gold_bracelet",placement.TransformBounds(new Rect(0,0,60,34)));
        }
    }
}
