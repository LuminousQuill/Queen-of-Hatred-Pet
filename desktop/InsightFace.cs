using System;
using System.Collections.Generic;
using System.Windows;

namespace MagicGirlLove
{
    sealed partial class QueenArt
    {
        // This small face tile uses the same triangles as the standing, open-palm drawing.
        QueenRig.Skin insightFace;
        void DrawDowncastExpression(QueenRig.Skin figure)
        {
            if(insightFace==null){
                var art=new QueenRig.Texture("insight-downcast.png");
                var shift=new Vector(450,409);
                var uv=Array.ConvertAll(figure.UV,p=>p-shift);
                var tile=new Rect(0,0,art.Width,art.Height);
                var triangles=new List<int>();
                for(int i=0;i<figure.Triangles.Length;i+=3){
                    int a=figure.Triangles[i],b=figure.Triangles[i+1],c=figure.Triangles[i+2];
                    var bounds=new Rect(uv[a],uv[b]);bounds.Union(uv[c]);
                    if(!bounds.IntersectsWith(tile)) continue;
                    triangles.Add(a);triangles.Add(b);triangles.Add(c);
                }
                insightFace=new QueenRig.Skin{Art=art,UV=uv,Triangles=triangles.ToArray()};
            }
            DrawProjectedMesh(insightFace,figure.Posed);
        }
    }
}
