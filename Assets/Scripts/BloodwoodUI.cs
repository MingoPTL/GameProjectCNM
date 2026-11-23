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
        static readonly Texture2D[] salvageIcons = new Texture2D[(int)LootItem.Kind.Knife + 1];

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
            LootItem.Kind loot = kind == SupplyKind.Ammo ? LootItem.Kind.Ammo : kind == SupplyKind.Food ? LootItem.Kind.Food : LootItem.Kind.Battery;
            if (SalvageIcon(rect, loot)) return;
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

        internal static bool SalvageIcon(Rect rect, LootItem.Kind kind)
        {
            string key = LootItem.SalvageKey(kind);
            if (key == null) return false;

            ref Texture2D texture = ref salvageIcons[(int)kind];
            if (texture == null) texture = Resources.Load<Texture2D>("Salvage/" + key + "Icon");
            if (texture == null) return false;
            if (Event.current.type == EventType.Repaint)
            {
                Color previous = GUI.color;
                GUI.color = Color.white;
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);
                GUI.color = previous;
            }
            return true;
        }

        public static void KnifeIcon(Rect rect, Color color)
        {
            WeaponHudIcons.Draw(rect, WeaponHudIcons.Kind.ButterflyKnife, color);
        }

        public static void WeaponIcon(Rect rect, bool rifle, Color color)
        {
            WeaponHudIcons.Draw(rect, rifle ? WeaponHudIcons.Kind.AKM : WeaponHudIcons.Kind.Beretta, color);
        }
    }
}
