using System;
using UnityEngine;

namespace ForestSurvival
{
    // Authored in a 160 x 60 canvas. Rasterize once, then reuse at every HUD scale.
    public static class WeaponHudIcons
    {
        public enum Kind { AKM, Beretta, ButterflyKnife }
        static readonly Texture2D[] cache = new Texture2D[3];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache()
        {
            for (int i = 0; i < cache.Length; i++)
            {
                if (cache[i] != null) UnityEngine.Object.Destroy(cache[i]);
                cache[i] = null;
            }
        }

        public static void Draw(Rect rect, Kind kind, Color tint)
        {
            if (Event.current.type != EventType.Repaint) return;
            Texture2D texture = GetTexture(kind);
            float scale = Mathf.Min(rect.width / 160, rect.height / 60);
            Rect fitted = new Rect(rect.center.x - 80 * scale, rect.center.y - 30 * scale, 160 * scale, 60 * scale);
            Color previous = GUI.color;
            try
            {
                GUI.color = new Color(0, 0, 0, tint.a * .65f);
                GUI.DrawTexture(new Rect(fitted.x, fitted.y + 1.5f, fitted.width, fitted.height), texture);
                GUI.color = tint;
                GUI.DrawTexture(fitted, texture);
            }
            finally { GUI.color = previous; }
        }

        public static Texture2D GetTexture(Kind kind)
        {
            int index = (int)kind;
            if (cache[index] != null) return cache[index];
            var canvas = new Canvas();
            if (kind == Kind.AKM) Rifle(canvas);
            else if (kind == Kind.Beretta) Pistol(canvas);
            else Knife(canvas);
            return cache[index] = canvas.Bake(kind.ToString());
        }

        static void Rifle(Canvas c)
        {
            // Fixed stock, stamped receiver, gas tube and front sight.
            c.P(.85f, 5,24, 15,22, 31,26, 44,26, 44,35, 26,35, 9,43, 5,42);
            c.P(.35f, 6,25, 9,25, 11,40, 8,41);
            c.P(1, 39,21, 47,17, 76,17, 83,21, 98,22, 98,33, 42,33);
            c.P(.72f, 94,23, 113,23, 116,31, 96,33);
            c.P(1, 96,19, 119,19, 119,23, 96,23);
            c.P(.92f, 112,26, 150,26, 153,28, 153,31, 113,31);
            c.P(1, 135,26, 137,14, 142,14, 144,27);
            c.P(.25f, 139,17, 141,17, 142,24, 138,24);
            c.P(.9f, 148,25, 155,25, 155,32, 148,32);
            c.P(1, 82,16, 87,16, 87,23, 82,23);
            // Pistol grip, curved AK magazine and open trigger guard.
            c.P(.85f, 46,31, 56,33, 51,49, 40,47);
            c.P(.35f, 45,37, 49,38, 47,46, 43,45);
            c.P(.9f, 72,31, 83,31, 85,40, 92,49, 87,55, 77,48, 73,40);
            c.L(.38f, 77,35, 79,42, 1.4f); c.L(.38f, 79,42, 86,50, 1.4f);
            c.L(.38f, 81,34, 83,41, 1.2f); c.L(.38f, 83,41, 89,48, 1.2f);
            c.L(.95f, 54,33, 54,39, 1.6f); c.L(.95f, 54,39, 66,40, 1.6f);
            c.L(.95f, 66,40, 70,33, 1.6f); c.L(.8f, 61,33, 59,37, 1.5f);
            // A few broad details remain legible at 128 pixels.
            c.L(.35f, 47,24, 79,24, 2); c.L(1, 52,19, 74,19, 1);
            c.L(.4f, 102,25, 102,30, 1.5f); c.L(.4f, 107,25, 107,30, 1.5f);
            c.L(.6f, 17,27, 30,30, 1.2f);
        }

        static void Pistol(Canvas c)
        {
            // Beretta's open-top slide, exposed barrel and sloping grip.
            c.P(1, 37,14, 42,11, 119,11, 122,14, 122,23, 38,23);
            c.P(.4f, 61,11, 104,11, 104,16, 61,16);
            c.P(.82f, 65,13, 124,13, 126,15, 126,18, 65,18);
            c.P(.82f, 39,23, 118,23, 113,29, 77,29, 68,36, 61,51, 41,51, 47,31, 38,27);
            c.P(.4f, 49,31, 64,32, 59,47, 45,47);
            c.L(.65f, 50,35, 61,36, 1); c.L(.65f, 48,40, 59,41, 1);
            c.P(1, 39,49, 62,49, 63,53, 39,53);
            c.P(.95f, 69,27, 89,27, 91,31, 87,39, 68,39, 66,36, 69,36, 85,36, 88,31, 86,29, 69,29);
            c.L(1, 76,29, 75,33, 1.8f);
            c.P(.9f, 36,15, 33,12, 31,14, 33,20, 39,20);
            c.P(1, 43,8, 48,8, 48,12, 43,12);
            c.P(1, 113,8, 117,8, 117,12, 113,12);
            for (int i = 0; i < 4; i++) c.L(.35f, 43+i*3,17, 42+i*3,21, 1.2f);
            c.L(.35f, 65,25, 102,25, 1.5f);
            c.P(1, 51,33, 54,33, 54,35, 51,35);
            c.P(.75f, 119,19, 122,19, 122,22, 119,22);
        }

        static void Knife(Canvas c)
        {
            // Two separate perforated handles and a clipped blade identify a balisong.
            c.P(.82f, 12,25, 66,22, 72,26, 69,31, 14,34, 11,31);
            c.P(.98f, 13,36, 67,29, 72,33, 69,38, 16,46, 12,43);
            c.P(1, 70,24, 132,23, 152,27, 130,34, 76,34, 70,31);
            c.P(.53f, 78,30, 136,28, 152,27, 130,34, 77,34);
            c.L(.55f, 83,26, 126,26, 1.4f);
            c.L(.3f, 22,28, 57,26, 2.5f);
            c.L(.3f, 23,39, 58,34, 2.5f);
            c.P(.3f, 65,25, 68,25, 68,28, 65,28);
            c.P(.3f, 65,32, 68,32, 68,35, 65,35);
            c.L(.75f, 14,33, 14,38, 2);
        }

        sealed class Canvas
        {
            const int Scale = 6, Width = 160 * Scale, Height = 60 * Scale;
            readonly Color[] pixels = new Color[Width * Height];

            public void L(float shade, float x, float y, float endX, float endY, float thickness)
            {
                Vector2 normal = new Vector2(y - endY, endX - x).normalized * thickness * .5f;
                P(shade, x+normal.x,y+normal.y, endX+normal.x,endY+normal.y,
                    endX-normal.x,endY-normal.y, x-normal.x,y-normal.y);
            }

            public void P(float shade, params float[] points)
            {
                Color color = new Color(shade, shade, shade, 1);
                int count = points.Length / 2;
                float[] intersections = new float[count];
                float minY = 60, maxY = 0;
                for (int i=0; i<count; i++) { minY=Mathf.Min(minY,points[i*2+1]); maxY=Mathf.Max(maxY,points[i*2+1]); }
                for (int y=Mathf.Max(0,Mathf.FloorToInt(minY*Scale)); y<Mathf.Min(Height,Mathf.CeilToInt(maxY*Scale)); y++)
                {
                    float scan = (y + .5f) / Scale;
                    int hits = 0;
                    for (int i=0,j=count-1; i<count; j=i++)
                    {
                        float a=points[i*2+1], b=points[j*2+1];
                        if ((a>scan)==(b>scan)) continue;
                        intersections[hits++]=points[i*2]+(scan-a)/(b-a)*(points[j*2]-points[i*2]);
                    }
                    Array.Sort(intersections,0,hits);
                    for (int i=0; i+1<hits; i+=2)
                        for (int x=Mathf.Max(0,Mathf.CeilToInt(intersections[i]*Scale-.5f)); x<Mathf.Min(Width,Mathf.CeilToInt(intersections[i+1]*Scale-.5f)); x++)
                            pixels[(Height-1-y)*Width+x]=color;
                }
            }

            public Texture2D Bake(string name)
            {
                const int w=Width/2, h=Height/2;
                var output=new Color[w*h];
                for(int y=0;y<h;y++) for(int x=0;x<w;x++)
                {
                    Color sum=pixels[y*2*Width+x*2]+pixels[y*2*Width+x*2+1]
                        +pixels[(y*2+1)*Width+x*2]+pixels[(y*2+1)*Width+x*2+1];
                    // Keep edge RGB unpremultiplied for Unity's GUI alpha blending.
                    output[y*w+x]=sum.a>0 ? new Color(sum.r/sum.a,sum.g/sum.a,sum.b/sum.a,sum.a/4) : Color.clear;
                }
                var texture=new Texture2D(w,h,TextureFormat.RGBA32,true) {
                    name="HUD "+name, filterMode=FilterMode.Trilinear, wrapMode=TextureWrapMode.Clamp,
                    hideFlags=HideFlags.HideAndDontSave };
                texture.SetPixels(output); texture.Apply(true);
                return texture;
            }
        }
    }
}
