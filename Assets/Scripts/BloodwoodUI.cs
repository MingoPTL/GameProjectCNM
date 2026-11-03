using UnityEngine;

namespace ForestSurvival
{
    // Code-drawn ornaments and icons stay sharp at every HUD scale; no external UI assets.
    public static class BloodwoodUI
    {
        public static readonly Color Ink = new Color(.035f, .038f, .04f, .88f);
        public static readonly Color Ivory = new Color(.91f, .87f, .78f);
        public static readonly Color Muted = new Color(.67f, .64f, .57f);
        public static readonly Color Brass = new Color(.48f, .42f, .31f);
        public static readonly Color Red = new Color(.63f, .13f, .11f);
        public static readonly Color Amber = new Color(.8f, .61f, .33f);
        public static readonly Color Stamina = new Color(.36f, .5f, .24f);

        public static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = previous;
        }

        public static void Line(Vector2 a, Vector2 b, Color color, float thickness = 1)
        {
            Matrix4x4 previous = GUI.matrix;
            // Compose in HUD-local coordinates; RotateAroundPivot mixes the scaled GUI pivot space.
            GUI.matrix = previous * Matrix4x4.TRS(new Vector3(a.x,a.y,0),
                Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg),Vector3.one);
            Fill(new Rect(0, -thickness * .5f, Vector2.Distance(a, b), thickness), color);
            GUI.matrix = previous;
        }

        public static void Diamond(Vector2 center, float radius, Color color)
        {
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = previous * Matrix4x4.TRS(new Vector3(center.x,center.y,0),Quaternion.Euler(0,0,45),Vector3.one);
            Fill(new Rect(-radius * .5f, -radius * .5f, radius, radius), color);
            GUI.matrix = previous;
        }

        public static void Frame(Rect rect, bool selected = false, bool background = true)
        {
            if (background) Fill(rect, Ink);
            Color edge = selected ? Amber : Brass;
            float x = rect.x, y = rect.y, r = rect.xMax, b = rect.yMax, cut = 6;
            Line(new Vector2(x + cut, y), new Vector2(r - cut, y), edge);
            Line(new Vector2(x + cut, b), new Vector2(r - cut, b), edge);
            Line(new Vector2(x, y + cut), new Vector2(x, b - cut), edge);
            Line(new Vector2(r, y + cut), new Vector2(r, b - cut), edge);
            Line(new Vector2(x, y + cut), new Vector2(x + cut, y), edge);
            Line(new Vector2(r - cut, y), new Vector2(r, y + cut), edge);
            Line(new Vector2(x, b - cut), new Vector2(x + cut, b), edge);
            Line(new Vector2(r - cut, b), new Vector2(r, b - cut), edge);
            if (selected) Fill(new Rect(x + 10, b - 3, rect.width - 20, 2), Red);
        }

        public static void Bar(Rect rect, float fraction, Color color)
        {
            Fill(new Rect(rect.x - 2, rect.y - 2, rect.width + 4, rect.height + 4), new Color(.015f, .017f, .018f, .95f));
            Fill(new Rect(rect.x - 1, rect.y - 1, rect.width + 2, rect.height + 2), Brass);
            Fill(rect, new Color(.1f, .075f, .067f));
            float filled = Mathf.Clamp01(fraction) * rect.width;
            if (filled > 0)
            {
                Fill(new Rect(rect.x, rect.y, filled, rect.height), color);
                Fill(new Rect(rect.x, rect.y, filled, 2), Color.Lerp(color, Ivory, .28f));
                Fill(new Rect(rect.x, rect.yMax - 2, filled, 2), new Color(0, 0, 0, .22f));
            }
            Diamond(new Vector2(rect.x - 5, rect.center.y), 4, Brass);
            Diamond(new Vector2(rect.xMax + 5, rect.center.y), 4, Brass);
        }

        public static void Antlers(Rect rect)
        {
            System.Action<float, float, float, float> stroke = (x, y, a, b) =>
                Line(new Vector2(rect.x + x * rect.width, rect.y + y * rect.height), new Vector2(rect.x + a * rect.width, rect.y + b * rect.height), Ivory, 1.6f);
            stroke(.5f, .85f, .5f, .58f);
            stroke(.5f, .68f, .28f, .45f); stroke(.28f, .45f, .16f, .12f);
            stroke(.28f, .45f, .06f, .31f); stroke(.22f, .29f, .34f, .14f);
            stroke(.5f, .68f, .72f, .45f); stroke(.72f, .45f, .84f, .12f);
            stroke(.72f, .45f, .94f, .31f); stroke(.78f, .29f, .66f, .14f);
            Diamond(new Vector2(rect.center.x, rect.y + rect.height * .84f), 6, Red);
        }

        public static void SupplyIcon(Rect rect, SupplyKind kind)
        {
            Color color = kind == SupplyKind.Food ? Ivory : kind == SupplyKind.Ammo ? Amber : Muted;
            if (kind == SupplyKind.Food)
            {
                Matrix4x4 previous = GUI.matrix;
                GUI.matrix=previous*Matrix4x4.Translate(rect.center)*Matrix4x4.Rotate(Quaternion.Euler(0,0,35))*Matrix4x4.Translate(-rect.center);
                Fill(new Rect(rect.center.x - 4, rect.y + rect.height * .25f, 8, rect.height * .43f), color);
                Fill(new Rect(rect.center.x - 1, rect.y + 2, 2, rect.height * .25f), color);
                Fill(new Rect(rect.center.x - 6, rect.y + 2, 12, 2), color);
                Fill(new Rect(rect.center.x - 7, rect.y + rect.height * .25f, 14, 2), color);
                Fill(new Rect(rect.center.x - .5f, rect.y + rect.height * .68f, 1, rect.height * .27f), color);
                GUI.matrix = previous;
            }
            else if (kind == SupplyKind.Ammo)
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = rect.x + rect.width * (.12f + i * .28f);
                    Fill(new Rect(x, rect.y + rect.height * .28f, rect.width * .17f, rect.height * .56f), color);
                    Line(new Vector2(x, rect.y + rect.height * .28f), new Vector2(x + rect.width * .085f, rect.y + rect.height * .12f), color, 2);
                    Line(new Vector2(x + rect.width * .17f, rect.y + rect.height * .28f), new Vector2(x + rect.width * .085f, rect.y + rect.height * .12f), color, 2);
                }
            }
            else
            {
                Rect cell = new Rect(rect.x + rect.width * .24f, rect.y + rect.height * .2f, rect.width * .52f, rect.height * .66f);
                Frame(cell, false, false);
                Fill(new Rect(rect.x + rect.width * .39f, rect.y + rect.height * .1f, rect.width * .22f, rect.height * .1f), color);
                Fill(new Rect(rect.center.x - 1, rect.center.y - 6, 2, 12), color);
                Fill(new Rect(rect.center.x - 6, rect.center.y - 1, 12, 2), color);
            }
        }

        public static void KnifeIcon(Rect rect, Color color)
        {
            Vector2 grip = new Vector2(rect.x + rect.width * .24f, rect.center.y + 4);
            Vector2 guard = new Vector2(rect.x + rect.width * .48f, rect.center.y);
            Vector2 tip = new Vector2(rect.x + rect.width * .88f, rect.center.y - 8);
            Line(grip, guard, color, 8);
            Line(guard + new Vector2(0,-8), guard + new Vector2(0,8), color, 2);
            Line(guard, tip, color, 5); Line(guard + new Vector2(0,-4), tip, color, 2);
        }

        public static void WeaponIcon(Rect rect, bool rifle, Color color)
        {
            // Silhouettes, drawn in a 120 x 48 design space.
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = previous * Matrix4x4.TRS(new Vector3(rect.x, rect.y, 0), Quaternion.identity, new Vector3(rect.width / 120, rect.height / 48, 1));
            if (rifle)
            {
                Fill(new Rect(29, 14, 51, 12), color); Fill(new Rect(78, 17, 34, 5), color);
                Fill(new Rect(111, 13, 4, 12), color); Fill(new Rect(76, 9, 5, 7), color);
                Line(new Vector2(7, 21), new Vector2(30, 19), color, 8);
                Line(new Vector2(8, 21), new Vector2(5, 32), color, 4);
                Line(new Vector2(37, 24), new Vector2(33, 39), color, 8);
                Line(new Vector2(59, 25), new Vector2(64, 39), color, 10);
                Line(new Vector2(64, 39), new Vector2(74, 42), color, 8);
                Fill(new Rect(42, 9, 10, 5), color);
            }
            else
            {
                Fill(new Rect(29, 12, 68, 12), color); Fill(new Rect(93, 15, 7, 7), color);
                Line(new Vector2(44, 24), new Vector2(36, 43), color, 14);
                Line(new Vector2(53, 25), new Vector2(64, 25), color, 2);
                Line(new Vector2(64, 25), new Vector2(60, 33), color, 2);
                Line(new Vector2(60, 33), new Vector2(46, 33), color, 2);
                Fill(new Rect(33, 8, 5, 4), color); Fill(new Rect(89, 8, 4, 4), color);
            }
            GUI.matrix = previous;
        }
    }
}
