using UnityEngine;
using UnityEngine.UI;

// One mesh per lane. Notes and hold ribbons follow the same projected centre line.
[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class AlchemyLane : MaskableGraphic
{
    public int Side;
    private const float Slope = 0.115f;
    public static float Angle => Mathf.Atan(Slope) * Mathf.Rad2Deg;
    public static float X(int lane, float y) => (lane == 0 ? -1 : 1) * (351f - y * Slope);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Color WithAlpha(Color c, float a) => new Color(c.r,c.g,c.b,a);
        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color bottom, Color top)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(a, bottom, Vector2.zero);
            mesh.AddVert(b, top, Vector2.zero);
            mesh.AddVert(c, top, Vector2.zero);
            mesh.AddVert(d, bottom, Vector2.zero);
            mesh.AddTriangle(n,n+1,n+2);
            mesh.AddTriangle(n,n+2,n+3);
        }
        Vector2 At(float y, float side) => new Vector2(X(Side < 0 ? 0 : 1,y) + side*(146f - y*0.135f),y);
        float Fade(float y) => Mathf.Clamp01((430-y)/350f);
        void Stripe(float side, float width, float alpha, float y, float end)
        {
            var w = Vector2.right * width;
            Quad(At(y,side)-w,At(end,side)-w,At(end,side)+w,At(y,side)+w,
                WithAlpha(color,alpha*Fade(y)),WithAlpha(color,alpha*Fade(end)));
        }
        for (int i=0;i<16;i++)
        {
            float y = -450 + i*55, end = y+55;
            var shade = Color.Lerp(Color.black,color,0.27f);
            Quad(At(y,-1),At(end,-1),At(end,1),At(y,1),WithAlpha(shade,0.76f*Fade(y)),WithAlpha(shade,0.76f*Fade(end)));
            for(int j=-1;j<=1;j++)
            {
                Stripe(j,5,0.08f,y,end);
                Stripe(j,1.3f,j==0?0.86f:0.65f,y,end);
            }
        }
        for(int i=0;i<6;i++)
        {
            float y=-320 + 168*i-7*i*i;
            for(int j=-1;j<=1;j++)
            {
                Vector2 p=At(y,j);
                float r=j==0?7:5;
                Color t=WithAlpha(color,Fade(y));
                Quad(p-Vector2.up*r,p-Vector2.right*r,p+Vector2.up*r,p+Vector2.right*r,t,t);
            }
        }
    }
}
