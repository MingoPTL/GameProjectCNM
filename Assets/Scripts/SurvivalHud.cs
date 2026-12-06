using UnityEngine;

namespace ForestSurvival
{
    public class SurvivalHud : MonoBehaviour
    {
        Survivor player;
        int selected = -1, dragging = -1;
        GUIStyle text, title, small, tiny, number, centered, right, centerSmall;
        float width, height, scale;
        Texture2D edgeVignette;
        readonly System.Collections.Generic.List<Rect> worldLabelRects = new System.Collections.Generic.List<Rect>(3);
        static Color Ivory => BloodwoodUI.Ivory;
        static Color Muted => BloodwoodUI.Muted;
        static Color Brass => BloodwoodUI.Brass;
        static Color Red => BloodwoodUI.Red;
        static Color Amber => BloodwoodUI.Amber;
        void Awake() { player = GetComponent<Survivor>(); }
        public static string SupplyName(SupplyKind kind) => kind == SupplyKind.Ammo ? "RESERVE AMMO" : kind == SupplyKind.Food ? "MED INJECTOR" : "BATTERY";

        void Styles()
        {
            if (text != null) return;
            Font serif = Resources.Load<Font>("Menu/NotoSerif-Regular");
            Font display = Resources.Load<Font>("Menu/BebasNeue-Regular");
            text = new GUIStyle(GUI.skin.label) { font = serif, fontSize = 15, wordWrap = true, padding = new RectOffset(0, 0, 0, 0) };
            text.normal.textColor = Color.white;
            small = new GUIStyle(text) { fontSize = 12 };
            tiny = new GUIStyle(text) { fontSize = 11 };
            title = new GUIStyle(text) { fontSize = 24 };
            number = new GUIStyle(text) { font = display, fontSize = 40, wordWrap = false };
            centered = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter };
            centerSmall = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            right = new GUIStyle(small) { alignment = TextAnchor.UpperRight };
        }
        static void Fill(Rect rect, Color color) { BloodwoodUI.Fill(rect, color); }
        void Label(Rect rect, string value, GUIStyle style = null, Color? color = null)
        {
            value = GameLanguage.Text(value);
            GUIStyle font = style ?? text;
            Color previous = GUI.contentColor;
            GUI.contentColor = new Color(0, 0, 0, .9f * (color ?? Ivory).a);
            GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), value, font);
            GUI.contentColor = color ?? Ivory; GUI.Label(rect, value, font);
            GUI.contentColor = previous;
        }
        bool Button(Rect rect, string value)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            BloodwoodUI.Frame(rect, hover);
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            Label(rect, value, centerSmall, hover ? Ivory : Muted);
            return clicked;
        }
        void OnGUI()
        {
            if (player == null || ForestRound.Active == null) return;
            if (!ForestRound.Active.IsPlaying || (ForestRound.Active.Expedition!=null && ForestRound.Active.Expedition.Writing)) { dragging = -1; return; }
            bool mobile = GameplayInput.Mobile;
            if (mobile && !player.InventoryOpen && Event.current.type != EventType.Repaint) return;
            Styles();
            scale = Mathf.Max(.1f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
            width = Screen.width / scale; height = Screen.height / scale;
            Matrix4x4 previous = GUI.matrix; GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            try
            {
                if(player.DamageFlash>0)DrawEdgeFlash(new Color(.85f,.035f,.015f,player.DamageFlash*.32f));
                if(player.PoisonFlash>0)DrawEdgeFlash(new Color(.27f,.9f,.06f,player.PoisonFlash*.24f));
                if (player.InventoryOpen && player.CanAct) DrawInventory();
                else
                {
                    dragging = -1;
                    if (mobile) DrawMobileHud(); else DrawHud();
                    if (player.CanAct && GameplayInput.Captured) DrawWorldLabels();
                }
                if (Time.unscaledTime < player.notificationUntil)
                {
                    // Clear of the equipment cluster, reticle, and boss health bar.
                    Rect toast = mobile ? new Rect(width / 2 - 180, height - 188, 360, 37)
                        : new Rect(width / 2 - 220, height - 230, 440, 64);
                    Fill(toast, BloodwoodUI.Ink);
                    if (mobile) Label(toast, player.notification, centerSmall);
                    else
                    {
                        Fill(new Rect(toast.x + 30, toast.y, toast.width - 60, 1), Brass);
                        Label(new Rect(toast.x + 16, toast.y + 7, toast.width - 32, 50), player.notification, centerSmall);
                    }
                }
            }
            finally { GUI.matrix = previous; }
            if (mobile && player.CanAct && !player.InventoryOpen) GameplayInput.Draw(player);
        }
        void DrawEdgeFlash(Color color)
        {
            if(edgeVignette==null)
            {
                const int size=128;edgeVignette=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Damage edge fade",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
                var pixels=new Color[size*size];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                {float edge=Mathf.Max(Mathf.Abs(x/(float)(size-1)*2-1),Mathf.Abs(y/(float)(size-1)*2-1));pixels[y*size+x]=new Color(1,1,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1,edge)));}
                edgeVignette.SetPixels(pixels);edgeVignette.Apply(false,true);
            }
            Color old=GUI.color;GUI.color=color;GUI.DrawTexture(new Rect(0,0,width,height),edgeVignette);GUI.color=old;
        }
        void OnDestroy(){if(edgeVignette!=null)Destroy(edgeVignette);}

        void DrawMobileHud()
        {
            Rect safe = Screen.safeArea;
            float x = safe.xMin / scale + 20f;
            float y = (Screen.height - safe.yMax) / scale + 18f;
            float rightEdge = safe.xMax / scale - 20f;
            FloorStatus(out string phase, out string objective);
            Label(new Rect(x, y, 185, 22), GameLanguage.Choose("HP ", "Máu ") + Mathf.CeilToInt(player.health), small);
            BloodwoodUI.Bar(new Rect(x, y + 25, 172, 8), player.health / 100, Red);
            BloodwoodUI.Bar(new Rect(x, y + 38, 172, 5), player.stamina.Fraction, player.stamina.Exhausted ? Amber : BloodwoodUI.Stamina);
            if (player.GunEquipped)
                Label(new Rect(x, y + 48, 200, 26), player.WeaponName + "  " + player.Magazine + " / " + player.ammo, text);
            else if (player.KnifeEquipped) Label(new Rect(x, y + 48, 180, 26), player.WeaponName, text);
            if (player.Reloading || player.GunDrawing || player.Healing)
            {
                float progress = player.Reloading ? player.ReloadProgress : player.GunDrawing ? player.GunDrawProgress : player.HealingProgress;
                BloodwoodUI.Bar(new Rect(x, y + 80, 160, 4), progress, Amber);
            }
            Label(new Rect(width / 2 - 160, y, 320, 22), phase, centered);
            Label(new Rect(width / 2 - 212, y + 26, 424, 34), objective, centerSmall, Muted);
            Rect map = new Rect(rightEdge - 116, y + 62, 116, 116);
            BloodwoodUI.Frame(new Rect(map.x - 3, map.y - 3, map.width + 6, map.height + 6));
            player.Map.Draw(map);
            DrawBoss(ForestRound.Active, true);
        }

        void FloorStatus(out string phase, out string objective)
        {
            ForestRound round = ForestRound.Active;
            FirstNightDirector night = round.NightDirector;
            switch (night.CurrentPhase)
            {
                case FirstNightDirector.Phase.Day:
                    int seconds = Mathf.CeilToInt(round.SecondsLeft);
                    phase = GameLanguage.Choose("Prepare", "Chuẩn bị") + $"  {seconds / 60:00}:{seconds % 60:00}";
                    objective = GameLanguage.Choose("Collect supplies at the wreck", "Tìm tiếp tế ở xác máy bay");
                    break;
                case FirstNightDirector.Phase.Waves:
                    phase = GameLanguage.Choose("Wave ", "Đợt ") + night.WaveNumber + " / " + night.WaveCount;
                    objective = night.AliveCount + GameLanguage.Choose(" hostiles", " quái còn lại");
                    break;
                case FirstNightDirector.Phase.Boss:
                    phase = GameLanguage.Text(night.IsSpiderBoss ? "SPIDER BOSS" : "ANTLERED BOSS");
                    objective = GameLanguage.Choose("Defeat the boss", "Hạ boss");
                    break;
                default:
                    phase = GameLanguage.Choose("Dawn", "Bình minh");
                    objective = "";
                    break;
            }
            if (round.Expedition != null && (round.Expedition.Inside || round.Expedition.RestoredRelays > 0 || night.CurrentPhase == FirstNightDirector.Phase.Dawn))
                objective = round.Expedition.MobileObjective;
        }

        void DrawHud()
        {
            ForestRound round = ForestRound.Active;
            FirstNightDirector night = round.NightDirector;
            DrawVitals(); DrawEquipment(); DrawMapAndObjective(round);
            Label(new Rect(width / 2 - 140, 28, 280, 22), "N I G H T   I   /   B L O O D W O O D", centerSmall, Muted);
            string phase;
            if (night.CurrentPhase == FirstNightDirector.Phase.Day)
            {
                int seconds = Mathf.CeilToInt(round.SecondsLeft);
                phase = "PREPARE  ·  " + (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            }
            else if (night.CurrentPhase == FirstNightDirector.Phase.Waves)
                phase = "WAVE " + night.WaveNumber + " / " + night.WaveCount + "   ·   " + night.AliveCount + " HOSTILES";
            else phase = night.IsNight ? (night.IsSpiderBoss ? "SPIDER BOSS" : "ANTLERED BOSS") : "DAWN";
            Label(new Rect(width / 2 - 140, 53, 280, 26), phase, centered);
            BloodwoodUI.Line(new Vector2(width / 2 - 78, 85), new Vector2(width / 2 + 78, 85), Brass);
            BloodwoodUI.Diamond(new Vector2(width / 2, 85), 5, Brass);
            DrawBoss(round, false);
            Label(new Rect(width - 272, height - 77, 238, 25), "[Tab] Inventory   [Esc] Pause", right, Muted);
            Label(new Rect(width - 272, height - 51, 238, 25), "[V] Camera   [C] Crouch", right, Muted);
        }

        void DrawBoss(ForestRound round, bool mobile)
        {
            FirstNightDirector night = round.NightDirector;
            var practice=round.GetComponent<BossPracticeArena>();
            var spiderPractice=round.GetComponent<SpiderBossArena>();
            bool showBoss=spiderPractice!=null?spiderPractice.showBossHud:practice==null || practice.showBossHud;
            if(showBoss&&night.SpiderBoss!=null&&night.SpiderBoss.Health>0)
            {float x=width/2-230,y=height-82;Label(new Rect(x,y-31,460,26),"S P I D E R   B O S S",centered);BloodwoodUI.Bar(new Rect(x,y,460,12),night.SpiderBoss.HealthFraction,new Color(.3f,.7f,.15f));}
            if (showBoss && night.Boss != null && night.Boss.Health > 0)
            {
                float x = width / 2 - 230, y = height - 82;
                Label(new Rect(x, y - 31, 460, 26), "A N T L E R E D   B O S S", centered);
                BloodwoodUI.Bar(new Rect(x, y, 460, 12), night.Boss.HealthFraction, Red);
                Label(new Rect(x, y + 24, 460, 28), night.Boss.SkillLabel, centerSmall, Amber);
            }
            if (showBoss && night.BannerRemaining > 0 && !mobile)
            {
                float alpha = Mathf.Min(1, night.BannerRemaining);
                Color color = Ivory; color.a = alpha;
                Rect banner = new Rect(width / 2 - 310, height * .29f, 620, 64);
                Fill(banner, new Color(.025f, .025f, .025f, .62f * alpha));
                BloodwoodUI.Line(new Vector2(banner.x + 60, banner.y), new Vector2(banner.xMax - 60, banner.y), new Color(Brass.r, Brass.g, Brass.b, alpha));
                Label(banner, night.Banner, centered, color);
            }
        }
        void DrawVitals()
        {
            BloodwoodUI.Frame(new Rect(30, 32, 46, 58));
            BloodwoodUI.Antlers(new Rect(35, 39, 36, 43));
            Label(new Rect(96, 27, 150, 20), "HEALTH", small, Muted);
            Label(new Rect(286, 27, 96, 20), Mathf.CeilToInt(player.health) + " / 100", right);
            BloodwoodUI.Bar(new Rect(96, 53, 284, 13), player.health / 100, player.health <= 30 ? new Color(.84f, .19f, .13f) : Red);
            Label(new Rect(96, 76, 188, 20), player.stamina.Exhausted ? "EXHAUSTED · RECOVERING" : "STAMINA", tiny, player.stamina.Exhausted ? Amber : Muted);
            Label(new Rect(286, 76, 96, 20), Mathf.CeilToInt(player.stamina.Current) + " / " + Mathf.CeilToInt(player.stamina.Maximum), right, Muted);
            BloodwoodUI.Bar(new Rect(96, 100, 284, 8), player.stamina.Fraction, player.stamina.Exhausted ? Amber : BloodwoodUI.Stamina);
            BloodwoodUI.Bar(new Rect(96, 123, 220, 5), player.hasLight ? player.battery / 100 : 0, player.battery < 20 ? Red : Amber);
            string lamp = !player.hasLight ? "NO FLASHLIGHT" : "LIGHT " + (player.flashlight.enabled ? "ON" : "OFF") + "   " + Mathf.CeilToInt(player.battery) + "%";
            bool lampIcon = player.hasLight && BloodwoodUI.SalvageIcon(new Rect(96, 132, 25, 25), LootItem.Kind.Flashlight);
            Label(new Rect(lampIcon ? 125 : 96, 136, 250, 20), "[F]  " + lamp, tiny, Muted);
        }
        void DrawEquipment()
        {
            float x = 34, y = height - 220;
            BloodwoodUI.Frame(new Rect(x, y, 164, 88), player.GunEquipped || player.KnifeEquipped);
            Label(new Rect(x + 10, y + 5, 144, 18), player.Healing ? "HEALING" : player.GunEquipped || player.KnifeEquipped ? player.WeaponName : "UNARMED", tiny, Muted);
            if (player.KnifeEquipped) BloodwoodUI.KnifeIcon(new Rect(x + 10, y + 25, 144, 54), Ivory);
            else if (player.HasSelectedWeapon) BloodwoodUI.WeaponIcon(new Rect(x + 10, y + 25, 144, 54), player.RifleSelected, player.GunEquipped ? Ivory : Brass);
            else Label(new Rect(x + 12, y + 26, 140, 44), "No weapon found", centerSmall, Muted);
            BloodwoodUI.Diamond(new Vector2(x + 82, y + 95), 5, Brass);
            float ammoX = x + 184;
            bool showAmmoIcon = !player.KnifeEquipped && BloodwoodUI.SalvageIcon(new Rect(ammoX, y, 21, 21), LootItem.Kind.Ammo);
            float ammoHeadingOffset = showAmmoIcon ? 25 : 0;
            Label(new Rect(ammoX + ammoHeadingOffset, y + 3, 180 - ammoHeadingOffset, 20),
                player.KnifeEquipped ? "DAMAGE / STAMINA" : "MAGAZINE / RESERVE", tiny, Muted);
            Label(new Rect(ammoX, y + 23, 72, 49), player.KnifeEquipped ? "35" : player.HasSelectedWeapon ? player.Magazine.ToString("00") : "--", number, !player.KnifeEquipped && player.HasSelectedWeapon && player.Magazine == 0 ? Red : Ivory);
            Label(new Rect(ammoX + 68, y + 39, 105, 24), player.KnifeEquipped ? "/ 15" : "/ " + player.ammo.ToString("00"), text, Muted);
            string weaponStatus = player.Healing ? "HEALING..." : player.Reloading ? "RELOADING..."
                : player.GunDrawing ? GameLanguage.Choose("DRAWING...", "ĐANG RÚT SÚNG...")
                : player.stamina.Exhausted ? "EXHAUSTED · RECOVER" : player.KnifeEquipped ? "LMB: SLASH · RMB: PARRY"
                : !player.GunEquipped ? GameLanguage.Choose("LMB: PUNCH", "CHUỘT TRÁI: ĐẤM")
                : player.HasSelectedWeapon && player.Magazine == 0 ? player.ammo > 0 ? "[R] RELOAD" : "NO RESERVE AMMO" : "[R] Reload";
            Label(new Rect(ammoX, y + 76, 180, 20), weaponStatus, tiny, player.GunDrawing || player.Reloading || player.stamina.Exhausted ? Amber : Muted);
            if (player.GunDrawing) BloodwoodUI.Bar(new Rect(ammoX, y + 103, 142, 4), player.GunDrawProgress, Amber);
            else if (player.Reloading) BloodwoodUI.Bar(new Rect(ammoX, y + 103, 142, 4), player.ReloadProgress, Amber);
            else if (player.Healing) BloodwoodUI.Bar(new Rect(ammoX, y + 103, 142, 4), player.HealingProgress, Ivory);
            QuickItem(new Rect(x, y + 102, 76, 70), SupplyKind.Food, "Q", player.food);
            QuickItem(new Rect(x + 88, y + 102, 76, 70), SupplyKind.Battery, "B", player.Inventory.Count(SupplyKind.Battery));
            Label(new Rect(x, y + 179, 76, 20), "HEAL", centerSmall, Muted);
            Label(new Rect(x + 88, y + 179, 76, 20), "BATTERY", centerSmall, Muted);
            Label(new Rect(ammoX, y + 136, 185, 21), "[1] AKM  [2] Beretta  [3] Knife", tiny);
            Label(new Rect(ammoX, y + 158, 185, 30), player.KnifeEquipped ? (player.KnifeStowing ? "Stowing knife..." : player.KnifeFlourishing ? "Drawing knife..." : "LMB: slash · [3] Stow") : "Press again to holster", tiny, Muted);
        }
        void QuickItem(Rect rect, SupplyKind kind, string key, int count)
        {
            BloodwoodUI.Frame(rect);
            BloodwoodUI.SupplyIcon(new Rect(rect.x + 16, rect.y + 3, 44, 44), kind);
            Label(new Rect(rect.x + 7, rect.y + 46, 22, 20), key, small, Muted);
            Label(new Rect(rect.x + 31, rect.y + 46, 37, 20), "×" + count, right, count > 0 ? Ivory : Brass);
        }
        void DrawMapAndObjective(ForestRound round)
        {
            float x = width - 226;
            Vector3 homeDelta = round.Cabin != null ? round.Cabin.transform.position - player.transform.position : Vector3.zero;
            string mapCaption = round.Cabin != null ? "WRECK " + Mathf.CeilToInt(new Vector2(homeDelta.x, homeDelta.z).magnitude) + " m  ·  RANGE 50 m" : "FOREST   /   50 m";
            Label(new Rect(x, 27, 192, 20), mapCaption, centerSmall, Muted);
            BloodwoodUI.Frame(new Rect(x - 4, 55, 200, 200));
            player.Map.Draw(new Rect(x + 2, 61, 188, 188));
            BloodwoodUI.Diamond(new Vector2(x + 96, 257), 5, Brass);
            float questX = width - 286;
            Label(new Rect(questX, 264, 252, 18), "S: gun · D: ammo · H: heal · P: cell", tiny, Muted);
            BloodwoodUI.Line(new Vector2(questX, 284), new Vector2(width - 34, 284), Brass);
            Label(new Rect(questX, 294, 252, 21), "OBJECTIVE", small, Amber);
            FirstNightDirector night = round.NightDirector;
            string objective = night.CurrentPhase == FirstNightDirector.Phase.Boss && night.IsSpiderBoss ? "Defeat the spider. Parry projectiles; avoid acid."
                : night.CurrentPhase == FirstNightDirector.Phase.Day ? "Salvage supplies before the creatures arrive."
                : night.CurrentPhase == FirstNightDirector.Phase.Waves ? "Survive three waves of creatures."
                : night.CurrentPhase == FirstNightDirector.Phase.Boss ? "Defeat the antlered boss. Dodge fire and ground slams." : "Survive until dawn.";
            Label(new Rect(questX, 322, 252, 49), objective, text);
            string quest = round.Cabin.useAircraftWreck ? "Recover supplies from the cargo deck. Survive the waves and defeat the boss."
                : round.Cabin.Progress.HasWinKey ? "Key found. Open the secured locker to complete this demo."
                : "Search the wreck. A key beneath a loose deck plate opens an alternate demo ending.";
            Label(new Rect(questX, 379, 252, 65), quest, small, Muted);
            if (night.CurrentPhase == FirstNightDirector.Phase.Day || night.CurrentPhase == FirstNightDirector.Phase.Waves)
                Label(new Rect(questX, 452, 252, 28), "[N] Start waves · [N x2] Boss", tiny, Muted);
        }
        void DrawWorldLabels()
        {
            if (!GameplayInput.Mobile) DrawLootLabels();
            float gap = player.IsAiming ? 3 : 7;
            Color crosshair = Time.time < player.HitMarkerUntil ? Red : Ivory;
            Fill(new Rect(width / 2 - gap - 5, height / 2 - .5f, 5, 1), crosshair);
            Fill(new Rect(width / 2 + gap, height / 2 - .5f, 5, 1), crosshair);
            Fill(new Rect(width / 2 - .5f, height / 2 - gap - 5, 1, 5), crosshair);
            Fill(new Rect(width / 2 - .5f, height / 2 + gap, 1, 5), crosshair);
            Fill(new Rect(width / 2 - 1, height / 2 - 1, 2, 2), crosshair);
            string action = player.prompt;
            if (GameplayInput.Mobile)
            {
                string expeditionAction = ForestRound.Active.Expedition?.InteractionPrompt();
                if (!string.IsNullOrEmpty(expeditionAction)) action = expeditionAction;
                action = action?.Replace("[E] ", "");
            }
            if (!string.IsNullOrEmpty(action))
            {
                Rect prompt = GameplayInput.Mobile ? new Rect(width / 2 - 200, height / 2 + 33, 400, 34)
                    : new Rect(width / 2 - 230, height / 2 + 33, 460, 36);
                Fill(prompt, BloodwoodUI.Ink); Label(prompt, action, centerSmall);
            }
        }

        void DrawLootLabels()
        {
            worldLabelRects.Clear();
            // Selected pickup has priority. Nearby labels must not overlap each other
            // or the objective panel, especially with longer Vietnamese item names.
            for(int pass=0;pass<2;pass++)
            foreach (LootItem loot in LootItem.Items)
            {
                if(loot==null||(pass==0)!=(player.selectedLoot==loot)||worldLabelRects.Count>=3)continue;
                float distance = Vector3.Distance(player.transform.position, loot.transform.position);
                if (distance > 10 || !loot.VisibleTo(player)) continue;
                Vector3 p = player.view.WorldToScreenPoint(loot.InteractionPoint + Vector3.up * (loot.UsesSalvageModel ? .39f : .65f));
                float iconSpace = loot.UsesSalvageModel ? 38 : 0;
                float labelWidth = Mathf.Clamp(small.CalcSize(new GUIContent(GameLanguage.Text(loot.ItemName))).x + 24 + iconSpace, 192, 264);
                Rect rect = new Rect(p.x / scale - labelWidth*.5f, (Screen.height - p.y) / scale - 44, labelWidth, 44);
                if(rect.x<20||rect.xMax>width-300||rect.y<170||rect.yMax>height-235)continue;
                bool overlap=false;foreach(var used in worldLabelRects)if(new Rect(used.x-6,used.y-6,used.width+12,used.height+12).Overlaps(rect)){overlap=true;break;}
                if(overlap)continue;worldLabelRects.Add(rect);
                Fill(rect, BloodwoodUI.Ink);
                Fill(new Rect(rect.x, rect.y, 2, rect.height), player.selectedLoot == loot ? Amber : Brass);
                if (iconSpace > 0) BloodwoodUI.SalvageIcon(new Rect(rect.x + 6, rect.y + 4, 34, 34), loot.kind);
                Label(new Rect(rect.x + 10 + iconSpace, rect.y + 3, rect.width - 20 - iconSpace, 19), loot.ItemName, small, player.selectedLoot == loot ? Ivory : Muted);
                Label(new Rect(rect.x + 10 + iconSpace, rect.y + 23, rect.width - 20 - iconSpace, 19), player.selectedLoot == loot ? "[E] PICK UP   x" + loot.Amount : Mathf.CeilToInt(distance) + " m", tiny, Muted);
            }
        }
        Rect SlotRect(float x, float y, int i) => new Rect(x + (i % 4) * 136, y + (i / 4) * 108, 124, 96);
        void DrawInventory()
        {
            Fill(new Rect(0, 0, width, height), new Color(.015f, .017f, .02f, .84f));
            float x = (width - 920) / 2, y = (height - 548) / 2;
            BloodwoodUI.Frame(new Rect(x, y, 920, 548));
            Fill(new Rect(x + 1, y + 20, 3, 47), Red);
            Label(new Rect(x + 24, y + 18, 400, 36), "INVENTORY", title);
            Label(new Rect(x + 24, y + 61, 724, 26), player.Inventory.Used + " / 12 slots · Drag to move or stack · Paused", small, Muted);
            if (Button(new Rect(x + 794, y + 20, 102, 34), "CLOSE [Tab]")) { player.SetInventory(false); return; }
            float gridX = x + 24, gridY = y + 100;
            Vector2 mouse = new Vector2(Input.mousePosition.x / scale, (Screen.height - Input.mousePosition.y) / scale);
            Event e = Event.current;
            for (int i = 0; i < player.Inventory.Capacity; i++)
            {
                Rect rect = SlotRect(gridX, gridY, i); PlayerInventory.Slot slot = player.Inventory[i];
                BloodwoodUI.Frame(rect, i == selected);
                if (i == selected) Fill(new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 6), new Color(.28f, .21f, .13f, .2f));
                Label(new Rect(rect.x + 7, rect.y + 5, 30, 18), (i + 1).ToString("00"), tiny, Brass);
                if (!slot.Empty)
                {
                    BloodwoodUI.SupplyIcon(new Rect(rect.x + 40, rect.y + 5, 44, 44), slot.Kind);
                    Label(new Rect(rect.x + 8, rect.y + 51, 110, 20), SupplyName(slot.Kind), tiny);
                    Label(new Rect(rect.x + 8, rect.y + 73, 110, 20), "×" + slot.Count + " / " + PlayerInventory.StackLimit(slot.Kind), small, Muted);
                }
                if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(mouse))
                { selected = i; dragging = slot.Empty ? -1 : i; e.Use(); }
            }
            if (e.type == EventType.MouseUp && e.button == 0 && dragging >= 0)
            {
                for (int i = 0; i < player.Inventory.Capacity; i++) if (SlotRect(gridX, gridY, i).Contains(mouse))
                { player.Inventory.Move(dragging, i); selected = i; break; }
                dragging = -1; e.Use();
            }
            if (dragging >= 0 && e.type == EventType.Repaint)
                Label(new Rect(mouse.x + 16, mouse.y + 10, 160, 30), "MOVING SLOT " + (dragging + 1), small, Amber);
            float detailX = x + 594;
            BloodwoodUI.Line(new Vector2(detailX - 18, gridY), new Vector2(detailX - 18, gridY + 312), Brass);
            if (selected >= 0 && !player.Inventory[selected].Empty)
            {
                PlayerInventory.Slot slot = player.Inventory[selected];
                Label(new Rect(detailX + 18, gridY + 16, 270, 32), SupplyName(slot.Kind), text, Amber);
                string description = slot.Kind == SupplyKind.Ammo ? "Reserve ammunition for the Beretta and AKM. Press R to reload."
                    : slot.Kind == SupplyKind.Food ? "Restores 35 HP over a 3-second injection. Cannot use at full health."
                    : "Restores 50% flashlight power per cell.";
                Label(new Rect(detailX + 18, gridY + 58, 266, 73), description, text, Muted);
                if (Button(new Rect(detailX + 18, gridY + 148, 266, 36), slot.Kind == SupplyKind.Ammo ? "RELOAD [R]" : "USE ONE"))
                {
                    if (slot.Kind == SupplyKind.Food) player.UseFood(selected);
                    else if (slot.Kind == SupplyKind.Battery) player.UseBattery(selected);
                    else { player.BeginReload(); player.SetInventory(false); }
                }
                if (Button(new Rect(detailX + 18, gridY + 194, 266, 32), "SPLIT STACK"))
                    if (!player.Inventory.Split(selected)) player.Notify("Splitting requires two items and an empty slot.");
                if (Button(new Rect(detailX + 18, gridY + 236, 126, 36), "DROP ONE")) player.DropSlot(selected, false);
                if (Button(new Rect(detailX + 158, gridY + 236, 126, 36), "DROP STACK")) player.DropSlot(selected, true);
            }
            else Label(new Rect(detailX + 22, gridY + 30, 260, 90), "Select a slot to inspect or use an item.", text, Muted);
            Label(new Rect(x + 24, y + 438, 550, 28), "EQUIPMENT:  " + (player.hasGun ? "Beretta   " : "") + (player.hasRifle ? "AKM   " : "") + (player.hasKnife ? "Knife   " : "") + (player.hasLight ? "Flashlight" : ""), small);
            Label(new Rect(x + 24, y + 477, 550, 45), "[Q] Heal · [B] Replace cell\nDropped items can be picked up again.", small, Muted);
            if (Button(new Rect(detailX, y + 450, 302, 40), "STACK AND SORT")) { player.Inventory.Sort(); selected = -1; dragging = -1; }
        }
    }
}
