using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestSurvival
{
    // Owns menu input before player/world Update so a menu click cannot fire a weapon.
    [DefaultExecutionOrder(-100)]
    public class GameMenu : MonoBehaviour
    {
        enum Page { Title, Playing, Pause, Settings, Credits, ConfirmReturn, Result }
        Page page = Page.Title, settingsParent;
        ForestRound round;
        static bool startAfterReload;
        public bool IsPlaying => page == Page.Playing;
        GUIStyle heading, title, text, small, button;
        GUIStyle wordmark, menuLink, subtitle;
        Texture2D titleBackground;
        Font displayFont, menuFont;
        readonly Color ink = new Color(.035f, .035f, .04f, .96f);
        readonly Color muted = new Color(.66f, .64f, .59f);
        readonly Color accent = new Color(.68f, .12f, .10f);
        readonly Color ivory = new Color(.91f, .87f, .78f);
        float width, height;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { startAfterReload = false; }

        void Awake()
        {
            round = GetComponent<ForestRound>();
            titleBackground = Resources.Load<Texture2D>("Menu/BloodwoodBackground");
            displayFont = Resources.Load<Font>("Menu/BebasNeue-Regular");
            menuFont = Resources.Load<Font>("Menu/NotoSerif-Regular");
            GamePreferences.Load();
            bool play = startAfterReload; startAfterReload = false;
            if (play) Resume();
            else
            {
                Show(Page.Title);
                Vector3 cameraPosition = round.player.transform.position + new Vector3(8, 5, -9);
                round.player.view.transform.SetPositionAndRotation(cameraPosition,
                    Quaternion.LookRotation(round.player.transform.position + new Vector3(0, 2, 16) - cameraPosition));
            }
        }

        void Update()
        {
            if (IsPlaying && !round.player.CanAct) { Show(Page.Result); return; }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (IsPlaying)
                {
                    if (round.player.InventoryOpen) round.player.SetInventory(false);
                    else Show(Page.Pause);
                }
                else if (page == Page.Pause) Resume();
                else if (page == Page.Settings) CloseSettings();
                else if (page == Page.Credits) Show(Page.Title);
                else if (page == Page.ConfirmReturn) Show(Page.Pause);
                return;
            }
            if (page == Page.Result && Input.GetKeyDown(KeyCode.Return)) Reload(true);
            // Unity/OS can release the cursor on focus loss without an Escape key event.
            if (IsPlaying && !round.player.InventoryOpen && Cursor.lockState != CursorLockMode.Locked)
                Show(Page.Pause);
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && round != null && IsPlaying) Show(Page.Pause);
        }

        void Show(Page next)
        {
            page = next;
            Time.timeScale = IsPlaying ? 1 : 0;
            round.player.SetMenuPaused(!IsPlaying);
        }

        public void Resume() { Show(Page.Playing); }

        void OpenSettings()
        {
            settingsParent = page;
            Show(Page.Settings);
        }

        void CloseSettings()
        {
            GamePreferences.Save();
            Show(settingsParent);
        }

        void Reload(bool play)
        {
            GamePreferences.Save();
            startAfterReload = play;
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }

        void Quit()
        {
            GamePreferences.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnApplicationQuit() { GamePreferences.Save(); }
        void OnDestroy() { Time.timeScale = 1; }

        void Styles()
        {
            if (text != null) return;
            text = new GUIStyle(GUI.skin.label) { font = menuFont, fontSize = 18, wordWrap = true };
            text.normal.textColor = Color.white;
            small = new GUIStyle(text) { fontSize = 14 };
            title = new GUIStyle(text) { fontSize = 32, fontStyle = FontStyle.Bold };
            heading = new GUIStyle(title) { fontSize = 48, wordWrap = false };
            button = new GUIStyle(GUI.skin.button) { fontSize = 19, alignment = TextAnchor.MiddleLeft,
                font = menuFont,
                padding = new RectOffset(22, 18, 8, 8) };
            wordmark = new GUIStyle(text) { font = displayFont, fontSize = 100, wordWrap = false,
                alignment = TextAnchor.MiddleCenter, padding = new RectOffset(0, 0, 0, 0) };
            menuLink = new GUIStyle(text) { fontSize = 23, wordWrap = false,
                alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0) };
            subtitle = new GUIStyle(menuLink) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        }

        void Fill(Rect rect, Color color)
        {
            Color old = GUI.color; GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = old;
        }

        void Label(Rect rect, string value, GUIStyle style = null, Color? color = null)
        {
            Color old = GUI.color; GUI.color = color ?? Color.white;
            GUI.Label(rect, value, style ?? text); GUI.color = old;
        }

        bool Button(Rect rect, string value, bool primary = false)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            Fill(rect, primary ? accent : hover ? new Color(.22f, .19f, .14f) : new Color(.09f, .085f, .075f));
            BloodwoodUI.Frame(rect, hover, false);
            Color old = GUI.backgroundColor; GUI.backgroundColor = Color.clear;
            Color oldText = GUI.contentColor; GUI.contentColor = primary ? ivory : Color.white;
            bool pressed = GUI.Button(rect, value, button);
            GUI.backgroundColor = old; GUI.contentColor = oldText;
            return pressed;
        }

        void OnGUI()
        {
            if (IsPlaying || round == null) return;
            Styles();
            float scale = Mathf.Max(.1f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
            width = Screen.width / scale; height = Screen.height / scale;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            try
            {
                if (page == Page.Title || page == Page.Credits || (page == Page.Settings && settingsParent == Page.Title))
                {
                    Fill(new Rect(0, 0, width, height), Color.black);
                    GUI.DrawTexture(new Rect((width - 1280) / 2, (height - 720) / 2, 1280, 720),
                        titleBackground != null ? titleBackground : Texture2D.blackTexture, ScaleMode.StretchToFill);
                }
                if (page == Page.Title) { DrawTitle(); return; }
                Fill(new Rect(0, 0, width, height), new Color(.015f, .017f, .02f, .65f));
                if (page == Page.Settings) DrawSettings();
                else if (page == Page.Credits) DrawCredits();
                else DrawPauseOrResult();
            }
            finally { GUI.matrix = previous; }
        }

        void DrawTitle()
        {
            float x = (width - 1280) / 2, top = (height - 720) / 2;
            // Fixed 16:9 artwork coordinates keep the lettering aligned with the tree at every resolution.
            Rect logo = new Rect(x + 96, top + 192, 320, 100);
            wordmark.fontSize = 100;
            while (wordmark.fontSize > 32 && wordmark.CalcSize(new GUIContent("BLOODWOOD")).x > logo.width)
                wordmark.fontSize--;
            Label(new Rect(logo.x + 2, logo.y + 3, logo.width, logo.height), "BLOODWOOD", wordmark, Color.black);
            Label(logo, "BLOODWOOD", wordmark, ivory);
            Label(new Rect(x + 106, top + 294, 300, 36), "S  U  R  V  I  V  A  L", subtitle, ivory);
            if (TitleLink(new Rect(x + 102, top + 359, 310, 48), "CHƠI MỚI", true)) { Resume(); return; }
            if (TitleLink(new Rect(x + 102, top + 413, 310, 48), "CÀI ĐẶT")) { OpenSettings(); return; }
            if (TitleLink(new Rect(x + 102, top + 467, 310, 48), "GIỚI THIỆU")) { Show(Page.Credits); return; }
            if (TitleLink(new Rect(x + 102, top + 521, 310, 48), "THOÁT")) Quit();
            Fill(new Rect(x + 103, top + 618, 260, 1), new Color(.45f, .40f, .32f, .45f));
            Label(new Rect(x + 103, top + 630, 320, 28), "ĐÊM 1  •  RỪNG HUYẾT MỘC", small, muted);
        }

        bool TitleLink(Rect rect, string value, bool primary = false)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            GUI.SetNextControlName(value);
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            bool selected = hover || GUI.GetNameOfFocusedControl() == value;
            if (primary || selected) Fill(new Rect(rect.x, rect.y + 8, 3, rect.height - 16), accent);
            Label(new Rect(rect.x + 18, rect.y, rect.width - 18, rect.height), value, menuLink,
                primary || selected ? ivory : muted);
            return pressed;
        }

        void DrawCredits()
        {
            float x = (width - 640) / 2, y = (height - 470) / 2;
            Fill(new Rect(x, y, 640, 470), ink);
            Fill(new Rect(x, y, 4, 470), accent);
            Label(new Rect(x + 36, y + 28, 560, 50), "GIỚI THIỆU", title, ivory);
            Label(new Rect(x + 36, y + 98, 568, 240),
                "BLOODWOOD SURVIVAL\n\nTìm chìa khóa trong căn nhà để thắng sớm, hoặc vượt qua ba đợt quái và hạ BossNai để sống qua Đêm 1.\n\nFont: Bebas Neue và Noto Serif (SIL Open Font License).\nẢnh nền menu: concept tạo bằng AI cho project.", text, ivory);
            if (Button(new Rect(x + 36, y + 374, 568, 52), "QUAY LẠI   [Esc]", true)) Show(Page.Title);
        }

        void DrawSettings()
        {
            float x = (width - 640) / 2, y = (height - 470) / 2;
            Fill(new Rect(x, y, 640, 470), ink);
            Fill(new Rect(x, y, 4, 470), accent);
            Label(new Rect(x + 36, y + 28, 560, 50), "CAI DAT", title);
            Label(new Rect(x + 36, y + 95, 560, 30), "Am luong tong                         " + Mathf.RoundToInt(GamePreferences.Volume * 100) + "%");
            float volume = GUI.HorizontalSlider(new Rect(x + 40, y + 145, 556, 26), GamePreferences.Volume, 0, 1);
            Label(new Rect(x + 36, y + 193, 560, 30), "Do nhay chuot                          " + GamePreferences.Sensitivity.ToString("0.00") + "x");
            float sensitivity = GUI.HorizontalSlider(new Rect(x + 40, y + 242, 556, 26), GamePreferences.Sensitivity, .25f, 3f);
            GamePreferences.Set(volume, sensitivity);
            Label(new Rect(x + 36, y + 292, 560, 48), "Cai dat duoc luu tren may nay khi quay lai.\nDo nhay ap dung cho ca nhin thuong va ngam ban.", small, muted);
            if (Button(new Rect(x + 36, y + 374, 262, 52), "MAC DINH")) GamePreferences.Set(1, 1);
            if (Button(new Rect(x + 314, y + 374, 290, 52), "LUU & QUAY LAI   [Esc]", true)) CloseSettings();
        }

        void DrawPauseOrResult()
        {
            float x = (width - 520) / 2, y = (height - 450) / 2;
            Fill(new Rect(x, y, 520, 450), ink);
            Fill(new Rect(x, y, 4, 450), accent);
            if (page == Page.ConfirmReturn)
            {
                Label(new Rect(x + 36, y + 36, 450, 50), "VE MENU CHINH?", title);
                Label(new Rect(x + 36, y + 112, 442, 95), "Luot choi hien tai se ket thuc. Tien do luot choi chua duoc luu.", text, muted);
                if (Button(new Rect(x + 36, y + 242, 448, 54), "O LAI   [Esc]", true)) Show(Page.Pause);
                if (Button(new Rect(x + 36, y + 312, 448, 54), "KET THUC LUOT & VE MENU")) Reload(false);
                return;
            }
            bool result = page == Page.Result;
            Label(new Rect(x + 36, y + 32, 448, 56), result ? round.finished ? (round.WonWithFragment ? "DA LAY MANH CHIA!" : "DA SONG QUA DEM 1!") : "BAN DA BI HA GUC" : "TAM DUNG", title);
            Label(new Rect(x + 36, y + 105, 448, 60), result ? (round.finished ? (round.WonWithFragment ? "Da mo tu va lay manh chia.\nHoan thanh ban choi Dem 1." : "Boss Nai da bi ha. Binh minh da toi.\nHoan thanh ban choi Dem 1.") : "Thu mot luot moi va chuan bi tot hon cho dem toi.") : "Khu rung se cho ban.\nTiep tuc khi ban san sang.", text, muted);
            if (Button(new Rect(x + 36, y + 194, 448, 54), result ? "CHOI LAI   [Enter]" : "TIEP TUC   [Esc]", true))
            { if (result) Reload(true); else Resume(); return; }
            if (Button(new Rect(x + 36, y + 264, 448, 54), "CAI DAT")) { OpenSettings(); return; }
            if (Button(new Rect(x + 36, y + 334, 448, 54), "VE MENU CHINH"))
            { if (result) Reload(false); else Show(Page.ConfirmReturn); }
        }
    }
}
