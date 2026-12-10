using UnityEngine;

namespace ForestSurvival
{
    internal static class LanSupportHud
    {
        static GUIStyle label, centered, ammoStyle;

        static string L(string en, string vi) => GameLanguage.Choose(en, vi);

        public static void Draw(string status, bool live, byte phase, byte baleHealth, byte stamina,
            int magazine, byte reload, byte bossPercent, bool paused)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label)
                {
                    font = Resources.Load<Font>("Menu/NotoSerif-Regular"),
                    normal = { textColor = BloodwoodUI.Ivory }
                };
                centered = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
                ammoStyle = new GUIStyle(label) { font = Resources.Load<Font>("Menu/BebasNeue-Regular") };
            }
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / 960f, safe.height / 540f);
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.xMin, Screen.height - safe.yMax), Quaternion.identity, Vector3.one * scale);
            float width = safe.width / scale;
            try
            {
                label.fontSize = 15;
                centered.fontSize = 16;
                ammoStyle.fontSize = 31;
                if (live)
                {
                    BloodwoodUI.Frame(new Rect(14, 13, 190, 108));
                    GUI.Label(new Rect(26, 19, 172, 22), L("Bale's health  ", "Máu của Bale  ") + baleHealth, label);
                    BloodwoodUI.Bar(new Rect(30, 47, 154, 7), baleHealth / 100f, BloodwoodUI.Red);
                    BloodwoodUI.Bar(new Rect(30, 61, 154, 5), stamina / 100f, BloodwoodUI.Stamina);
                    GUI.Label(new Rect(26, 73, 120, 40), $"{magazine:00} / {LanLiveStream.MagazineSize}", ammoStyle);
                    if (reload <= 100)
                        BloodwoodUI.Bar(new Rect(30, 111, 154, 3), reload / 100f, BloodwoodUI.Amber);
                }
                GUI.Label(new Rect(width / 2 - 170, 13, 340, 28), status, centered);
                if (live)
                {
                    string objective = (FirstNightDirector.Phase)phase switch
                    {
                        FirstNightDirector.Phase.Day => L("Prepare at the wreck", "Chuẩn bị ở xác máy bay"),
                        FirstNightDirector.Phase.Waves => L("Fight the incoming waves", "Chống các đợt tấn công"),
                        FirstNightDirector.Phase.Boss => L("Defeat the boss", "Hạ boss"),
                        _ => L("Stay with Bale", "Đi cùng Bale")
                    };
                    GUI.Label(new Rect(width / 2 - 170, 40, 340, 26), objective, centered);
                }
                if (bossPercent <= 100)
                {
                    GUI.Label(new Rect(width / 2 - 110, 66, 220, 24), L("BOSS", "BOSS"), centered);
                    BloodwoodUI.Bar(new Rect(width / 2 - 96, 92, 192, 6), bossPercent / 100f, BloodwoodUI.Red);
                }
                if (!paused)
                {
                    var center = new Vector2((Screen.width / 2f - safe.xMin) / scale,
                        (safe.yMax - Screen.height / 2f) / scale);
                    BloodwoodUI.Fill(new Rect(center.x - 5, center.y, 11, 1), BloodwoodUI.Ivory);
                    BloodwoodUI.Fill(new Rect(center.x, center.y - 5, 1, 11), BloodwoodUI.Ivory);
                }
            }
            finally { GUI.matrix = previous; }
        }
    }
}
