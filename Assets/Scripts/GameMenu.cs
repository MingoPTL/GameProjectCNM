using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestSurvival
{
    // Owns menu input before player/world Update so a menu click cannot fire a weapon.
    [DefaultExecutionOrder(-100)]
    public class GameMenu : MonoBehaviour
    {
        enum Page { Title, Playing, Pause, Settings, Skins, Credits, ConfirmReturn, Result, Intro, Ending }
        BloodwoodIntro intro;
        Page page = Page.Title, settingsParent;
        Page skinsParent;
        SkinPreview skinPreview;
        int skinIndex;
        string skinMessage;
        ForestRound round;
        static bool startAfterReload;
        public bool IsPlaying => page == Page.Playing;
        public bool ShowingResult => page == Page.Result;
        GUIStyle heading, title, text, small, button;
        GUIStyle wordmark, menuLink, subtitle;
        Texture2D titleBackground;
        Material titleBackgroundMaterial;
        RenderTexture animatedTitleBackground;
        Font displayFont, menuFont;
        readonly Color ink = new Color(.035f, .035f, .04f, .96f);
        readonly Color muted = new Color(.66f, .64f, .59f);
        readonly Color accent = new Color(.68f, .12f, .10f);
        readonly Color ivory = new Color(.91f, .87f, .78f);
        float width, height;
        static readonly int AnimationTime = Shader.PropertyToID("_AnimationTime");
        bool ShowsTitleBackground => page == Page.Title || page == Page.Credits
            || (page == Page.Settings && settingsParent == Page.Title)
            || (page == Page.Skins && skinsParent == Page.Title);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { startAfterReload = false; }

        void Awake()
        {
            round = GetComponent<ForestRound>();
            titleBackground = Resources.Load<Texture2D>("Menu/BloodwoodBackground");
            Shader backgroundShader = Resources.Load<Shader>("Menu/AnimatedTitleBackground");
            if (titleBackground != null && backgroundShader != null && backgroundShader.isSupported)
                titleBackgroundMaterial = new Material(backgroundShader);
            displayFont = Resources.Load<Font>("Menu/BebasNeue-Regular");
            menuFont = Resources.Load<Font>("Menu/NotoSerif-Regular");
            GamePreferences.Load();
            bool play = startAfterReload; startAfterReload = false;
            if (play) Resume();
            else
            {
                Show(Page.Title);
                if (round.player == null) Debug.Log("Mobile title ready");
                if (round.player != null)
                {
                    Vector3 cameraPosition = round.player.transform.position + new Vector3(8, 5, -9);
                    round.player.view.transform.SetPositionAndRotation(cameraPosition,
                        Quaternion.LookRotation(round.player.transform.position + new Vector3(0, 2, 16) - cameraPosition));
                }
            }
        }

        void Update()
        {
            bool guestsPlay = lan != null && lan.PlayingAsGuest;
            if (guestsPlay) GameplayInput.Sample(lan.GuestControlsActive, null, lan.UsingLiveControls);
            else GameplayInput.Sample(IsPlaying && !round.player.InventoryOpen &&
                (round.Expedition == null || !round.Expedition.Writing), round.player);
            if (guestsPlay) return;
            if (page == Page.Intro || page == Page.Ending) return; // Intro owns Escape hold, camera and input.
            if (IsPlaying && round.Expedition != null && round.Expedition.Rescued)
            {
                Show(Page.Ending);
                var ending = new GameObject("Blackthorn extraction").AddComponent<BloodwoodEnding>();
                ending.transform.SetParent(transform, false);
                ending.Play(round, () => Show(Page.Result));
                return;
            }
            if (IsPlaying && !round.player.CanAct) { Show(Page.Result); return; }
            if(IsPlaying&&round.Expedition!=null&&round.Expedition.Writing){if(Input.GetKeyDown(KeyCode.Escape))round.Expedition.CloseRadio();return;}
            if (GameplayInput.Down(KeyCode.Escape))
            {
                if (IsPlaying)
                {
                    if (round.player.InventoryOpen) round.player.SetInventory(false);
                    else Show(Page.Pause);
                }
                else if (page == Page.Pause) Resume();
                else if (page == Page.Settings) CloseSettings();
                else if (page == Page.Skins) CloseSkins();
                else if (page == Page.Credits) Show(Page.Title);
                else if (page == Page.ConfirmReturn) Show(Page.Pause);
                return;
            }
            if (page == Page.Result && Input.GetKeyDown(KeyCode.Return)) Reload(true);
            // Unity/OS can release the cursor on focus loss without an Escape key event.
            if (IsPlaying && !round.player.InventoryOpen && !GameplayInput.Captured)
                Show(Page.Pause);
        }

        void OnApplicationFocus(bool focused)
        {
            if(round!=null&&round.Expedition!=null&&round.Expedition.Writing)return;
            if (!focused && round != null && IsPlaying) Show(Page.Pause);
        }

        void LateUpdate()
        {
            if (!ShowsTitleBackground || titleBackgroundMaterial == null || GameplayInput.Mobile) return;
            if (animatedTitleBackground == null)
            {
                animatedTitleBackground = new RenderTexture(titleBackground.width, titleBackground.height, 0)
                {
                    name = "Animated title background",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
            }

            titleBackgroundMaterial.SetFloat(AnimationTime, Time.unscaledTime);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(titleBackground, animatedTitleBackground, titleBackgroundMaterial);
            RenderTexture.active = previous;
        }

        void Show(Page next)
        {
            if (page == Page.Skins && next != Page.Skins) { skinPreview?.Dispose(); skinPreview = null; }
            page = next;
            if (!ShowsTitleBackground && animatedTitleBackground != null)
            {
                Destroy(animatedTitleBackground);
                animatedTitleBackground = null;
            }
            Time.timeScale = IsPlaying ? 1 : 0;
            if (round.player != null) round.player.SetMenuPaused(!IsPlaying);
        }

        public void Resume()
        {
            round.PrepareWorld();
            Show(Page.Playing);
            round.GetComponent<MissionControl>()?.Begin();
        }

        public bool TryBeginEndingPreview()
        {
            if (page != Page.Title) return false;
            if (round.player == null && round.crashSiteOpening)
            {
                round.PrepareWorld();
                round.Expedition?.Build();
            }
            if (round.Expedition == null || !round.Expedition.TryEnterEndingCheckpoint()) return false;
            Resume();
            return true;
        }

        public void BeginIntro()
        {
            if (page != Page.Title) return;
            round.PrepareWorld();
            Show(Page.Intro);
            if (intro == null) intro = gameObject.AddComponent<BloodwoodIntro>();
            intro.Play(round, Resume);
        }

        public void OpenSkins()
        {
            if (page != Page.Title && page != Page.Pause) return;
            skinsParent = page;
            string current = CurrentSkin;
            skinIndex = 0;
            for (int i = 0; i < CharacterSkins.All.Count; i++) if (CharacterSkins.All[i].Id == current) skinIndex = i;
            skinMessage = "";
            Show(Page.Skins);
            skinPreview = new SkinPreview(); skinPreview.Show(CharacterSkins.All[skinIndex]);
        }
        void CloseSkins() { Show(skinsParent); }
        void SelectSkin(int index)
        {
            skinIndex = (index + CharacterSkins.All.Count) % CharacterSkins.All.Count;
            skinMessage = ""; skinPreview.Show(CharacterSkins.All[skinIndex]);
        }
        public bool ApplySkin(string id)
        {
            if (page != Page.Skins) return false;
            var choice = CharacterSkins.Find(id);
            if (round.player != null && !round.player.GetComponent<PlayerAppearance>().Apply(choice)) return false;
            CharacterSkins.Save(choice); skinMessage = "Appearance saved."; return true;
        }

        string CurrentSkin => round.player != null
            ? round.player.GetComponent<PlayerAppearance>().CurrentId
            : CharacterSkins.Selected.Id;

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
        void OnDestroy()
        {
            skinPreview?.Dispose();
            Destroy(animatedTitleBackground);
            Destroy(titleBackgroundMaterial);
            Time.timeScale = 1;
        }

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
            GUI.Label(rect, GameLanguage.Text(value), style ?? text); GUI.color = old;
        }

        bool Button(Rect rect, string value, bool primary = false)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            Fill(rect, primary ? accent : hover ? new Color(.22f, .19f, .14f) : new Color(.09f, .085f, .075f));
            BloodwoodUI.Frame(rect, hover, false);
            Color old = GUI.backgroundColor; GUI.backgroundColor = Color.clear;
            Color oldText = GUI.contentColor; GUI.contentColor = primary ? ivory : Color.white;
            bool pressed = GUI.Button(rect, GameLanguage.Text(value), button);
            GUI.backgroundColor = old; GUI.contentColor = oldText;
            return pressed;
        }

        void OnGUI()
        {
            if (lan != null && lan.PlayingAsGuest) return;
            if (IsPlaying || page == Page.Intro || page == Page.Ending || round == null) return;
            Styles();
            float scale = Mathf.Max(.1f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
            width = Screen.width / scale; height = Screen.height / scale;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            try
            {
                if (ShowsTitleBackground)
                {
                    Fill(new Rect(0, 0, width, height), Color.black);
                    Texture background = animatedTitleBackground;
                    if (background == null || !animatedTitleBackground.IsCreated()) background = titleBackground;
                    GUI.DrawTexture(new Rect((width - 1280) / 2, (height - 720) / 2, 1280, 720),
                        background != null ? background : Texture2D.blackTexture, ScaleMode.StretchToFill);
                }
                if (page == Page.Title) { if (lan != null && lan.Open) lan.DrawLobby(width,height); else DrawTitle(); return; }
                Fill(new Rect(0, 0, width, height), new Color(.015f, .017f, .02f, .65f));
                if (page == Page.Settings) DrawSettings();
                else if (page == Page.Skins) DrawSkins();
                else if (page == Page.Credits) DrawCredits();
                else DrawPauseOrResult();
            }
            finally { GUI.matrix = previous; }
        }

        LanCoop lan;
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
            if (TitleLink(new Rect(x + 102, top + 359, 310, 48), "NEW GAME", true)) { BeginIntro(); return; }
            if (TitleLink(new Rect(x + 102, top + 409, 310, 44), "APPEARANCE")) { OpenSkins(); return; }
            if (TitleLink(new Rect(x + 102, top + 457, 310, 44), "SETTINGS")) { OpenSettings(); return; }
            if (TitleLink(new Rect(x + 102, top + 505, 310, 44), "ABOUT")) { Show(Page.Credits); return; }
            bool hasCamera = Application.CanStreamedLevelBeLoaded(B17MarkerViewer.SceneName);
            if (hasCamera && TitleLink(new Rect(x + 102, top + 553, 400, 38),
                GameLanguage.Choose("B-17 CAMERA AR", "CAMERA AR B-17")))
            {
                Time.timeScale = 1;
                SceneManager.LoadScene(B17MarkerViewer.SceneName);
                return;
            }
            if (!hasCamera && TitleLink(new Rect(x + 102, top + 553, 310, 44), "QUIT")) Quit();
            if (TitleLink(new Rect(x + 102, top + 594, 340, 29), "LAN CO-OP")) {
                if(lan==null)lan=gameObject.AddComponent<LanCoop>();
                lan.OpenLobby(); return;
            }
            Fill(new Rect(x + 103, top + 618, 260, 1), new Color(.45f, .40f, .32f, .45f));
            if ((round.Expedition?.Ready == true || (round.player == null && round.crashSiteOpening)) &&
                TitleLink(new Rect(x + 102, top + 624, 340, 44), GameLanguage.Choose("PREVIEW ENDING", "XEM THỬ ĐOẠN KẾT")))
            {
                TryBeginEndingPreview();
                return;
            }
            Label(new Rect(x + 103, top + 676, 320, 28), "NIGHT 1  /  OPERATION BLACKTHORN", small, muted);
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
            Label(new Rect(x + 36, y + 28, 560, 50), "ABOUT", title, ivory);
            Label(new Rect(x + 36, y + 98, 568, 240),
                "BLOODWOOD SURVIVAL\n\nBale survives a military transport crash en route to rescue his sister at Blackthorn B-17. Salvage the wreck, survive three waves and defeat the first-night boss.\n\nFonts: Bebas Neue and Noto Serif (SIL OFL). Menu artwork: AI-generated project concept. Intro voices: temporary Windows Speech readings.", text, ivory);
            if (Button(new Rect(x + 36, y + 374, 568, 52), "BACK   [Esc]", true)) Show(Page.Title);
        }

        void DrawSkins()
        {
            float x = (width - 960) / 2, y = (height - 610) / 2;
            Fill(new Rect(x, y, 960, 610), ink);
            Fill(new Rect(x, y, 4, 610), accent);
            Label(new Rect(x + 34, y + 22, 500, 52), "APPEARANCE", title, ivory);
            Label(new Rect(x + 36, y + 81, 380, 58), "Choose your appearance in Bloodwood Forest.", text, muted);
            var choice = CharacterSkins.All[skinIndex];
            Label(new Rect(x + 36, y + 166, 370, 68), choice.Name, title, ivory);
            Label(new Rect(x + 36, y + 246, 370, 104), choice.Description, text, muted);
            bool equipped = CurrentSkin == choice.Id;
            Label(new Rect(x + 36, y + 359, 370, 30), equipped ? "EQUIPPED" : "NOT EQUIPPED", small, ivory);
            Label(new Rect(x + 36, y + 391, 370, 38), "Saved locally. Appearance does not change your combat stats.", small, muted);
            if (!string.IsNullOrEmpty(skinMessage)) Label(new Rect(x + 36, y + 437, 370, 26), skinMessage, small, ivory);
            if (skinPreview?.Texture != null)
                GUI.DrawTexture(new Rect(x + 450, y + 28, 474, 494), skinPreview.Texture, ScaleMode.ScaleToFit);
            if (Button(new Rect(x + 450, y + 536, 92, 44), "↶")) skinPreview.Rotate(-30);
            if (Button(new Rect(x + 832, y + 536, 92, 44), "↷")) skinPreview.Rotate(30);
            Label(new Rect(x + 555, y + 543, 260, 28), (skinIndex + 1) + " / " + CharacterSkins.All.Count, subtitle, muted);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && CharacterSkins.All.Count > 1;
            if (Button(new Rect(x + 36, y + 468, 175, 44), "< PREVIOUS")) SelectSkin(skinIndex - 1);
            if (Button(new Rect(x + 223, y + 468, 183, 44), "NEXT >")) SelectSkin(skinIndex + 1);
            GUI.enabled = enabled && !equipped;
            if (Button(new Rect(x + 36, y + 532, 175, 48), equipped ? "SELECTED" : "EQUIP", true))
            { if (!ApplySkin(choice.Id)) skinMessage = "Could not change appearance. Try again."; }
            GUI.enabled = enabled;
            if (Button(new Rect(x + 223, y + 532, 183, 48), "BACK")) CloseSkins();
        }

        void DrawSettings()
        {
            float x = (width - 640) / 2, y = (height - 570) / 2;
            Fill(new Rect(x, y, 640, 570), ink);
            Fill(new Rect(x, y, 4, 570), accent);
            Label(new Rect(x + 36, y + 28, 560, 50), "SETTINGS", title);
            Label(new Rect(x + 36, y + 95, 560, 30), "Master volume                         " + Mathf.RoundToInt(GamePreferences.Volume * 100) + "%");
            float volume = GUI.HorizontalSlider(new Rect(x + 40, y + 145, 556, 26), GamePreferences.Volume, 0, 1);
            Label(new Rect(x + 36, y + 193, 560, 30), "Mouse sensitivity                       " + GamePreferences.Sensitivity.ToString("0.00") + "x");
            float sensitivity = GUI.HorizontalSlider(new Rect(x + 40, y + 242, 556, 26), GamePreferences.Sensitivity, .25f, 3f);
            GamePreferences.Set(volume, sensitivity);
            Label(new Rect(x + 36, y + 286, 560, 30), "Language / Ngôn ngữ");
            if (Button(new Rect(x + 36, y + 326, 270, 44), "English", !GameLanguage.Vietnamese)) GameLanguage.SetVietnamese(false);
            if (Button(new Rect(x + 318, y + 326, 286, 44), "Tiếng Việt", GameLanguage.Vietnamese)) GameLanguage.SetVietnamese(true);
            Label(new Rect(x + 36, y + 386, 560, 66), "Interface and subtitles change immediately. Spoken dialogue: English.\nSettings are saved on this device.", small, muted);
            if (Button(new Rect(x + 36, y + 484, 262, 52), "DEFAULTS")) { GamePreferences.Set(1, 1); GameLanguage.SetVietnamese(false); }
            if (Button(new Rect(x + 314, y + 484, 290, 52), "SAVE & BACK   [Esc]", true)) CloseSettings();
        }

        void DrawPauseOrResult()
        {
            float x = (width - 520) / 2, y = (height - 450) / 2;
            Fill(new Rect(x, y, 520, 450), ink);
            Fill(new Rect(x, y, 4, 450), accent);
            if (page == Page.ConfirmReturn)
            {
                Label(new Rect(x + 36, y + 36, 450, 50), "RETURN TO TITLE?", title);
                Label(new Rect(x + 36, y + 112, 442, 95), "This run will end. Current run progress has not been saved.", text, muted);
                if (Button(new Rect(x + 36, y + 242, 448, 54), "STAY   [Esc]", true)) Show(Page.Pause);
                if (Button(new Rect(x + 36, y + 312, 448, 54), "END RUN & RETURN")) Reload(false);
                return;
            }
            bool result = page == Page.Result;
            Label(new Rect(x + 36, y + 32, 448, 56), result && round.Expedition!=null && round.Expedition.Rescued ? GameLanguage.Choose("EMMA RESCUED","ĐÃ CỨU EMMA") : result ? round.finished ? (round.WonWithFragment ? "FRAGMENT RECOVERED!" : "NIGHT 1 SURVIVED!") : "YOU HAVE FALLEN" : "PAUSED", title);
            Label(new Rect(x + 36, y + 105, 448, 60), result && round.Expedition!=null && round.Expedition.Rescued ? GameLanguage.Choose("Extraction confirmed. Bale and Emma made it out together.","Đã sơ tán. Bale và Emma đã cùng thoát khỏi khu rừng.") : result ? (round.finished ? (round.WonWithFragment ? "Secured locker opened. Fragment recovered.\nNight 1 demo complete." : round.NightDirector.BossName + " defeated. Dawn has arrived.\nNight 1 demo complete.") : "Try again. Prepare for the next night.") : "The forest can wait.\nResume when you are ready.", text, muted);
            if (Button(new Rect(x + 36, y + 194, 448, 54), result ? "RETRY   [Enter]" : "RESUME   [Esc]", true))
            { if (result) Reload(true); else Resume(); return; }
            if (!result && Button(new Rect(x + 36, y + 256, 448, 48), "APPEARANCE")) { OpenSkins(); return; }
            if (Button(new Rect(x + 36, y + (result ? 264 : 312), 448, 48), "SETTINGS")) { OpenSettings(); return; }
            if (Button(new Rect(x + 36, y + (result ? 334 : 368), 448, 48), "RETURN TO TITLE"))
            { if (result) Reload(false); else Show(Page.ConfirmReturn); }
        }
    }
}
