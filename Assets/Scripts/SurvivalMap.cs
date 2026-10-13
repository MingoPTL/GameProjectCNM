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
                Color color = Color.Lerp(new Color(.12f, .24f, .18f), new Color(.48f, .49f, .39f), height);
                if (!landscape.UsesOriginalForest && ForestLandscape.IsTrail(wx, wz)) color = new Color(.66f, .59f, .4f);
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
                marker = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                marker.normal.textColor = Color.white;
                compass = new GUIStyle(marker) { fontSize = 14 };
            }
            float radius = ItemRadius;
            Vector2 center = new Vector2(
                Mathf.Clamp(player.transform.position.x, -landscape.Size / 2 + radius, landscape.Size / 2 - radius),
                Mathf.Clamp(player.transform.position.z, -landscape.Size / 2 + radius, landscape.Size / 2 - radius));
            Rect uv = new Rect((center.x - radius) / landscape.Size + .5f, (center.y - radius) / landscape.Size + .5f,
                radius * 2 / landscape.Size, radius * 2 / landscape.Size);
            GUI.DrawTextureWithTexCoords(rect, terrain, uv);
            foreach (LootItem item in LootItem.Items)
            {
                if (item == null || item.kind == LootItem.Kind.Flashlight) continue;
                Vector3 delta = item.transform.position - player.transform.position;
                if (delta.x * delta.x + delta.z * delta.z > ItemRadius * ItemRadius) continue;
                Vector2 p = MapPoint(item.transform.position, rect, center, radius);
                if (p.x < rect.x + 9 || p.x > rect.xMax - 9 || p.y < rect.y + 9 || p.y > rect.yMax - 9) continue;
                string symbol = (item.kind == LootItem.Kind.Gun || item.kind == LootItem.Kind.Rifle) ? "S" : item.kind == LootItem.Kind.Ammo ? "D" : item.kind == LootItem.Kind.Food ? "H" : "P";
                Color color = (item.kind == LootItem.Kind.Gun || item.kind == LootItem.Kind.Rifle) ? Color.yellow : item.kind == LootItem.Kind.Ammo ? new Color(1, .65f, .25f) : item.kind == LootItem.Kind.Food ? new Color(.45f, 1, .5f) : Color.cyan;
                Fill(new Rect(p.x - 8, p.y - 8, 16, 16), new Color(.015f, .025f, .025f, .95f));
                Label(new Rect(p.x - 8, p.y - 9, 16, 18), symbol, color, marker);
            }
            foreach (ForestEnemy enemy in ForestRound.Active.NightDirector.Enemies)
            {
                if (enemy == null || enemy.Health <= 0) continue;
                Vector2 p = MapPoint(enemy.transform.position, rect, center, radius);
                p.x = Mathf.Clamp(p.x, rect.x + 9, rect.xMax - 9);
                p.y = Mathf.Clamp(p.y, rect.y + 9, rect.yMax - 9);
                Fill(new Rect(p.x - 5, p.y - 5, 10, 10), enemy.IsBoss ? new Color(1, .55f, .15f) : new Color(.95f, .18f, .18f));
            }
            Vector2 point = MapPoint(player.transform.position, rect, center, radius);
            Vector3 direction = player.transform.forward;
            Vector2 forward = new Vector2(direction.x, -direction.z).normalized;
            Vector2 right = new Vector2(-forward.y, forward.x);
            Fill(new Rect(point.x - 4, point.y - 4, 8, 8), Color.white);
            Line(point + forward * 12, point - forward * 5 + right * 6);
            Line(point + forward * 12, point - forward * 5 - right * 6);
            Label(new Rect(rect.center.x - 12, rect.y + 2, 24, 20), "N", Color.white, compass);
            Label(new Rect(rect.center.x - 12, rect.yMax - 22, 24, 20), "S", Color.white, compass);
            Label(new Rect(rect.x + 2, rect.center.y - 10, 24, 20), "W", Color.white, compass);
            Label(new Rect(rect.xMax - 26, rect.center.y - 10, 24, 20), "E", Color.white, compass);
        }

        public static Vector2 MapPoint(Vector3 position, Rect rect, Vector2 center, float radius)
        {
            return new Vector2(rect.center.x + (position.x - center.x) / (2 * radius) * rect.width,
                rect.center.y - (position.z - center.y) / (2 * radius) * rect.height);
        }
        static void Fill(Rect rect, Color color)
        { Color previous = GUI.color; GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = previous; }
        static void Label(Rect rect, string value, Color color, GUIStyle style)
        { Color previous = GUI.contentColor; GUI.contentColor = color; GUI.Label(rect, value, style); GUI.contentColor = previous; }
        static void Line(Vector2 a, Vector2 b)
        {
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg, a);
            Fill(new Rect(a.x, a.y - 1.5f, Vector2.Distance(a, b), 3), Color.white);
            GUI.matrix = previous;
        }
        void OnDestroy() { if (terrain != null) Destroy(terrain); }
    }
}
