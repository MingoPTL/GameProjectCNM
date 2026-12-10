using System.Collections.Generic;
using UnityEngine;

namespace ForestSurvival
{
    internal static class GameplayInput
    {
        const int MoveTouch = -1, LookTouch = -2, IgnoredTouch = -3;
        const int FireButton = 0, AimButton = 1, UseButton = 2, JumpButton = 3, ReloadButton = 4;
        const int FirstExtra = 5, PauseButton = 15, MoreButton = 16, RunButton = 17;
        static readonly KeyCode[] Actions = {
            KeyCode.Mouse0, KeyCode.Mouse1, KeyCode.E, KeyCode.Space, KeyCode.R,
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.F, KeyCode.Q, KeyCode.Tab,
            KeyCode.B, KeyCode.C, KeyCode.V, KeyCode.T, KeyCode.Escape, KeyCode.None, KeyCode.LeftShift
        };
        static readonly string[] English = {
            "Fire", "Aim", "Use", "Jump", "Reload", "Rifle", "Pistol", "Knife", "Light",
            "Heal", "Bag", "Battery", "Crouch", "View", "Radio", "Pause", "More", "Run"
        };
        static readonly string[] Vietnamese = {
            "Bắn", "Ngắm", "Dùng", "Nhảy", "Nạp", "Súng dài", "Súng lục", "Dao", "Đèn",
            "Hồi máu", "Túi đồ", "Pin", "Cúi", "Góc nhìn", "Radio", "Dừng", "Thêm", "Chạy"
        };

        static readonly Dictionary<int, int> fingers = new Dictionary<int, int>();
        static readonly HashSet<KeyCode> held = new HashSet<KeyCode>(), pressed = new HashSet<KeyCode>();
        static readonly Rect[] buttons = new Rect[Actions.Length];
        static GUIStyle buttonStyle;
        static Rect moveArea, extrasPanel;
        static Vector2 move, look, moveOrigin;
        static bool moveHeld, showExtras, aimToggled, runToggled;
        static float unit;

        public static bool Mobile => Application.isMobilePlatform;
        public static bool Captured => Mobile || Cursor.lockState == CursorLockMode.Locked;
        public static bool Down(KeyCode key) => Mobile && pressed.Contains(key) || Input.GetKeyDown(key);
        public static bool Held(KeyCode key) => (Mobile && (held.Contains(key) || key == KeyCode.LeftShift && runToggled)) || Input.GetKey(key);
        public static bool Fire => Mobile ? held.Contains(KeyCode.Mouse0) : Input.GetMouseButton(0);
        public static bool FireDown => Mobile ? pressed.Contains(KeyCode.Mouse0) : Input.GetMouseButtonDown(0);
        public static bool Aim => Mobile ? aimToggled : Input.GetMouseButton(1);
        public static bool AimDown => Mobile ? pressed.Contains(KeyCode.Mouse1) : Input.GetMouseButtonDown(1);
        public static Vector2 Look => Mobile ? look : new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        public static Vector2 Move => Mobile ? move : new Vector2(
            (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0),
            (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ConfigureMobile()
        {
            if (!Mobile) return;
            Application.targetFrameRate = 30;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.antiAliasing = 0;
        }

        public static void Sample(bool active, Survivor player, bool supportControls = false)
        {
            if (!Mobile) return;
            held.Clear();
            pressed.Clear();
            move = look = Vector2.zero;
            if (!active)
            {
                fingers.Clear();
                moveHeld = false;
                showExtras = false;
                aimToggled = false;
                runToggled = false;
                return;
            }

            Layout(supportControls);
            if (!supportControls && (player == null || !player.GunEquipped)) aimToggled = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    if (fingers.TryGetValue(touch.fingerId, out int released) && released == MoveTouch) moveHeld = false;
                    fingers.Remove(touch.fingerId);
                    continue;
                }

                Vector2 point = new Vector2(touch.position.x, Screen.height - touch.position.y);
                if (touch.phase == TouchPhase.Began)
                {
                    int action = FindButton(point, player, supportControls);
                    if (action == MoreButton)
                    {
                        showExtras = !showExtras;
                        continue;
                    }
                    if (action == RunButton)
                    {
                        runToggled = !runToggled;
                        continue;
                    }
                    if (action == AimButton && (supportControls || player?.GunEquipped == true)) aimToggled = !aimToggled;
                    if (action >= FirstExtra && action < PauseButton)
                    {
                        showExtras = false;
                        if (action <= FirstExtra + 2) aimToggled = false;
                    }
                    if (showExtras && extrasPanel.Contains(point) && action == IgnoredTouch) continue;
                    if (action == IgnoredTouch && moveArea.Contains(point) && !moveHeld)
                    {
                        action = MoveTouch;
                        moveHeld = true;
                        moveOrigin = point;
                    }
                    else if (action == IgnoredTouch && point.x >= moveArea.xMax && !fingers.ContainsValue(LookTouch))
                    {
                        action = LookTouch;
                    }
                    fingers[touch.fingerId] = action;
                    if (action >= 0) pressed.Add(Actions[action]);
                }

                if (!fingers.TryGetValue(touch.fingerId, out int current)) continue;
                if (current >= 0) held.Add(Actions[current]);
                else if (current == MoveTouch)
                    move = Vector2.ClampMagnitude(new Vector2(point.x - moveOrigin.x, moveOrigin.y - point.y) / (50f * unit), 1f);
                else if (current == LookTouch && touch.phase == TouchPhase.Moved)
                    look = touch.deltaPosition / unit * .16f;
            }
        }

        static bool Visible(int index, Survivor player, bool supportControls)
        {
            if (player == null)
                return index == FireButton || index == PauseButton || supportControls &&
                    (index == AimButton || index == JumpButton || index == ReloadButton || index == RunButton || index == LightButton);
            if (index == AimButton) return player.GunEquipped || player.KnifeEquipped;
            if (index == ReloadButton) return player.GunEquipped;
            return index < FirstExtra || index >= PauseButton || showExtras;
        }

        static int FindButton(Vector2 point, Survivor player, bool supportControls)
        {
            for (int i = 0; i < buttons.Length; i++)
                if (Visible(i, player, supportControls) && buttons[i].Contains(point)) return i;
            return IgnoredTouch;
        }

        const int LightButton = FirstExtra + 3;

        static void Layout(bool supportControls = false)
        {
            Rect safe = Screen.safeArea;
            unit = Mathf.Min(safe.width / 900f, safe.height / 540f);
            float left = safe.xMin, right = safe.xMax, top = Screen.height - safe.yMax, bottom = Screen.height - safe.yMin;
            moveArea = new Rect(left, bottom - 180 * unit, 185 * unit, 180 * unit);
            buttons[FireButton] = new Rect(right - 104 * unit, bottom - 112 * unit, 84 * unit, 84 * unit);
            buttons[AimButton] = new Rect(right - 91 * unit, bottom - 178 * unit, 68 * unit, 48 * unit);
            buttons[UseButton] = new Rect(right - 183 * unit, bottom - 124 * unit, 66 * unit, 52 * unit);
            buttons[JumpButton] = new Rect(right - 183 * unit, bottom - 62 * unit, 66 * unit, 46 * unit);
            buttons[ReloadButton] = new Rect(right - 179 * unit, bottom - 178 * unit, 62 * unit, 44 * unit);
            buttons[PauseButton] = new Rect(right - 80 * unit, top + 12 * unit, 65 * unit, 40 * unit);
            buttons[MoreButton] = new Rect(left + 18 * unit, bottom - 230 * unit, 69 * unit, 38 * unit);
            buttons[RunButton] = new Rect(left + 96 * unit, bottom - 230 * unit, 69 * unit, 38 * unit);
            extrasPanel = new Rect(left + 16 * unit, bottom - 408 * unit, 355 * unit, 170 * unit);
            for (int i = FirstExtra; i < PauseButton; i++)
            {
                int index = i - FirstExtra;
                buttons[i] = new Rect(extrasPanel.x + (8 + (index % 4) * 86) * unit,
                    extrasPanel.y + (8 + (index / 4) * 52) * unit, 80 * unit, 44 * unit);
            }
            if (supportControls) buttons[LightButton] = new Rect(right - 183 * unit, bottom - 124 * unit, 66 * unit, 52 * unit);
        }

        public static void Draw(Survivor player, bool supportControls = false, bool supportLightOn = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            Layout(supportControls);
            if (buttonStyle == null)
            {
                buttonStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }
            buttonStyle.fontSize = Mathf.RoundToInt(15 * unit);
            string[] labels = GameLanguage.Choose("en", "vi") == "en" ? English : Vietnamese;
            if (showExtras && player != null) BloodwoodUI.Fill(extrasPanel, new Color(.038f, .038f, .04f, .9f));
            for (int i = 0; i < buttons.Length; i++)
            {
                if (!Visible(i, player, supportControls)) continue;
                bool active = held.Contains(Actions[i]) || i == AimButton && aimToggled || i == MoreButton && showExtras ||
                    i == RunButton && runToggled || supportControls && i == LightButton && supportLightOn;
                Color background = active ? new Color(.45f, .22f, .12f, .85f) : new Color(.06f, .06f, .07f, i == FireButton ? .66f : .46f);
                BloodwoodUI.Fill(buttons[i], background);
                BloodwoodUI.Fill(new Rect(buttons[i].x, buttons[i].yMax - 1, buttons[i].width, 1), new Color(.8f, .7f, .55f, .55f));
                string label = i == AimButton && player != null && player.KnifeEquipped ? GameLanguage.Choose("Parry", "Đỡ") : labels[i];
                GUI.Label(buttons[i], label, buttonStyle);
            }
            Vector2 center = moveHeld ? moveOrigin : new Vector2(moveArea.center.x, moveArea.center.y);
            DrawStick(center, 51 * unit, new Color(.06f, .06f, .07f, .48f));
            center += new Vector2(move.x, -move.y) * (33 * unit);
            DrawStick(center, 20 * unit, new Color(.86f, .81f, .73f, .68f));
        }

        static void DrawStick(Vector2 center, float radius, Color color)
        {
            Rect rect = new Rect(center.x - radius, center.y - radius, 2 * radius, 2 * radius);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, Vector4.zero,
                new Vector4(radius, radius, radius, radius));
        }
    }
}
