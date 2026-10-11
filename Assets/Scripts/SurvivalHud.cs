using UnityEngine;

namespace ForestSurvival
{
    public class SurvivalHud : MonoBehaviour
    {
        Survivor player;
        int selected = -1, dragging = -1;
        GUIStyle text, title, small, number, button;
        readonly Color panel = new Color(.045f, .065f, .075f, .94f);
        readonly Color muted = new Color(.62f, .71f, .72f);
        readonly Color green = new Color(.38f, .88f, .64f);
        float width, height, scale;
        void Awake() { player = GetComponent<Survivor>(); }
        public static string SupplyName(SupplyKind kind) => kind == SupplyKind.Ammo ? "DAN SUNG" : kind == SupplyKind.Food ? "THUC AN HOI MAU" : "PIN DU PHONG";
        static Color Accent(SupplyKind kind) => kind == SupplyKind.Ammo ? new Color(1, .76f, .34f) : kind == SupplyKind.Food ? new Color(.38f, .88f, .64f) : new Color(.42f, .76f, 1);

        void Styles()
        {
            if (text != null) return;
            text = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            text.normal.textColor = Color.white;
            small = new GUIStyle(text) { fontSize = 12 };
            title = new GUIStyle(text) { fontSize = 23, fontStyle = FontStyle.Bold };
            number = new GUIStyle(title) { fontSize = 38 };
            button = new GUIStyle(GUI.skin.button) { fontSize = 14, wordWrap = true };
        }
        void Fill(Rect rect, Color color)
        {
            Color old = GUI.color; GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = old;
        }
        void Label(Rect rect, string value, GUIStyle style = null, Color? color = null)
        {
            Color old = GUI.color; GUI.color = color ?? Color.white; GUI.Label(rect, value, style ?? text); GUI.color = old;
        }
        void Bar(Rect rect, float value, Color color)
        {
            Fill(rect, new Color(.15f, .2f, .22f)); rect.width *= Mathf.Clamp01(value); Fill(rect, color);
        }
        void Icon(Rect rect, SupplyKind kind)
        {
            Color color = Accent(kind);
            if (kind == SupplyKind.Food)
            {
                Fill(new Rect(rect.x + rect.width * .35f, rect.y, rect.width * .3f, rect.height), color);
                Fill(new Rect(rect.x, rect.y + rect.height * .35f, rect.width, rect.height * .3f), color);
            }
            else if (kind == SupplyKind.Ammo)
            {
                for (int i = 0; i < 3; i++)
                {
                    Fill(new Rect(rect.x + i * rect.width / 3, rect.y + 5, rect.width / 4, rect.height - 5), color);
                    Fill(new Rect(rect.x + i * rect.width / 3 + 2, rect.y, rect.width / 4 - 4, 5), color);
                }
            }
            else
            {
                Fill(new Rect(rect.x + 4, rect.y + 4, rect.width - 8, rect.height - 4), color);
                Fill(new Rect(rect.center.x - 4, rect.y, 8, 4), color);
                Fill(new Rect(rect.center.x - 2, rect.center.y - 4, 4, 12), panel);
                Fill(new Rect(rect.center.x - 6, rect.center.y, 12, 4), panel);
            }
        }
        void OnGUI()
        {
            if (player == null || ForestRound.Active == null) return;
            if (!ForestRound.Active.IsPlaying) { dragging = -1; return; }
            Styles();
            scale = Mathf.Max(.1f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
            width = Screen.width / scale; height = Screen.height / scale;
            Matrix4x4 old = GUI.matrix; GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            try
            {
                DrawHud();
                if (player.InventoryOpen && player.CanAct) DrawInventory();
                else
                {
                    dragging = -1;
                    if (player.CanAct && Cursor.lockState == CursorLockMode.Locked) DrawWorldLabels();
                }
                if (Time.unscaledTime < player.notificationUntil)
                {
                    Rect toast = new Rect(width / 2 - 320, height - 58, 640, 40);
                    Fill(toast, panel); Fill(new Rect(toast.x, toast.y, 3, toast.height), green);
                    Label(new Rect(toast.x + 14, toast.y + 8, toast.width - 28, 30), player.notification, small);
                }
            }
            finally { GUI.matrix = old; }
        }
        void DrawHud()
        {
            ForestRound round = ForestRound.Active;
            Fill(new Rect(24, 24, 330, 67), panel);
            Label(new Rect(40, 33, 290, 24), "DEM 01   /   " + round.PhaseLabel, small, green);
            int seconds = Mathf.CeilToInt(round.SecondsLeft);
<<<<<<< HEAD
            Label(new Rect(40, 54, 290, 28), (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00") + "   |   Song qua dem nay");
            Label(new Rect(24, 98, 860, 28), "1  CAT/RUT SUNG   |   CHUOT PHAI  NGAM   |   TAB  TUI DO   |   F  DEN PIN   |   C  CUI/DUNG", small, muted);
            Label(new Rect(24, 126, 700, 24), "THANG: Mo tu manh chia HOAC song sot qua dem nay.", small, green);
            CabinProgress quest = round.Cabin.Progress;
            Label(new Rect(24, 150, 700, 24), quest.HasWinKey ? "Da co chia khoa tu manh chia. Den tu va nhan E." : "Tim chia khoa tu manh chia duoi tam san gan cua vao [E].", small, muted);
            Label(new Rect(24, 174, 700, 24), quest.CabinetUnlocked ? (quest.LootTaken ? "Da lay het do trong tu sung!" : "Tu sung da mo: lay vu khi va do tiep te [E].") : quest.HasKey ? "Da co chia khoa tu sung. Den tu va nhan E." : "Tim chia khoa tu sung o giuong, ngan keo hoac ke sach [E].", small, muted);
=======
            Label(new Rect(40, 54, 290, 28), round.NightDirector.CurrentPhase == FirstNightDirector.Phase.Day ? (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00") + "   |   Chuan bi" : "Da ha: " + round.NightDirector.Kills + "   |   Con: " + round.NightDirector.AliveCount);
            Label(new Rect(24, 98, 660, 28), "1  CAT/RUT SUNG   |   CHUOT PHAI  NGAM   |   TAB  TUI DO   |   F  DEN PIN", small, muted);
            Label(new Rect(24, 126, 640, 24), round.NightDirector.Objective, small, green);
            CabinProgress quest = round.Cabin.Progress;
            Label(new Rect(24, 150, 530, 24), quest.FragmentRecovered ? "Da lay manh chia. Tiep te thuong o truoc nha." : quest.Unlocked ? "Tu da mo: lay manh chia de nhan tiep te [E]." : quest.HasKey ? "Da co chia khoa tu kinh. Den tu va nhan E." : "Kham pha can nha de nhan them tiep te [E].", small, muted);
            FirstNightDirector night = round.NightDirector;
            if (night.Boss != null && night.Boss.Health > 0)
            {
                Rect bossPanel = new Rect(width / 2 - 230, 185, 460, 66);
                Fill(bossPanel, panel);
                Label(new Rect(bossPanel.x + 12, bossPanel.y + 8, 430, 24), night.Boss.SkillLabel, text, new Color(1, .55f, .4f));
                Bar(new Rect(bossPanel.x + 12, bossPanel.y + 42, 436, 10), night.Boss.HealthFraction, new Color(.8f, .18f, .12f));
            }
            if (night.BannerRemaining > 0)
            {
                Rect banner = new Rect(width / 2 - 350, height * .38f, 700, 55);
                Fill(banner, panel);
                Label(new Rect(banner.x + 18, banner.y + 14, 665, 35), night.Banner, text, green);
            }
>>>>>>> Quan
            Rect mapPanel = new Rect(width - 250, 24, 226, 266);
            Fill(mapPanel, panel);
            Label(new Rect(mapPanel.x + 10, mapPanel.y + 6, 210, 20), "BAN DO   /   DO GAN 50 m", small, green);
            player.Map.Draw(new Rect(mapPanel.x + 10, mapPanel.y + 32, 206, 206));
            Label(new Rect(mapPanel.x + 8, mapPanel.y + 241, 212, 22), "S/D/H/P: Do | Do: Quai | Cam: Boss", small, muted);
            float y = height - 166;
            Fill(new Rect(24, y, 270, 100), panel);
            Label(new Rect(40, y + 12, 140, 20), "SINH LUC", small, muted);
            Label(new Rect(205, y + 9, 80, 30), Mathf.CeilToInt(player.health) + "/100");
            Bar(new Rect(40, y + 43, 238, 14), player.health / 100, player.health > 30 ? green : new Color(1, .3f, .27f));
            Label(new Rect(40, y + 70, 238, 24), "Q  Hoi mau +35 HP", small, muted);
            Fill(new Rect(306, y, 132, 100), panel);
            Icon(new Rect(322, y + 17, 25, 25), SupplyKind.Food);
            Label(new Rect(360, y + 6, 70, 52), player.food.ToString(), number);
            Label(new Rect(322, y + 67, 108, 26), "VAT PHAM HOI MAU", small, muted);
            Fill(new Rect(450, y, 178, 100), panel);
            Label(new Rect(466, y + 12, 150, 24), player.hasLight ? "DEN PIN  " + Mathf.CeilToInt(player.battery) + "%" : "CHUA CO DEN PIN", small, muted);
            Bar(new Rect(466, y + 43, 146, 8), player.hasLight ? player.battery / 100 : 0, Accent(SupplyKind.Battery));
            Label(new Rect(466, y + 66, 150, 25), "B  Thay pin  x" + player.Inventory.Count(SupplyKind.Battery), small);
            Fill(new Rect(width - 284, y, 260, 100), panel);
            Label(new Rect(width - 268, y + 10, 228, 20), player.hasGun ? (player.GunEquipped ? "SUNG LUC  /  12 VIEN" : "DA CAT SUNG  /  [1] RUT") : "CHUA TRANG BI SUNG", small, muted);
            Label(new Rect(width - 270, y + 31, 220, 50), player.hasGun ? player.Magazine.ToString("00") + " / " + player.ammo.ToString("00") : "-- / --", number);
            if (player.Reloading)
            {
                Bar(new Rect(width - 268, y + 86, 228, 6), player.ReloadProgress, Accent(SupplyKind.Ammo));
                Label(new Rect(width - 268, y + 70, 228, 16), "DANG NAP DAN...", small, Accent(SupplyKind.Ammo));
            }
            else if (player.hasGun && player.Magazine == 0 && player.ammo > 0)
            {
                Label(new Rect(width - 200, y + 75, 160, 20), "[R] NAP DAN NGAY", small, Accent(SupplyKind.Ammo));
            }
            else if (player.hasGun && player.Magazine == 0 && player.ammo == 0)
            {
                Label(new Rect(width - 200, y + 75, 160, 20), "HET DAN DU TRU", small, new Color(1, .3f, .27f));
            }
            else
            {
                Label(new Rect(width - 145, y + 77, 105, 20), "R  Nap dan", small, muted);
            }
        }
        void DrawWorldLabels()
        {
            foreach (LootItem loot in LootItem.Items)
            {
                float distance = Vector3.Distance(player.transform.position, loot.transform.position);
                if (distance > 10 || !loot.VisibleTo(player)) continue;
                Vector3 p = player.view.WorldToScreenPoint(loot.transform.position + Vector3.up * .65f);
                Rect rect = new Rect(p.x / scale - 96, (Screen.height - p.y) / scale - 44, 192, 45);
                Fill(rect, panel);
                Label(new Rect(rect.x + 8, rect.y + 4, 180, 20), loot.ItemName, small, player.selectedLoot == loot ? green : Color.white);
                Label(new Rect(rect.x + 8, rect.y + 24, 180, 20), player.selectedLoot == loot ? "[E] NHAT   x" + loot.Amount : Mathf.CeilToInt(distance) + " m", small, muted);
            }
            float gap = player.IsAiming ? 3 : 8;
            Color crosshair = Time.time < player.HitMarkerUntil ? new Color(1, .3f, .2f) : player.IsAiming ? green : Color.white;
            Fill(new Rect(width / 2 - gap - 6, height / 2 - 1, 6, 2), crosshair);
            Fill(new Rect(width / 2 + gap, height / 2 - 1, 6, 2), crosshair);
            Fill(new Rect(width / 2 - 1, height / 2 - gap - 6, 2, 6), crosshair);
            Fill(new Rect(width / 2 - 1, height / 2 + gap, 2, 6), crosshair);
            Fill(new Rect(width / 2 - 1, height / 2 - 1, 2, 2), crosshair);
            if (player.IsAiming) Label(new Rect(width / 2 - 22, height / 2 + 44, 100, 22), "NGAM", small, green);
            Label(new Rect(width / 2 - 180, height / 2 + 25, 360, 25), player.prompt, small);
        }
        Rect SlotRect(float x, float y, int i) => new Rect(x + (i % 4) * 136, y + (i / 4) * 108, 124, 96);
        void DrawInventory()
        {
            Fill(new Rect(0, 0, width, height), new Color(.015f, .025f, .03f, .8f));
            float x = (width - 920) / 2, y = (height - 548) / 2;
            Fill(new Rect(x, y, 920, 548), panel);
            Label(new Rect(x + 24, y + 18, 400, 36), "TUI DO", title);
            Label(new Rect(x + 24, y + 57, 650, 26), player.Inventory.Used + "/12 o  |  Keo tha de doi cho / gop chong  |  Game dang tam dung", small, muted);
            if (GUI.Button(new Rect(x + 794, y + 20, 102, 34), "DONG [Tab]", button)) { player.SetInventory(false); return; }
            float gridX = x + 24, gridY = y + 100;
            Vector2 mouse = new Vector2(Input.mousePosition.x / scale, (Screen.height - Input.mousePosition.y) / scale);
            Event e = Event.current;
            for (int i = 0; i < player.Inventory.Capacity; i++)
            {
                Rect rect = SlotRect(gridX, gridY, i); PlayerInventory.Slot slot = player.Inventory[i];
                Fill(rect, i == selected ? new Color(.15f, .28f, .26f) : new Color(.09f, .13f, .15f));
                Label(new Rect(rect.x + 7, rect.y + 5, 30, 18), (i + 1).ToString("00"), small, muted);
                if (!slot.Empty)
                {
                    Icon(new Rect(rect.x + 47, rect.y + 13, 30, 32), slot.Kind);
                    Label(new Rect(rect.x + 8, rect.y + 51, 110, 24), SupplyName(slot.Kind), small);
                    Label(new Rect(rect.x + 8, rect.y + 73, 110, 21), "x" + slot.Count + " / " + PlayerInventory.StackLimit(slot.Kind), small, Accent(slot.Kind));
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
            {
                Label(new Rect(mouse.x + 16, mouse.y + 10, 160, 30), "DI CHUYEN O " + (dragging + 1), small, green);
            }
            float detailX = x + 594;
            Fill(new Rect(detailX, gridY, 302, 312), new Color(.075f, .1f, .12f));
            if (selected >= 0 && !player.Inventory[selected].Empty)
            {
                PlayerInventory.Slot slot = player.Inventory[selected];
                Label(new Rect(detailX + 18, gridY + 16, 270, 32), SupplyName(slot.Kind), text, Accent(slot.Kind));
                string description = slot.Kind == SupplyKind.Ammo ? "Dan du tru. Nhan R de nap vao sung. Moi bang toi da 12 vien."
                    : slot.Kind == SupplyKind.Food ? "Dung 1 de hoi 35 HP. Khong tieu hao khi mau da day."
                    : "Dung 1 de nap 50% nang luong cho den pin. Can co den pin.";
                Label(new Rect(detailX + 18, gridY + 58, 266, 73), description);
                if (GUI.Button(new Rect(detailX + 18, gridY + 148, 266, 36), slot.Kind == SupplyKind.Ammo ? "NAP DAN [R]" : "DUNG 1", button))
                {
                    if (slot.Kind == SupplyKind.Food) player.UseFood(selected);
                    else if (slot.Kind == SupplyKind.Battery) player.UseBattery(selected);
                    else { player.BeginReload(); player.SetInventory(false); }
                }
                if (GUI.Button(new Rect(detailX + 18, gridY + 194, 266, 32), "TACH DOI CHONG", button))
                    if (!player.Inventory.Split(selected)) player.Notify("Can it nhat 2 vat pham va 1 o trong de tach.");
                if (GUI.Button(new Rect(detailX + 18, gridY + 236, 126, 36), "BO 1", button)) player.DropSlot(selected, false);
                if (GUI.Button(new Rect(detailX + 158, gridY + 236, 126, 36), "BO CA CHONG", button)) player.DropSlot(selected, true);
            }
            else Label(new Rect(detailX + 22, gridY + 30, 260, 90), "Chon mot o de xem va su dung vat pham.", text, muted);
            Label(new Rect(x + 24, y + 438, 550, 28), "TRANG BI:  " + (player.hasGun ? "Sung luc" : "Chua co sung") + "   /   " + (player.hasLight ? "Den pin" : "Chua co den pin"), small, green);
            Label(new Rect(x + 24, y + 470, 550, 50), "Sung va den pin nam o o trang bi rieng.\nH: hoi mau  |  B: thay pin  |  Do bo xuong dat co the nhat lai.", small, muted);
            if (GUI.Button(new Rect(detailX, y + 450, 302, 40), "GOP CHONG VA SAP XEP", button)) { player.Inventory.Sort(); selected = -1; dragging = -1; }
        }
    }
}
