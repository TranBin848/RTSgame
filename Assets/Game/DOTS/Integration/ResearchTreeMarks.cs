using UnityEngine;
using UnityEngine.UI;

// One untextured mesh per node. Static marks only rebuild when their state changes.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ResearchTreeMarks : MaskableGraphic
{
    public bool Ribbon;
    public bool Locked, Done, Selected, Busy, Diamond;
    public float Progress;
    public float BurstAt = float.NegativeInfinity;

    public void State(bool locked, bool done, bool selected, bool busy, float progress)
    {
        if (Locked == locked && Done == done && Selected == selected && Busy == busy && Progress == progress) return;
        Locked = locked; Done = done; Selected = selected; Busy = busy; Progress = progress;
        SetVerticesDirty();
    }

    void LateUpdate()
    {
        if (Busy || (Diamond && !Locked) || !float.IsNegativeInfinity(BurstAt))
        {
            SetVerticesDirty();
            if (Time.unscaledTime >= BurstAt + .5f) BurstAt = float.NegativeInfinity;
        }
    }

    static readonly Color Dark = new(.035f,.067f,.10f);
    void Box(VertexHelper m, float x, float y, float w, float h, Color tint)
    {
        int i = m.currentVertCount;
        m.AddVert(new Vector2(x-w/2,y-h/2),tint,Vector2.zero);
        m.AddVert(new Vector2(x-w/2,y+h/2),tint,Vector2.zero);
        m.AddVert(new Vector2(x+w/2,y+h/2),tint,Vector2.zero);
        m.AddVert(new Vector2(x+w/2,y-h/2),tint,Vector2.zero);
        m.AddTriangle(i,i+1,i+2); m.AddTriangle(i,i+2,i+3);
    }

    protected override void OnPopulateMesh(VertexHelper m)
    {
        m.Clear();
        var size = rectTransform.rect.size;
        if (Ribbon)
        {
            float w = size.x, h = size.y;
            var fill = Color.Lerp(Dark, color, .17f);
            for (int side=-1;side<=1;side+=2)
            {
                for (int i=0;i<7;i++)
                {
                    float length = 31 + Mathf.Abs(i-3)*4;
                    Box(m,side*(w/2-6+length/2),(i-4)*h/9,length,h/9+1,Color.Lerp(Dark,color,.34f));
                }
            }
            Box(m,0,0,w,h-10,color); Box(m,0,0,w-10,h,color);
            Box(m,0,0,w-8,h-18,fill); Box(m,0,0,w-18,h-8,fill);
            for(int side=-1;side<=1;side+=2)
            {
                Box(m,side*(w/2-22),0,12,6,color);
                Box(m,side*(w/2-22),0,6,12,color);
            }
            return;
        }
        float t = Time.unscaledTime, r = size.x*.5f;
        float age = t-BurstAt;
        if (Diamond && !Locked)
            for (int i=0;i<4;i++)
            {
                float a = t*1.25f + i*Mathf.PI*.5f;
                float d = r*1.54f;
                float s = 5+2*Mathf.Sin(t*4+i);
                Box(m,d*Mathf.Cos(a),d*Mathf.Sin(a),s,s,color);
            }
        if (Selected)
        {
            float b = r+6;
            for(int i=-1;i<=1;i+=2)
                for(int j=-1;j<=1;j+=2)
                {
                    Box(m,i*b,j*(b-8),5,21,Color.white);
                    Box(m,i*(b-8),j*b,21,5,Color.white);
                }
        }
        if (Busy)
        {
            float d = r-3;
            for (int i=0;i<10;i++)
            {
                float u = Mathf.Repeat(t*.9f-i*.012f,1)*4;
                float p = (u-Mathf.Floor(u))*2-1;
                var point = u<1 ? new Vector2(p,1) : u<2 ? new Vector2(1,-p) : u<3 ? new Vector2(-p,-1) : new Vector2(-1,p);
                Box(m,point.x*d,point.y*d,9-i*.55f,9-i*.55f,Color.Lerp(Color.white,color,i*.1f));
            }
            Box(m,0,-r+7,size.x,14,Dark);
            Box(m,(Progress-1)*(r-4),-r+7,(size.x-8)*Progress,8,color);
        }
        if (Locked || (Done && age >= 0))
        {
            float x=r-3,y=-r+3;
            Box(m,x,y,36,36,Dark);
            if (Locked)
            {
                Color steel = new(.65f,.72f,.8f);
                Box(m,x,y+6,16,16,steel); Box(m,x,y+5,8,10,Dark);
                Box(m,x,y-5,24,16,steel); Box(m,x,y-5,4,7,Dark);
            }
            else
            {
                for(int i=-2;i<=4;i++) Box(m,x+i*4-4,y+Mathf.Abs(i)*4-7,7,7,color);
            }
        }
        if (age >= 0 && age < .5f)
        {
            float f = age*2;
            for(int i=0;i<18;i++)
            {
                float a=i*2.4f, d=r+f*(55+i%4*18), s=(1-f)*11;
                Box(m,Mathf.Cos(a)*d,Mathf.Sin(a)*d,s,s,Color.Lerp(color,Color.white,i%3*.4f));
            }
        }
    }
}