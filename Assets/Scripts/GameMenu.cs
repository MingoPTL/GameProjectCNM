using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestSurvival
{
    // Owns menu input before player/world Update so a menu click cannot fire a weapon.
    [DefaultExecutionOrder(-100)]
    public class GameMenu : MonoBehaviour
    {
        enum Page { Title, Playing, Pause, Settings, ConfirmReturn, Result, Map }
        Page page = Page.Title, settingsParent;
        ForestRound round;
        static bool startAfterReload;
        public bool IsPlaying => page == Page.Playing;
        GUIStyle heading, title, text, small, button;
        readonly Color ink = new Color(.035f, .055f, .05f, .96f);
        readonly Color muted = new Color(.66f, .74f, .68f);
        readonly Color accent = new Color(.76f, .9f, .56f);
        float width, height;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { startAfterReload = false; }

        void Awake()
        {
            round = GetComponent<ForestRound>();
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
            if (Input.GetKeyDown(KeyCode.M))
            {
                if (IsPlaying && !round.player.InventoryOpen) Show(Page.Map);
                else if (page == Page.Map) Resume();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (IsPlaying)
                {
                    if (round.player.InventoryOpen) round.player.SetInventory(false);
                    else Show(Page.Pause);
                }
                else if (page == Page.Pause || page == Page.Map) Resume();
                else if (page == Page.Settings) CloseSettings();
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
            text = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
            text.normal.textColor = Color.white;
            small = new GUIStyle(text) { fontSize = 14 };
            title = new GUIStyle(text) { fontSize = 32, fontStyle = FontStyle.Bold };
            heading = new GUIStyle(title) { fontSize = 68 };
            button = new GUIStyle(GUI.skin.button) { fontSize = 19, alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(22, 18, 8, 8) };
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
            Fill(rect, primary ? accent : hover ? new Color(.22f, .3f, .25f) : new Color(.12f, .18f, .15f));
            Color old = GUI.backgroundColor; GUI.backgroundColor = Color.clear;
            Color oldText = GUI.contentColor; GUI.contentColor = primary ? ink : Color.white;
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
                Fill(new Rect(0, 0, width, height), new Color(.015f, .035f, .025f, .6f));
                if (page == Page.Map) DrawMap();
                else if (page == Page.Title) DrawTitle();
                else if (page == Page.Settings) DrawSettings();
                else DrawPauseOrResult();
            }
            finally { GUI.matrix = previous; }
        }

        void DrawMap()
        {
            float x = (width - 740) / 2, y = (height - 656) / 2;
            Fill(new Rect(x, y, 740, 656), ink);
            Label(new Rect(x + 24, y + 18, 420, 42), "BAN DO KHU RUNG", title);
            if (Button(new Rect(x + 520, y + 18, 196, 42), "DONG [M / Esc]")) { Resume(); return; }
            round.player.Map.Draw(new Rect(x + 120, y + 76, 500, 500), true);
            Label(new Rect(x + 24, y + 586, 692, 28), "S: Sung   D: Dan   H: Thuc an hoi mau   P: Pin   |   Mui ten: ban", small, accent);
            Label(new Rect(x + 24, y + 616, 692, 24), "N: Bac  E: Dong  S: Nam  W: Tay  |  Chi hien do trong 50 m. Game tam dung.", small, muted);
        }

        void DrawTitle()
        {
            float top = (height - 720) / 2;
            Fill(new Rect(0, 0, 560, height), new Color(.025f, .045f, .035f, .78f));
            Fill(new Rect(80, top + 114, 48, 4), accent);
            Label(new Rect(80, top + 134, 430, 28), "MOT KHU RUNG. MOT DEM SINH TON.", small, accent);
            Label(new Rect(74, top + 170, 470, 170), "FOREST\nSURVIVAL", heading);
            Label(new Rect(80, top + 350, 400, 60), "Tim do tiep te truoc khi troi toi.\nSong sot cho den binh minh.", text, muted);
            if (Button(new Rect(80, top + 434, 380, 54), "CHOI MOI   >", true)) { Resume(); return; }
            if (Button(new Rect(80, top + 502, 380, 50), "CAI DAT")) { OpenSettings(); return; }
            if (Button(new Rect(80, top + 566, 380, 50), "THOAT")) Quit();

            float x = width - 450;
            Fill(new Rect(x, top + 320, 370, 246), ink);
            Label(new Rect(x + 26, top + 343, 320, 24), "ROUND 01  /  DEM DAU TIEN", small, accent);
            Label(new Rect(x + 26, top + 386, 318, 80), "Ban ngay: kham pha, nhat sung, dan va thuc an. Ban dem: giu khoang cach va bao toan sinh luc.");
            Fill(new Rect(x + 26, top + 480, 318, 1), new Color(.25f, .34f, .28f));
            Label(new Rect(x + 26, top + 498, 318, 54), "WASD  Di chuyen    E  Nhat do\nTAB  Tui do             ESC  Tam dung", small, muted);
            Label(new Rect(80, height - 43, 700, 24), "PROTOTYPE   /   ROUND 01", small, muted);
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
            Label(new Rect(x + 36, y + 32, 448, 56), result ? round.finished ? "DA SONG QUA DEM!" : "BAN DA BI HA GUC" : "TAM DUNG", title);
            Label(new Rect(x + 36, y + 105, 448, 60), result ? "Thu mot luot moi va chuan bi tot hon cho dem toi." : "Khu rung se cho ban.\nTiep tuc khi ban san sang.", text, muted);
            if (Button(new Rect(x + 36, y + 194, 448, 54), result ? "CHOI LAI   [Enter]" : "TIEP TUC   [Esc]", true))
            { if (result) Reload(true); else Resume(); return; }
            if (Button(new Rect(x + 36, y + 264, 448, 54), "CAI DAT")) { OpenSettings(); return; }
            if (Button(new Rect(x + 36, y + 334, 448, 54), "VE MENU CHINH"))
            { if (result) Reload(false); else Show(Page.ConfirmReturn); }
        }
    }
}
