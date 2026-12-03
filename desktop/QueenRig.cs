using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MagicGirlLove
{
    // The scene is the authoring source. Read its bone hierarchy, skin weights and animation
    // tracks directly so a corrected knee or an updated wand follows the original art.
    sealed partial class QueenRig
    {
        internal sealed class Bone
        {
            internal int Parent;
            internal Point Rest, Origin, At;
            internal Vector BindShift;
            internal double Angle, Cos, Sin;
            internal Point LastAt, FromAt;
            internal double LastAngle, FromAngle;
            internal bool RunArmJoint;
        }
        internal struct Weight { internal int Bone; internal double Value; internal Vector Offset; }
        internal sealed class Skin
        {
            internal string Name;
            internal Point[] Vertices, UV, Posed;
            internal int[] Triangles;
            internal Weight[][] Weights;
            internal static Skin Grid(string resource,int cols,int rows)
            {
                var tex=new Texture(resource);
                int count=(cols+1)*(rows+1);
                var skin=new Skin{Art=tex,UV=new Point[count],Posed=new Point[count],Triangles=new int[cols*rows*6]};
                int triangle=0;
                for(int y=0;y<=rows;y++) for(int x=0;x<=cols;x++){
                    int a=y*(cols+1)+x,b=a+1,c=a+cols+1,d=c+1;
                    skin.UV[a]=new Point(tex.Width*x/(double)cols,tex.Height*y/(double)rows);
                    if(x==cols || y==rows)continue;
                    skin.Triangles[triangle++]=a;skin.Triangles[triangle++]=b;skin.Triangles[triangle++]=d;
                    skin.Triangles[triangle++]=a;skin.Triangles[triangle++]=d;skin.Triangles[triangle++]=c;
                }
                return skin;
            }

            internal Texture Art;
        }
        internal sealed class Texture
        {
            internal readonly int Width, Height;
            internal readonly int[] Pixels;
            internal Texture(Texture original)
            {
                Width=original.Width; Height=original.Height;
                Pixels=(int[])original.Pixels.Clone();
            }
            internal Texture(string key) : this(LoadImage(key)) {}
            internal Texture(BitmapSource image)
            {
                Width=image.PixelWidth; Height=image.PixelHeight;
                image=new FormatConvertedBitmap(image,PixelFormats.Pbgra32,null,0);
                Pixels=new int[Width*Height];
                image.CopyPixels(Pixels,Width*4,0);
            }
        }
        internal static BitmapImage LoadImage(string name)
        {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if(stream==null) throw new InvalidDataException("Missing image "+name);
                var image=new BitmapImage();
                image.BeginInit(); image.CacheOption=BitmapCacheOption.OnLoad;
                image.StreamSource=stream; image.EndInit(); image.Freeze();
                return image;
            }
        }

        sealed class Track
        {
            internal string Node, Field;
            internal int Bone=-1;
            internal double[] Times, Values;
            internal bool Discrete;
            internal double Sample(double t, int component=0)
            {
                int stride=Field=="position"?2:1;
                int i=Array.BinarySearch(Times,t);
                if(i<0) i=Math.Max(0,~i-1);
                double a=Values[i*stride+component];
                if(Discrete || i+1==Times.Length) return a;
                double k=Math.Max(0,(t-Times[i])/(Times[i+1]-Times[i]));
                return a+(Values[(i+1)*stride+component]-a)*k;
            }
        }
        internal readonly List<Bone> Bones=new List<Bone>();
        internal readonly List<Skin> Skins=new List<Skin>();
        internal List<Skin> CurrentSkins { get {
            if(IsInsightPose) return CastingLayers();
            if(IsTouchReaction) return TouchLayers();
            if(IsPressurePose) return PressureLayers;
            if(IsDimStarPose) return DimStarLayers;
            if(IsMagicRefusal) return RefusalBody.Layers;
            return LoveShot.UsesSwing(Clip)?ShotBody.Layers:Clip==ArcanaRhythm.Clip?RhythmBody.Layers:Clip==LoveHateCast.Clip?CastingLayers():Clip=="HeartDance"?HeartDanceLayers():
            IsPaintedGesture?PaintedBody.Layers:Clip=="Walk" || Clip=="FollowWandGround" || IsRunStudy || LowRestPose
                || IsMoodTransition || (IsMoodMagicReady && Mood==MoodGrade.Poor)?StrideLayers():Skins; } }
        internal readonly Texture Wand=new Texture("wand.png");
        internal Point WandPosition;
        internal double WandAngle, WandScale;
        internal Vector RootScale;
        internal Point Root;
        internal Point SpeechHead { get; private set; }
        void SetSpeechHead(double x,double y)
        {
            var p=ProjectPaper(new Point((x-Root.X)/RootScale.X,0));
            SpeechHead=new Point(Root.X+p.X*RootScale.X,y-18);
        }
        internal bool Blink, Smile;
        internal string Clip="Idle";
        readonly Dictionary<string,List<Track>> clips=new Dictionary<string,List<Track>>();
        readonly Dictionary<string,int> boneIndex=new Dictionary<string,int>();
        readonly Dictionary<string,double> durations=new Dictionary<string,double>();
        readonly Dictionary<string,string> textures=new Dictionary<string,string>();
        static readonly Regex numbers=new Regex(@"-?(?:\d*\.\d+|\d+)(?:[eE][+-]?\d+)?",RegexOptions.Compiled);
        static double[] ParseNumbers(string s)
        {
            return numbers.Matches(s).Cast<Match>().Select(m=>double.Parse(m.Value,CultureInfo.InvariantCulture)).ToArray();
        }
        static string Attr(string s,string key) { return Regex.Match(s,key+"=\"([^\"]*)\"").Groups[1].Value; }
        static string Inside(string line) { return line.Substring(line.IndexOf('(')+1).TrimEnd(')'); }
        static Point PointValue(string line)
        {
            double[] v=ParseNumbers(Inside(line)); return new Point(v[0],v[1]);
        }
        static Point[] Points(string line)
        {
            double[] v=ParseNumbers(Inside(line)); var pts=new Point[v.Length/2];
            for(int i=0;i<pts.Length;i++) pts[i]=new Point(v[i*2],v[i*2+1]);
            return pts;
        }
        public QueenRig()
        {
            string scene;
            using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Queen.tscn"))) scene=reader.ReadToEnd();
            foreach(string chunk in Regex.Split(scene,@"(?m)(?=^\[)"))
            {
                var lines=chunk.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).Select(s=>s.Trim()).Where(s=>s.Length>0).ToArray();
                if(lines.Length==0) continue;
                string header=lines[0], name=Attr(header,"name"), type=Attr(header,"type");
                if(header.StartsWith("[ext_resource") && type=="Texture2D")
                    textures.Add(Attr(header,"id"),Path.GetFileName(Attr(header,"path")));
                else if(header.StartsWith("[sub_resource") && type=="Animation") ReadClip(lines);
                else if(header.StartsWith("[node"))
                {
                    var prop=new Dictionary<string,string>();
                    foreach(string l in lines.Skip(1))
                    {
                        int eq=l.IndexOf(" = ",StringComparison.Ordinal);
                        if(eq>0) prop[l.Substring(0,eq)]=l.Substring(eq+3);
                    }
                    if(name=="QueenOfHatred") { Root=PointValue(prop["position"]); RootScale=(Vector)PointValue(prop["scale"]); }
                    else if(type=="Bone2D")
                    {
                        string parent=Attr(header,"parent");
                        int p=parent=="Skeleton2D"?-1:boneIndex[parent.Substring(11)];
                        Point rest=PointValue(prop["position"]);
                        var bone=new Bone {Parent=p,Rest=rest,Origin=p<0?rest:Bones[p].Origin+(Vector)rest};
                        boneIndex.Add(parent=="Skeleton2D"?name:parent.Substring(11)+"/"+name,Bones.Count);
                        Bones.Add(bone);
                    }
                    else if(type=="Polygon2D") ReadSkin(name,prop);
                    else if(name=="Wand")
                    {
                        WandScale=PointValue(prop["scale"]).X;
                        wandRest=PointValue(prop["position"]);
                        wandRestAngle=double.Parse(prop["rotation"],CultureInfo.InvariantCulture);
                    }
                }
            }
            // The long side locks are painted onto the body. Put that plate behind
            // both legs and cover the hip joints with the jacket and skirt together.
            var body=Skins.Find(s=>s.Name=="body");
            Skins.Remove(body);
            Skins.Insert(Skins.FindIndex(s=>s.Name=="leg_far"),body);
            // All poses draw the rear leg over the front leg where they cross.
            var nearLeg=Skins.Find(s=>s.Name=="leg_near");
            Skins.Remove(nearLeg);
            Skins.Insert(Skins.FindIndex(s=>s.Name=="leg_far"),nearLeg);
            FitModel();
            Skins.Insert(Skins.FindIndex(s=>s.Name=="arm_far"),CostumeLayer(body,CostumeFront(true),"dress",new Rect(135,450,535,518)));
            int far=Skins.FindIndex(s=>s.Name=="arm_far");
            Skins.Insert(far+1,CreateBracelet(Skins[far],new Point(90,196),new Size(59,27),27));
            AddMotionDurations();
            pivotX=Joint(Hip).Rest.X;
            foreach(var track in clips.Values.SelectMany(c=>c))
                if(track.Node.StartsWith("Skeleton2D/")) track.Bone=boneIndex[track.Node.Substring(11)];
            clips["FollowWandGround"]=clips["Idle"].Where(t=>
                t.Node.StartsWith("Skeleton2D/"+Chest+"/UpperArm",StringComparison.Ordinal)).ToList();
            clips["GreetAir"]=clips["Greet"].Where(t=>t.Node!="Skeleton2D/Pelvis" &&
                !t.Node.StartsWith("Skeleton2D/Pelvis/Thigh",StringComparison.Ordinal)).ToList();
            durations["GreetAir"]=durations["Greet"];
        }
        void ReadClip(string[] lines)
        {
            string name=lines.First(l=>l.StartsWith("resource_name")).Split('"')[1];
            durations[name]=double.Parse(lines.First(l=>l.StartsWith("length")).Split('=')[1],CultureInfo.InvariantCulture);
            var tracks=new List<Track>(); clips.Add(name,tracks);
            Track track=null;
            foreach(string line in lines)
            {
                if(line.Contains("/path = "))
                {
                    var path=line.Split('"')[1].Split(':');
                    track=new Track {Node=path[0],Field=path[1],Discrete=path[1]=="visible"}; tracks.Add(track);
                }
                else if(line.Contains("/keys = "))
                {
                    track.Times=ParseNumbers(Regex.Match(line,@"times"": PackedFloat32Array\(([^)]*)").Groups[1].Value);
                    string values=line.Split(new[]{"\"values\": ["},StringSplitOptions.None)[1].Replace("Vector2(","(").Replace("true","1").Replace("false","0");
                    track.Values=ParseNumbers(values);
                    if(track.Values.Length!=track.Times.Length*(track.Field=="position"?2:1)) throw new InvalidDataException("Track "+track.Node);
                }
            }
        }
        void ReadSkin(string name,Dictionary<string,string> props)
        {
            var skin=new Skin {Name=name, Vertices=Points(props["polygon"]), UV=Points(props["uv"])};
            skin.Posed=new Point[skin.Vertices.Length];
            skin.Triangles=Regex.Matches(props["polygons"],@"PackedInt32Array\(([^)]*)").Cast<Match>()
                .SelectMany(m=>ParseNumbers(m.Groups[1].Value)).Select(n=>(int)n).ToArray();
            skin.Art=new Texture(textures[props["texture"].Split('"')[1]]);
            var weights=skin.Vertices.Select(p=>new List<Weight>()).ToArray();
            foreach(Match m in Regex.Matches(props["bones"],"NodePath\\(\"([^\"]+)\"\\), PackedFloat32Array\\(([^)]*)"))
            {
                int index=boneIndex[m.Groups[1].Value]; double[] w=ParseNumbers(m.Groups[2].Value);
                for(int v=0;v<w.Length;v++) if(w[v]>0)
                    weights[v].Add(new Weight {Bone=index,Value=w[v],Offset=skin.Vertices[v]-Bones[index].Origin});
            }
            skin.Weights=weights.Select(list=>{
                var top=list.OrderByDescending(w=>w.Value).Take(4).ToArray(); double sum=top.Sum(w=>w.Value);
                for(int j=0;j<top.Length;j++) top[j].Value/=sum;
                return top;
            }).ToArray();
            Skins.Add(skin);
        }
        public double Duration { get { return LowRestPose?LowCycle:durations[Clip]; } }
        string sampledClip;
        bool blending,changedArmDrawing;
        Point fromWand;
        double fromWandAngle;
        Point localWand;
        double localWandAngle;
        double hoverOffset,lastPoseTime;
        bool UsesHoverCycle(string clip)
        {
            return LowAirPose(clip) || (MoodActionInAir && (clip==KissTap || clip==WithdrawTap)) || clip=="Hover" || clip=="GreetAir" || clip=="StarCircle" || clip=="HeelFlick"
                || clip=="AirLookAround" || clip=="AirSigh"
                || clip=="StarMap" || clip=="StarWish" || clip=="KneeFloat" || clip=="BreezeGlide" || clip=="BrushTear"
                || clip==LoveHateCast.Clip || (clip=="HeartDance" && DanceInAir) || (LoveShot.UsesSwing(clip) && ShotInAir)
                || (clip==MoodMagicReadyClip && MoodActionInAir);
        }
        internal double DrawingTime { get; private set; }
        // Map the sound cue sheet to the original painted keys. Meshes, staff
        // paths, dissolves, trails and wings all sample the same drawing time.
        static readonly double[] entranceBeats={0,1.50,3.15,4.65,5.65,8.40};
        static readonly double[] entranceKeys={0,.84,1.84,2.40,2.93,5.30};
        static readonly double[] rhythmBeats={0,1.85,3.05,4.95,5.25,ArcanaRhythm.Duration};
        static readonly double[] rhythmKeys={0,ArcanaRhythm.Leap,ArcanaRhythm.Aim,ArcanaRhythm.ReleaseAt,
            ArcanaRhythm.ReleaseAt+ArcanaRhythm.Impact,ArcanaRhythm.ReleaseAt+ArcanaRhythm.ReleaseDuration};
        static double DrawingKey(double time,double[] beats,double[] keys)
        {
            for(int i=1;i<beats.Length;i++) if(time<=beats[i])
                return keys[i-1]+(keys[i]-keys[i-1])*((time-beats[i-1])/(beats[i]-beats[i-1]));
            return keys[keys.Length-1];
        }
        public void Pose(double time,double follow,double direction=1)
        {
            if(Clip=="HeartDance") time=DrawingKey(time,entranceBeats,entranceKeys);
            else if(Clip==ArcanaRhythm.Clip) time=DrawingKey(time,rhythmBeats,rhythmKeys);
            DrawingTime=time;
            if(LoveShot.UsesSwing(Clip)) shotPose=time<LoveShot.PoseChange?0:1;
            if(Clip==ArcanaRhythm.Clip) rhythmIndex=Rhythm.Pose(time);
            if(Clip=="HeartDance")
                entranceIndex=time<entranceStarts[1]?0:time<entranceStarts[2]?1:time<entranceStarts[3]?2:3;
            var layers=CurrentSkins;
            bool entering=sampledClip!=Clip || ((Clip=="GreetAir" || Clip=="HeartDance" || IsTouchReaction) && time<lastPoseTime);
            if(entering)
            {
                changedArmDrawing=IsRunStudy ||
                    (sampledClip!=null && sampledClip.StartsWith("RunStudy",StringComparison.Ordinal));
                if(UsesHoverCycle(sampledClip) && UsesHoverCycle(Clip))
                {
                    double previousCycle=LowAirPose(sampledClip)?LowHoverCycle:durations["Hover"];
                    double nextCycle=LowAirPose(Clip)?LowHoverCycle:durations["Hover"];
                    hoverOffset=((hoverOffset+lastPoseTime)%previousCycle)*(nextCycle/previousCycle);
                }
                else hoverOffset=0;
                blending=sampledClip!=null;
                foreach(var bone in Bones) { bone.FromAt=bone.LastAt; bone.FromAngle=bone.LastAngle; }
                fromWand=localWand; fromWandAngle=localWandAngle;
                sampledClip=Clip;
            }
            lastPoseTime=time;
            UpdateFacing(time);
            double bodyFollow=follow*Facing;
            foreach(var bone in Bones) { bone.At=bone.Rest; bone.Angle=0; }
            Blink=Smile=false;
            List<Track> tracks=null;
            double keyTime=Clip=="FollowWandGround"?time%durations["Idle"]:time;
            if(!LowRestPose && clips.TryGetValue(Clip=="Turn"?"Idle":Clip,out tracks)) foreach(var track in tracks)
            {
                double value=track.Sample(keyTime);
                if(track.Bone>=0)
                {
                    if(track.Field=="rotation") Bones[track.Bone].Angle=value;
                    else Bones[track.Bone].At=new Point(value,track.Sample(keyTime,1));
                }
                else if(track.Node=="Wand")
                {
                    if(track.Field=="rotation") WandAngle=value;
                    else WandPosition=new Point(value,track.Sample(keyTime,1));
                }
                else if(track.Node=="blink") Blink=value>.5;
                else if(track.Node=="smile") Smile=value>.5;
            }
            if(tracks==null || Clip=="FollowWandGround")
                PoseMotion(time,Math.Max(-1,Math.Min(1,direction))*Facing);
            if(Clip=="GreetAir")
            {
                HoverLegs(Tau*(time+hoverOffset)/durations["Hover"],1);
                WandPosition+=Joint(Hip).At-Joint(Hip).Rest;
            }
            Bones[boneIndex["Pelvis/Spine/Chest/Head/HairFar"]].Angle+=bodyFollow*.048869;
            Bones[boneIndex["Pelvis/Skirt"]].Angle+=bodyFollow*.02618;
            WandAngle-=follow*.095993;
            double mix=blending?Smooth(time/.16):1;
            if(blending)
            {
                WandPosition=fromWand+(WandPosition-fromWand)*mix;
                // Pick the equivalent starting angle once. A spinning target can pass
                // the opposite direction during the blend without reversing the arc.
                if(entering) fromWandAngle=WandAngle+Math.IEEERemainder(fromWandAngle-WandAngle,Tau);
                WandAngle=fromWandAngle+(WandAngle-fromWandAngle)*mix;
                if(mix>=1) blending=false;
            }
            localWand=WandPosition; localWandAngle=WandAngle;
            WandPosition=StaffHome(WandPosition);
            foreach(var bone in Bones)
            {
                if(blending)
                {
                    // A new arm drawing has its own segment lengths. Blend the
                    // angles, keeping its elbow and wrist pinned to its artwork.
                    if(!changedArmDrawing || !bone.RunArmJoint) bone.At=bone.FromAt+(bone.At-bone.FromAt)*mix;
                    bone.Angle=bone.FromAngle+(bone.Angle-bone.FromAngle)*mix;
                }
                bone.LastAt=bone.At; bone.LastAngle=bone.Angle;
            }
            foreach(var bone in Bones)
            {
                if(bone.Parent>=0)
                {
                    var parent=Bones[bone.Parent]; var p=bone.At+(bone.BindShift-parent.BindShift);
                    bone.At=new Point(parent.At.X+parent.Cos*p.X-parent.Sin*p.Y,parent.At.Y+parent.Sin*p.X+parent.Cos*p.Y);
                    bone.Angle+=parent.Angle;
                }
                bone.Cos=Math.Cos(bone.Angle); bone.Sin=Math.Sin(bone.Angle);
            }
            var head=Joint(Head).At;
            SetSpeechHead(Root.X+head.X*RootScale.X,Root.Y+head.Y*RootScale.Y);
            if(IsPressurePose) SkinPressure();
            else if(IsDimStarPose) SkinDimStar();
            else if(IsMagicRefusal) SkinMagicRefusal();
            else if(Clip==ArcanaRhythm.Clip) PoseRhythm(time);
            else if(LoveShot.UsesSwing(Clip)) SkinLoveShot();
            else if(Clip==LoveHateCast.Clip || IsInsightPose) PoseCastFigure(layers,time);
            else if(Clip=="HeartDance") PoseEntranceFigure(layers,time);
            else if(IsPaintedGesture) PosePaintedGesture(time);
            else foreach(var skin in layers)
            {
                if((skin.Name=="blink" && !Blink && Clip!="Idle") || (skin.Name=="smile" && !Smile)) continue;
                for(int j=0;j<skin.Vertices.Length;j++)
                {
                    Point src=skin.Vertices[j]; double x=0,y=0;
                    foreach(var w in skin.Weights[j])
                    {
                        var b=Bones[w.Bone]; double dx=w.Offset.X,dy=w.Offset.Y;
                        x+=w.Value*(b.At.X+b.Cos*dx-b.Sin*dy); y+=w.Value*(b.At.Y+b.Sin*dx+b.Cos*dy);
                    }
                    Point posed=skin.Weights[j].Length==0?src:new Point(x,y);
                    skin.Posed[j]=facing==1?posed:ProjectPaper(posed);
                }
            }
            if(facing!=1)
            {
                foreach(var bone in Bones)
                {
                    bone.At=ProjectPaper(bone.At);
                    bone.Angle=Math.Atan2(facing*bone.Sin,bone.Cos);
                    bone.Sin=Math.Sin(bone.Angle); bone.Cos=Math.Cos(bone.Angle);
                }
            }
        }
        public Point WandTip(double time,double follow=0)
        {
            var tracks=clips["Cast"];
            var pos=tracks.First(t=>t.Node=="Wand" && t.Field=="position");
            double angle=tracks.First(t=>t.Node=="Wand" && t.Field=="rotation").Sample(time)-follow*.095993;
            double h=Wand.Height*.49*WandScale;
            Point center=new Point(pos.Sample(time),pos.Sample(time,1));
            return StaffHome(center)+new Vector(h*Math.Sin(angle),-h*Math.Cos(angle));
        }
    }
}
