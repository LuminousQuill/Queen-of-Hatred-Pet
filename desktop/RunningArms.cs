using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        List<Skin> walkingLayers,pursuitLayers,tuckedLayers,openLayers;
        static readonly Point RunElbow=new Point(33,88), RunWrist=new Point(139,68);
        static Point RunShoulder(bool near) { return new Point(30,near?4:-48); }

        List<Skin> StrideLayers()
        {
            if(walkingLayers==null)
            {
                walkingLayers=new List<Skin>(Skins);
                var body=walkingLayers.Find(s=>s.Name=="body");
                var nearArm=walkingLayers.Find(s=>s.Name=="arm_near"); walkingLayers.Remove(nearArm);
                var shoulders=CostumeLayer(body,CostumeFront(),"shoulders",new Rect(143,459,490,180));
                walkingLayers.Insert(walkingLayers.FindIndex(s=>s.Name=="dress"),nearArm);
                walkingLayers.Insert(walkingLayers.FindIndex(s=>s.Name=="arm_far")+1,shoulders);
            }
            if(Clip=="Walk" && !LowRestPose) return walkingLayers;
            if(pursuitLayers==null)
            {
                pursuitLayers=new List<Skin>(walkingLayers);
                pursuitLayers[pursuitLayers.FindIndex(s=>s.Name=="arm_near")]=LoweredArm();
            }
            if(!IsRunStudy) return pursuitLayers;
            bool open=Clip=="RunStudyC";
            var layers=open?openLayers:tuckedLayers;
            if(layers!=null) return layers;
            layers=new List<Skin>(pursuitLayers);
            int far=layers.FindIndex(s=>s.Name=="arm_far");
            layers[far]=RunningSleeve(false,false);
            layers[layers.FindIndex(s=>s.Name=="gold_bracelet")]=
                CreateBracelet(layers[far],new Point(134,125),new Size(48,25),-101);
            layers[layers.FindIndex(s=>s.Name=="arm_near")]=RunningSleeve(true,open);
            if(open) openLayers=layers; else tuckedLayers=layers;
            return layers;
        }
        static Skin CostumeLayer(Skin body,Texture art,string name,Rect patch)
        {
            var tris=new List<int>();
            for(int i=0;i<body.Triangles.Length;i+=3)
            {
                int a=body.Triangles[i],b=body.Triangles[i+1],c=body.Triangles[i+2];
                var bounds=new Rect(body.UV[a],body.UV[b]);bounds.Union(body.UV[c]);
                if(bounds.IntersectsWith(patch)) { tris.Add(a);tris.Add(b);tris.Add(c); }
            }
            return new Skin {Name=name,Art=art,Vertices=body.Vertices,UV=body.UV,
                Weights=body.Weights,Posed=new Point[body.Posed.Length],Triangles=tris.ToArray()};
        }

        Skin LoweredArm()
        {
            // The original cel has a right-angle inside elbow. Bind a continuous
            // open elbow for the chase; retain the painted sleeve, cuff and hand.
            var rest=new RotateTransform(68,RunElbow.X,RunElbow.Y);
            var visual=new DrawingVisual();
            var original=LoadImage("arm_near.png");
            var rect=new Rect(0,0,original.PixelWidth,original.PixelHeight);
            using(var dc=visual.RenderOpen())
            {
                Paint(dc,"M 4,44 L 50,43 C 58,55 60,73 69,93 Q 83,126 109,163 L 62,181 Q 22,128 5,84 Q 0,72 2,59 Z","#FAE1E3");
                Paint(dc,"M 4,65 Q 6,84 15,100 Q 35,141 67,177 L 62,181 Q 22,128 5,84 Q 2,76 4,65 Z","#DEBAC5");
                dc.DrawGeometry(null,new Pen(Brush("#452834"),2.4),Geometry.Parse("M 2,61 Q 1,73 5,84 Q 22,128 62,181"));
                dc.DrawGeometry(null,new Pen(Brush("#38222D"),2.6),Geometry.Parse("M 50,43 C 58,55 60,73 69,93 Q 83,126 109,163"));
                dc.PushClip(Geometry.Parse("M 0,0 L 76,0 76,36 0,92 Z"));
                dc.DrawImage(original,rect);dc.Pop();
                dc.PushTransform(rest);
                dc.PushClip(Geometry.Parse("M 122,0 L 285,0 285,118 115,118 115,94 Q 122,92 128,90 C 120,83 112,66 119,50 Z"));
                dc.DrawImage(original,rect);dc.Pop();
                dc.Pop();
            }
            var bitmap=new RenderTargetBitmap(184,334,96,96,PixelFormats.Pbgra32);
            bitmap.Render(visual);
            int sh=boneIndex[Arm],el=boneIndex[Elbow],wr=boneIndex[Elbow+"/HandNear"];
            var shoulder=RunShoulder(true);var wrist=rest.Transform(RunWrist);
            var upper=RunElbow-shoulder;var lower=wrist-RunElbow;
            upper.Normalize();lower.Normalize();var through=upper+lower;through.Normalize();
            var inverse=rest.Inverse;
            const int cols=17,rows=31;
            var skin=new Skin {Name="arm_near",Art=new Texture(bitmap),Vertices=new Point[cols*rows],
                UV=new Point[cols*rows],Posed=new Point[cols*rows],Weights=new Weight[cols*rows][]};
            var tris=new List<int>();
            for(int y=0;y<rows;y++) for(int x=0;x<cols;x++)
            {
                int i=y*cols+x;
                var p=new Point(x*bitmap.PixelWidth/(cols-1.0),y*bitmap.PixelHeight/(rows-1.0));
                var forearmPoint=inverse.Transform(p);
                double fore=Smooth(.5+Vector.Multiply(p-RunElbow,through)/72);
                double hand=Smooth(.5+Vector.Multiply(p-wrist,lower)/34);
                skin.UV[i]=p;skin.Vertices[i]=Bones[sh].Origin+(p-shoulder);
                skin.Weights[i]=new[]{new Weight {Bone=sh,Value=1-fore,Offset=p-shoulder},
                    new Weight {Bone=el,Value=fore*(1-hand),Offset=forearmPoint-RunElbow},
                    new Weight {Bone=wr,Value=fore*hand,Offset=forearmPoint-RunWrist}};
                if(x+1<cols && y+1<rows) tris.AddRange(new[]{i,i+1,i+cols,i+1,i+cols+1,i+cols});
            }
            skin.Triangles=tris.ToArray();return skin;
        }
        static Texture CostumeFront(bool includeBodice=false)
        {
            var image=LoadImage("body.png");
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen())
            {
                const string skirt="M 325,722 L 352,718 391,748 451,720 505,748 534,731 Q 562,752 598,790 L 586,799 Q 616,828 656,886 L 644,895 Q 644,911 633,915 Q 627,930 608,930 L 600,930 Q 591,944 581,943 L 565,943 Q 556,953 542,952 Q 534,961 518,957 L 505,953 Q 495,961 480,956 L 468,952 Q 457,961 436,958 L 420,953 Q 408,961 392,959 L 373,953 Q 361,962 344,956 L 332,953 Q 319,963 304,959 L 289,954 Q 264,961 250,945 L 232,945 Q 222,947 210,933 L 193,933 Q 180,934 170,921 Q 149,922 145,906 L 150,889 Q 196,829 249,792 L 247,784 Q 281,749 325,722 Z";
                // The walking and running jacket follows the same mesh as the body
                // plate. Its exposed waist borders the blue lock behind the near arm.
                string top=includeBodice
                    ?"M 295,495 L 327,462 Q 366,479 397,482 Q 422,488 433,510 L 440,510 Q 447,487 467,482 L 508,460 L 538,491 L 532,553 519,558 543,572 525,622 521,630 511,671 Q 520,697 537,712 L 545,724 533,739 525,765 387,781 306,736 320,721 305,713 Q 329,690 347,670 L 322,614 331,606 340,597 330,584 340,565 319,558 Z"
                    :"M 184,468 Q 242,501 301,510 L 341,565 347,598 307,619 304,603 Q 253,635 200,615 L 218,601 167,581 201,568 Q 164,558 150,519 L 205,526 Q 178,506 184,468 Z M 541,513 L 613,485 Q 607,510 591,530 L 628,521 Q 616,557 593,566 L 615,581 586,600 591,608 558,607 531,597 Z";
                dc.PushClip(Geometry.Parse("F1 "+skirt+" "+top));
                dc.DrawImage(image,new Rect(0,0,image.PixelWidth,image.PixelHeight));
                dc.Pop();
            }
            var bitmap=new RenderTargetBitmap(image.PixelWidth,image.PixelHeight,96,96,PixelFormats.Pbgra32);
            bitmap.Render(visual);return new Texture(bitmap);
        }

        static Texture RunningArmArt(bool near,bool open)
        {
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen())
            {
                dc.PushTransform(new TranslateTransform(0,58));
                var ink=new Pen(Brush(near?"#382433":"#473042"),3.5){LineJoin=PenLineJoin.Round};
                if(!open)
                {
                    var hand=Geometry.Parse("M 131,49 Q 146,47 156,38 Q 168,21 181,18 Q 189,16 195,23 Q 204,21 210,29 Q 217,31 217,39 Q 222,45 216,53 L 209,61 Q 208,68 200,71 Q 195,79 185,80 Q 173,85 156,79 L 139,79 Z");
                    dc.DrawGeometry(Brush(near?"#FAE2E3":"#EFD6DA"),ink,hand);
                    Paint(dc,"M 148,72 Q 172,80 188,73 L 202,65 Q 198,75 188,77 Q 177,82 157,77 Z","#DDB5C2");
                    Paint(dc,"M 160,49 Q 168,32 178,28 Q 187,26 199,31 Q 205,34 201,40 Q 196,43 181,39 Q 177,48 169,52 Q 177,44 178,35 Q 191,39 198,38 Q 201,36 197,34 Q 187,30 180,31 Q 171,33 160,49 Z","#965D70");
                    Paint(dc,"M 194,34 Q 200,34 200,37 Q 198,39 193,38 Z","#EC548E");
                    Paint(dc,"M 184,61 Q 200,61 210,49 Q 206,61 186,65 Z M 182,71 Q 196,71 203,63 Q 199,72 184,74 Z","#AE7181");
                }
                if(near)
                {
                    // Keep the original upper arm, forearm and cuff at native scale.
                    if(!open) dc.PushClip(Geometry.Parse("M -2,-2 L 149,-2 145,40 Q 133,55 150,79 L 160,83 159,121 -2,121 Z"));
                    dc.DrawImage(LoadImage("arm_near.png"),new Rect(0,0,283,118));
                    if(!open) dc.Pop();
                }
                else
                {
                    var arm=Geometry.Parse("M 5,-46 Q 34,-58 62,-42 Q 68,-8 61,32 Q 58,53 54,65 Q 92,60 144,43 Q 136,60 153,81 Q 100,103 52,114 Q 26,121 14,102 Q 3,87 5,67 Q 10,14 5,-46 Z");
                    dc.DrawGeometry(Brush("#F1D8DC"),ink,arm);
                    Paint(dc,"M 8,-44 L 18,-46 Q 22,15 15,67 Q 9,99 31,108 Q 53,117 143,78 L 149,81 Q 85,108 47,113 Q 20,119 10,94 Q 4,80 8,50 Z","#DCB6C2");
                }
                dc.Pop();
            }
            var bitmap=new RenderTargetBitmap(285,182,96,96,PixelFormats.Pbgra32);
            bitmap.Render(visual);return new Texture(bitmap);
        }
        Skin RunningSleeve(bool near,bool open)
        {
            string upper=near?Arm:FarArm,lower=upper+(near?"/ForearmNear":"/ForearmFar");
            int sh=boneIndex[upper],el=boneIndex[lower],wr=boneIndex[lower+(near?"/HandNear":"/HandFar")];
            Bones[el].RunArmJoint=Bones[wr].RunArmJoint=true;
            var shoulder=RunShoulder(near);
            const int cols=25,rows=18;
            var skin=new Skin {Name=near?"study_near":"study_far",Art=RunningArmArt(near,open),Vertices=new Point[cols*rows],
                UV=new Point[cols*rows],Posed=new Point[cols*rows],Weights=new Weight[cols*rows][]};
            var tris=new List<int>();
            for(int y=0;y<rows;y++) for(int x=0;x<cols;x++)
            {
                int i=y*cols+x;
                var uv=new Point(x*skin.Art.Width/(cols-1.0),y*skin.Art.Height/(rows-1.0));
                var p=uv-new Vector(0,58);
                double lowerWeight=Math.Max(Smooth((p.Y-65)/49),
                    Math.Max(Smooth((p.X-46)/35)*Smooth((p.Y-35)/23),Smooth((p.X-65)/30)));
                double handWeight=Smooth((p.X-132)/24);
                skin.UV[i]=uv; skin.Vertices[i]=Bones[sh].Origin+(p-shoulder);
                skin.Weights[i]=new[]{new Weight {Bone=sh,Value=1-lowerWeight,Offset=p-shoulder},
                    new Weight {Bone=el,Value=lowerWeight*(1-handWeight),Offset=p-RunElbow},
                    new Weight {Bone=wr,Value=lowerWeight*handWeight,Offset=p-RunWrist}};
                if(x+1<cols && y+1<rows) tris.AddRange(new[]{i,i+1,i+cols,i+1,i+cols+1,i+cols});
            }
            skin.Triangles=tris.ToArray();return skin;
        }

        static SolidColorBrush Brush(string color) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)); }
        static void Paint(DrawingContext dc,string path,string color) { dc.DrawGeometry(Brush(color),null,Geometry.Parse(path)); }
    }
}
