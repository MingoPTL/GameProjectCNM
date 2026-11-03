using UnityEngine;

namespace ForestSurvival
{
    public class SurvivalMap : MonoBehaviour
    {
        public const float ItemRadius = 50f;
        Survivor player;
        Texture2D terrain;
        GUIStyle marker, compass;
        void Awake() { player = GetComponent<Survivor>(); }

        void BuildTerrain(ForestLandscape landscape)
        {
            const int resolution = 256;
            terrain = new Texture2D(resolution, resolution, TextureFormat.RGB24, false);
            terrain.name = "Local terrain map"; terrain.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[resolution * resolution];
            for (int y = 0; y < resolution; y++) for (int x = 0; x < resolution; x++)
            {
                float wx = ((x + .5f) / resolution - .5f) * landscape.Size;
                float wz = ((y + .5f) / resolution - .5f) * landscape.Size;
                float height = Mathf.InverseLerp(-6, 40, landscape.Height(wx, wz));
                Color color = Color.Lerp(new Color(.12f, .145f, .13f), new Color(.34f, .32f, .25f), height);
                if (!landscape.UsesOriginalForest && ForestLandscape.IsTrail(wx, wz)) color = new Color(.49f, .43f, .31f);
                if (Mathf.Abs(wx) > landscape.PlayLimit || Mathf.Abs(wz) > landscape.PlayLimit) color *= .55f;
                pixels[y * resolution + x] = color;
            }
            terrain.SetPixels(pixels); terrain.Apply(false, true);
        }

        public void Draw(Rect rect)
        {
            ForestLandscape landscape = ForestRound.Active.Landscape;
            if (terrain == null) BuildTerrain(landscape);
            if (marker == null)
            {
                marker = new GUIStyle(GUI.skin.label) { font = Resources.Load<Font>("Menu/NotoSerif-Regular"), fontSize = 10, alignment = TextAnchor.MiddleCenter };
                marker.normal.textColor = Color.white;
                compass = new GUIStyle(marker) { fontSize = 12 };
            }
            float radius = ItemRadius;
            Vector2 center = new Vector2(
                Mathf.Clamp(player.transform.position.x, -landscape.Size / 2 + radius, landscape.Size / 2 - radius),
                Mathf.Clamp(player.transform.position.z, -landscape.Size / 2 + radius, landscape.Size / 2 - radius));
            Rect uv = new Rect((center.x - radius) / landscape.Size + .5f, (center.y - radius) / landscape.Size + .5f,
                radius * 2 / landscape.Size, radius * 2 / landscape.Size);
            GUI.DrawTextureWithTexCoords(rect, terrain, uv);
            // A restrained grid keeps bearings readable without competing with the world view.
            for (int i = 1; i < 4; i++)
            {
                Color grid = new Color(.67f, .61f, .46f, .09f);
                Fill(new Rect(rect.x + rect.width * i / 4, rect.y, 1, rect.height), grid);
                Fill(new Rect(rect.x, rect.y + rect.height * i / 4, rect.width, 1), grid);
            }
            foreach (LootItem item in LootItem.Items)
            {
                if (item == null || item.kind == LootItem.Kind.Flashlight) continue;
                Vector3 delta = item.transform.position - player.transform.position;
                if (delta.x * delta.x + delta.z * delta.z > ItemRadius * ItemRadius) continue;
                Vector2 p = MapPoint(item.transform.position, rect, center, radius);
                if (p.x < rect.x + 9 || p.x > rect.xMax - 9 || p.y < rect.y + 9 || p.y > rect.yMax - 9) continue;
                string symbol = item.kind == LootItem.Kind.Knife ? "K" : (item.kind == LootItem.Kind.Gun || item.kind == LootItem.Kind.Rifle) ? "S" : item.kind == LootItem.Kind.Ammo ? "D" : item.kind == LootItem.Kind.Food ? "H" : "P";
                Color color = (item.kind == LootItem.Kind.Gun || item.kind == LootItem.Kind.Rifle || item.kind == LootItem.Kind.Knife) ? BloodwoodUI.Amber : item.kind == LootItem.Kind.Ammo ? new Color(.76f, .65f, .43f) : item.kind == LootItem.Kind.Food ? BloodwoodUI.Ivory : new Color(.61f, .7f, .69f);
                Fill(new Rect(p.x - 7, p.y - 7, 14, 14), BloodwoodUI.Ink);
                Label(new Rect(p.x - 8, p.y - 9, 16, 18), symbol, color, marker);
            }
            foreach (var enemy in ForestRound.Active.NightDirector.MapEnemies)
            {
                DrawEnemy(enemy.position, enemy.isBoss, rect, center, radius);
            }
            Label(new Rect(rect.center.x - 12, rect.y + 2, 24, 20), "N", BloodwoodUI.Amber, compass);
            Label(new Rect(rect.center.x - 12, rect.yMax - 22, 24, 20), "S", BloodwoodUI.Muted, compass);
            Label(new Rect(rect.x + 2, rect.center.y - 10, 24, 20), "W", BloodwoodUI.Muted, compass);
            Label(new Rect(rect.xMax - 26, rect.center.y - 10, 24, 20), "E", BloodwoodUI.Muted, compass);
            // Keep the home landmark above supplies, and the player's heading above all markers.
            if (ForestRound.Active.Cabin != null) DrawHome(rect, center, radius, ForestRound.Active.Cabin.transform.position);
            DrawPlayerMarker(MapPoint(player.transform.position, rect, center, radius), player.transform.eulerAngles.y);
        }

        static void DrawEnemy(Vector3 position, bool boss, Rect rect, Vector2 center, float radius)
        {
            Vector2 p = MapPoint(position, rect, center, radius);
            p.x = Mathf.Clamp(p.x, rect.x + 9, rect.xMax - 9);
            p.y = Mathf.Clamp(p.y, rect.y + 9, rect.yMax - 9);
            BloodwoodUI.Diamond(p, boss ? 10 : 6, boss ? BloodwoodUI.Amber : new Color(.9f, .23f, .16f));
        }

        static void DrawPlayerMarker(Vector2 point, float heading)
        {
            Matrix4x4 previous = GUI.matrix;
            // A round position dot with a short pointed nose, following body facing rather than TPS orbit.
            GUIUtility.RotateAroundPivot(heading, point);
            Color outline = new Color(.015f, .017f, .018f, 1);
            for (int row = 0; row < 10; row++)
            {
                float half = (row + 1) * .55f;
                Fill(new Rect(point.x - half, point.y - 13 + row, half * 2, 1), outline);
            }
            for (int row = 0; row < 8; row++)
            {
                float half = (row + 1) * .5f;
                Fill(new Rect(point.x - half, point.y - 11 + row, half * 2, 1), BloodwoodUI.Ivory);
            }
            Disc(point, 6, outline);
            Disc(point, 4.5f, BloodwoodUI.Ivory);
            GUI.matrix = previous;
        }

        static void Disc(Vector2 center, float radius, Color color)
        {
            for (int row = Mathf.FloorToInt(-radius); row < Mathf.CeilToInt(radius); row++)
            {
                float y = row + .5f;
                float half = Mathf.Sqrt(Mathf.Max(0, radius * radius - y * y));
                Fill(new Rect(center.x - half, center.y + row, half * 2, 1), color);
            }
        }

        void DrawHome(Rect rect, Vector2 center, float radius, Vector3 home)
        {
            Vector2 point = WaypointPoint(home, player.transform.position, rect, center, radius, out bool outside);
            Fill(new Rect(point.x - 18, point.y - 12, 36, outside ? 24 : 34), BloodwoodUI.Ink);
            if (outside)
            {
                Vector2 direction = (MapPoint(home, rect, center, radius) - point).normalized;
                Vector2 side = new Vector2(-direction.y, direction.x);
                Vector2 tip = point + direction * 19;
                BloodwoodUI.Line(tip, tip - direction * 5 + side * 4, BloodwoodUI.Amber, 2);
                BloodwoodUI.Line(tip, tip - direction * 5 - side * 4, BloodwoodUI.Amber, 2);
            }
            Color color = BloodwoodUI.Amber;
            BloodwoodUI.Line(point + new Vector2(-9, -1), point + new Vector2(0, -8), color, 2);
            BloodwoodUI.Line(point + new Vector2(0, -8), point + new Vector2(9, -1), color, 2);
            BloodwoodUI.Line(point + new Vector2(-6, -1), point + new Vector2(-6, 6), color, 2);
            BloodwoodUI.Line(point + new Vector2(6, -1), point + new Vector2(6, 6), color, 2);
            BloodwoodUI.Line(point + new Vector2(-6, 6), point + new Vector2(6, 6), color, 2);
            Fill(new Rect(point.x - 1, point.y + 1, 3, 5), color);
            if (!outside) Label(new Rect(point.x - 55, point.y + 7, 110, 15), "WRECK", color, marker);
        }

        // Intersect the bearing from the player's actual map point with the inset map edge.
        // The map center shifts near the forest boundary, so clamping axes independently gives a false bearing.
        public static Vector2 WaypointPoint(Vector3 destination, Vector3 playerPosition, Rect rect, Vector2 center, float radius, out bool outside)
        {
            Vector2 target = MapPoint(destination, rect, center, radius);
            Rect bounds = new Rect(rect.x + 22, rect.y + 22, rect.width - 44, rect.height - 44);
            outside = target.x < bounds.x || target.x > bounds.xMax || target.y < bounds.y || target.y > bounds.yMax;
            if (!outside) return target;
            Vector2 origin = MapPoint(playerPosition, rect, center, radius);
            origin.x = Mathf.Clamp(origin.x, bounds.x, bounds.xMax);
            origin.y = Mathf.Clamp(origin.y, bounds.y, bounds.yMax);
            Vector2 delta = target - origin;
            float t = 1;
            if (target.x < bounds.x) t = Mathf.Min(t, (bounds.x - origin.x) / delta.x);
            else if (target.x > bounds.xMax) t = Mathf.Min(t, (bounds.xMax - origin.x) / delta.x);
            if (target.y < bounds.y) t = Mathf.Min(t, (bounds.y - origin.y) / delta.y);
            else if (target.y > bounds.yMax) t = Mathf.Min(t, (bounds.yMax - origin.y) / delta.y);
            return origin + delta * t;
        }

        public static Vector2 MapPoint(Vector3 position, Rect rect, Vector2 center, float radius)
        {
            return new Vector2(rect.center.x + (position.x - center.x) / (2 * radius) * rect.width,
                rect.center.y - (position.z - center.y) / (2 * radius) * rect.height);
        }
        static void Fill(Rect rect, Color color)
        { Color previous = GUI.color; GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = previous; }
        static void Label(Rect rect, string value, Color color, GUIStyle style)
        { Color previous = GUI.contentColor; GUI.contentColor = color; GUI.Label(rect, GameLanguage.Text(value), style); GUI.contentColor = previous; }
        void OnDestroy() { if (terrain != null) Destroy(terrain); }
    }
}
