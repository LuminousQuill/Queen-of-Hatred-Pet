using System;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenRig
    {
        CastSkeleton skirtSalute,starWish,earListen,kneeFloat,breezeGlide,sideSit,brushTear,heartAche;
        const int PaintedGestureRounds=2;
        void AddPaintedDuration(string clip,double cycle) { durations.Add(clip,cycle*PaintedGestureRounds); }
        double PaintedCycle { get { return Duration/PaintedGestureRounds; } }
        internal bool IsPaintedGesture
        {
            get { return Clip=="SkirtSalute" || Clip=="StarWish" || Clip=="EarListen" || Clip=="KneeFloat"
                    || Clip=="BreezeGlide" || Clip=="SideSit" || Clip=="BrushTear" || Clip=="HeartAche"; }
        }
        CastSkeleton PaintedBody
        {
            get
            {
                if(Clip=="SkirtSalute") return skirtSalute??(skirtSalute=CastSkeleton.Daily(true));
                if(Clip=="EarListen") return earListen??(earListen=CastSkeleton.BindListen());
                if(Clip=="KneeFloat") return kneeFloat??(kneeFloat=CastSkeleton.BindKnees());
                if(Clip=="BreezeGlide") return breezeGlide??(breezeGlide=CastSkeleton.BindGlide());
                if(Clip=="SideSit") return sideSit??(sideSit=CastSkeleton.BindSit());
                if(Clip=="BrushTear") return brushTear??(brushTear=CastSkeleton.BindTear());
                if(Clip=="HeartAche") return heartAche??(heartAche=CastSkeleton.BindAche());
                return starWish??(starWish=CastSkeleton.Daily(false));
            }
        }

        sealed partial class CastSkeleton
        {
            Skin dailyHead;
            Texture originalHead,alternateHead;
            internal Skin WishLight;

            internal static CastSkeleton Daily(bool salute)
            {
                string prefix=salute?"daily-skirt-":"daily-wish-";
                var pivots=salute?
                    Points(276,386,280,344,279,243,275,389,240,172,147,429,251,273,310,269,
                        207,309,178,361,125,373,331,308,348,357,405,375,242,488,245,575,176,689,291,490,267,591,256,706):
                    Points(254,396,270,352,286,267,255,398,235,195,121,350,268,292,306,292,
                        249,322,292,374,367,346,322,315,327,342,368,317,273,481,252,586,144,540,214,476,235,575,174,684);
                var body=new CastSkeleton(prefix,pivots,salute?new Point(252,744):new Point(228,733),salute);
                if(!salute)
                {
                    body.dailyHead=body.Layers.Find(s=>s.Name==prefix+"head");
                    body.originalHead=body.dailyHead.Art;
                    body.alternateHead=new Texture(prefix+"head-alt.png");
                    var light=new Texture(prefix+"star.png");
                    body.WishLight=new Skin{Name=prefix+"star",Art=light,UV=Points(0,0,light.Width,0,0,light.Height,light.Width,light.Height),
                        Posed=new Point[4],Triangles=new[]{0,1,2,1,3,2}};
                    body.Layers.Add(body.WishLight);
                }
                return body;
            }

            Weight[] HeldHemWeights(CastJoint owner,Point p)
            {
                if(owner!=CastJoint.Skirt) return EntranceWeights(owner,p);
                bool gold=p.X<270;
                Point pinch=gold?new Point(87,410):new Point(430,410);
                return ChargeBlend(p,CastJoint.Skirt,gold?CastJoint.GoldWrist:CastJoint.PinkWrist,
                    (155-(p-pinch).Length)/135);
            }

            internal void Eyes(bool alternate) { dailyHead.Art=alternate?alternateHead:originalHead; }

            internal Point PalmStar
            {
                get
                {
                    var wrist=joints[(int)CastJoint.PinkWrist];
                    var r=new Point(405,270)-wrist.Origin;
                    return wrist.At+new Vector(wrist.Cos*r.X-wrist.Sin*r.Y,wrist.Sin*r.X+wrist.Cos*r.Y);
                }
            }

            // Keep the entire palm rigid against the moving shin, cheek or hip.
            void HoldContact(CastJoint arm,CastJoint contact)
            {
                int i=(int)arm;
                Bone anchor=joints[(int)contact];
                Vector offset=joints[i+2].Origin-anchor.Origin;
                Point target=anchor.At+new Vector(anchor.Cos*offset.X-anchor.Sin*offset.Y,anchor.Sin*offset.X+anchor.Cos*offset.Y);
                ReachWrist(arm,target,anchor.Angle);
            }
            void ReachWrist(CastJoint arm,Point target,double handAngle)
            {
                int i=(int)arm;
                Bone shoulder=joints[i],parent=joints[shoulder.Parent];
                Vector delta=target-shoulder.At;
                Vector goal=new Vector(parent.Cos*delta.X+parent.Sin*delta.Y,-parent.Sin*delta.X+parent.Cos*delta.Y);
                Vector upper=(Vector)joints[i+1].Rest,lower=(Vector)joints[i+2].Rest;
                double cosine=(goal.LengthSquared-upper.LengthSquared-lower.LengthSquared)/(2*upper.Length*lower.Length);
                double elbow=Math.Sign(Vector.CrossProduct(upper,lower))*Math.Acos(Math.Max(-1,Math.Min(1,cosine)));
                angles[i]=Math.Atan2(goal.Y,goal.X)-Math.Atan2(lower.Length*Math.Sin(elbow),upper.Length+lower.Length*Math.Cos(elbow))
                    -Math.Atan2(upper.Y,upper.X);
                angles[i+1]=elbow-Vector.AngleBetween(upper,lower)*Rad;
                angles[i+2]=handAngle-parent.Angle-angles[i]-angles[i+1];
            }

            // Cancel the root's travel at the ankle; preserve the bend painted into each knee.
            internal void PlantShoe(CastJoint hip,Vector drop)
            {
                int i=(int)hip;
                Vector thigh=(Vector)joints[i+1].Rest,shin=(Vector)joints[i+2].Rest;
                Vector goal=thigh+shin-drop;
                double knee=Math.Sign(Vector.CrossProduct(thigh,shin))*Math.Acos(Math.Max(-1,Math.Min(1,
                    (goal.LengthSquared-thigh.LengthSquared-shin.LengthSquared)/(2*thigh.Length*shin.Length))));
                angles[i]=Math.Atan2(goal.Y,goal.X)-Math.Atan2(shin.Length*Math.Sin(knee),thigh.Length+shin.Length*Math.Cos(knee))-Math.Atan2(thigh.Y,thigh.X);
                angles[i+1]=knee-Vector.AngleBetween(thigh,shin)*Rad;
                angles[i+2]=-angles[i]-angles[i+1];
            }
        }

        void PosePaintedWand(double elapsed)
        {
            double cycle=PaintedCycle,t=elapsed%cycle,p=Tau*t/cycle;
            double clearance=0;
            // Stay clear of the fingertips and hair ornament until the final exit.
            if(Clip=="BreezeGlide") clearance=147*Gesture(elapsed,0,.44,Duration-.44,Duration);
            if(Clip=="HeartAche") clearance=150*Gesture(elapsed,0,.30,Duration-.34,Duration)
                    +100*Gesture(t,.22,.69,3.76,5.6);
            Staff(clearance+2*Math.Sin(p),3*Math.Sin(2*p),2.6*Math.Sin(p-.65));
        }

        void PosePaintedGesture(double elapsed)
        {
            // Repeat the authored beats while the hover and hair continue through the seam.
            double t=elapsed%PaintedCycle;
            var body=PaintedBody;
            Vector root;
            double wave=Math.Sin(elapsed*2.35);
            double release=0,lightSize=0;
            double air=Tau*(elapsed+hoverOffset)/durations["Hover"];
            if(Clip=="EarListen") root=body.AnimateListen(t,air);
            else if(Clip=="KneeFloat") root=body.AnimateKnees(t,air);
            else if(Clip=="BreezeGlide") root=body.AnimateGlide(t,air);
            else if(Clip=="SideSit") root=body.AnimateSit(t,air);
            else if(Clip=="BrushTear") root=body.AnimateTear(t,air);
            else if(Clip=="HeartAche") root=body.AnimateAche(t,air);
            else if(Clip=="SkirtSalute")
            {
                double open=Gesture(t,.25,1.20,3.55,5.50);
                double bow=Gesture(t,1.12,2.55,3.05,4.52);
                double nod=Gesture(t,4.42,4.95,5.10,5.85);
                root=new Vector(2*bow,8*bow+2*nod);
                body.PlantShoe(CastJoint.FrontHip,root);
                body.PlantShoe(CastJoint.BackHip,root);
                body.Tilt(CastJoint.Spine,4.4*bow+1.6*nod);
                body.Tilt(CastJoint.Head,5.5*bow+3*nod-1.6*open);
                body.Chain(CastJoint.GoldArm,6*open,-1.3*open,1.8*bow);
                body.Chain(CastJoint.PinkArm,-6*open,1.5*open,-2*bow);
                body.Tilt(CastJoint.Skirt,1.2*bow);
                body.Tilt(CastJoint.Hair,1.4*wave-2.8*bow);
                body.Tilt(CastJoint.HairTip,2*Math.Sin(elapsed*2.35-.8)-2.1*bow);
            }
            else
            {
                double gather=Gesture(t,.20,1.45,3.95,5.55);
                double wish=Gesture(t,1.32,2.72,3.90,5.06);
                release=Smooth((t-4.1)/2.75);
                double send=Gesture(t,3.94,4.82,5.21,6.85);
                root=new Vector(3*Math.Sin(.87*elapsed)+3*send,-28+7*Math.Sin(air)-9*send);
                body.Tilt(CastJoint.Spine,-2.3*gather-3.1*send+.8*wave);
                body.Tilt(CastJoint.Head,5*wish-5.8*send+.55*wave);
                body.Chain(CastJoint.GoldArm,-4*gather-2*send,-5*wish-2.8*send,5*wish-2*send);
                body.Chain(CastJoint.PinkArm,-3*gather-2*send,-4*wish-3*send,3.5*wish-3*send);
                body.Chain(CastJoint.BackHip,1.5*wave-1.6*send,2.5*Math.Sin(air-.75)+2*gather,2*send);
                body.Chain(CastJoint.FrontHip,1.4*wave+1.1*send,2*Math.Sin(air-.60),1.3*wave);
                body.Tilt(CastJoint.Skirt,-1.9*Math.Sin(air-.5));
                body.Tilt(CastJoint.Hair,2.5*Math.Sin(air-.55)-3*send);
                body.Tilt(CastJoint.HairTip,3.1*Math.Sin(air-1.2)-3.5*send);
                body.Eyes((t>2.05 && t<4.30) || (t>6.70 && t<6.84));
                lightSize=41*Gesture(t,.65,1.90,5.62,6.95)*(1+.065*Math.Sin(5.2*t));
            }
            body.Solve(false);
            SetPaintedSpeechHead(body,141+root.X*.398,333+root.Y*.398,.398,.398);
            foreach(var skin in body.Layers)
            {
                if(skin==body.WishLight) continue;
                for(int i=0;i<skin.Posed.Length;i++)
                    skin.Posed[i]=DailyPoint(body.Deform(skin.Weights[i]),body.Sole,root);
            }
            if(body.WishLight!=null)
            {
                Point star=body.PalmStar+new Vector(22*release,-84*release+2*wave);
                for(int i=0;i<4;i++)
                {
                    var corner=new Vector((i%2==0?-1:1)*lightSize,(i<2?-1:1)*lightSize);
                    body.WishLight.Posed[i]=DailyPoint(star+corner,body.Sole,root);
                }
            }
        }

        Point DailyPoint(Point p,Point sole,Vector root)
        {
            const double scale=.398;
            var location=new Point((141+(p.X-sole.X+root.X)*scale-Root.X)/RootScale.X,
                (333+(p.Y-sole.Y+root.Y)*scale-Root.Y)/RootScale.Y);
            return facing==1?location:ProjectPaper(location);
        }
    }
}
