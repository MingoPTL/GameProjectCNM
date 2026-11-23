using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    /// <summary>
    /// Builds the crash-site salvage shelter near spawn. The optional legacy house remains available.
    /// Interior contains a supply locker and a separate demo victory locker.
    /// Each cabinet has its own key; opening the victory cabinet ends the round.
    /// </summary>
    public class SpawnCabin : MonoBehaviour
    {
        public CabinProgress Progress { get; } = new CabinProgress();
        // Reuse the established salvage/key gameplay inside the transport wreck.
        public bool useAircraftWreck = true;
        readonly List<Material> materials = new List<Material>();

        Transform cabinetDoor;
        Transform winCabinetDoor;
        CabinInteractable cabinetInteractable;
        GameObject hiddenKey;
        GameObject hiddenWinKey;

        // Loot items spawned inside the cabinet when opened.
        readonly List<GameObject> cabinetLoot = new List<GameObject>();
        const float BottomShelfTop = .20f;
        const float MiddleShelfTop = 1.15f;
        bool lootSpawned;

        // Which spot hides the key this round (0 = bed, 1 = drawer, 2 = bookshelf).
        int keySpot;

        GameObject houseModel;

        public static bool InFootprint(float x, float z, float padding = 1f)
            => Mathf.Abs(x) < 12.5f + padding && z > -0.5f - padding && z < 25.0f + padding;

        /// <summary>
        /// Returns 0 under the cabin footprint to flatten terrain completely,
        /// smoothly transitioning to 1 outside.
        /// </summary>
        public static float CabinFlatFactor(float x, float z)
        {
            float dx = Mathf.Max(0, Mathf.Abs(x - 0.5f) - 12.0f);
            float dz = Mathf.Max(0, z < 12.0f ? 0.0f - z : z - 24.5f);
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 6.0f, dist));
        }

        // ─── Materials ───────────────────────────────────────────────────
        Material Mat(Color color, bool glass = false)
        {
            Material m = new Material(Shader.Find("Standard"));
            m.color = color;
            m.SetFloat("_Glossiness", glass ? .75f : .12f);
            if (glass)
            {
                m.SetFloat("_Mode", 3);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.One);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = 3000;
            }
            materials.Add(m);
            return m;
        }

        // ─── Primitive helpers ───────────────────────────────────────────
        GameObject Box(Transform parent, string name, Vector3 p, Vector3 size, Material m, bool solid = true)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = p;
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = m;
            if (!solid)
            {
                obj.GetComponent<Collider>().enabled = false;
                Destroy(obj.GetComponent<Collider>());
            }
            return obj;
        }

        CabinInteractable Target(GameObject obj, CabinInteractable.Target type)
        {
            CabinInteractable target = obj.AddComponent<CabinInteractable>();
            target.cabin = this;
            target.target = type;
            return target;
        }

        // ─── Build ───────────────────────────────────────────────────────
        public void Build(float ground)
        {
            transform.localPosition = new Vector3(0, ground, 14);

            // Decide which spot hides the key this round (seeded by ForestRound).
            keySpot = Random.Range(0, 3);

            // Try loading the CGTrader concrete house prefab.
            GameObject housePrefab = Resources.Load<GameObject>("House/ConcreteHouse");
            if (useAircraftWreck)
            {
                houseModel = new GameObject("Raven 06 crash shelter");
                houseModel.transform.SetParent(transform, false);
                houseModel.AddComponent<AircraftSet>().BuildWreck();
                // The crash site is a military cargo bay, not the legacy house puzzle.
                SpawnCrashSupplies();
                return;
            }
            else if (housePrefab != null)
            {
                houseModel = Instantiate(housePrefab, transform, false);
                houseModel.name = "House model";
                houseModel.transform.localPosition = Vector3.zero;
                houseModel.transform.localRotation = Quaternion.identity;
                houseModel.transform.localScale = Vector3.one * 0.65f;
            }
            else
            {
                BuildProceduralShell();
            }

            // Materials shared by interior furniture.
            Material wood = Mat(useAircraftWreck ? new Color(.24f,.28f,.25f) : new Color(.26f, .14f, .075f));
            Material trim = Mat(useAircraftWreck ? new Color(.09f,.12f,.12f) : new Color(.12f, .07f, .04f));
            Material cloth = Mat(new Color(.28f, .39f, .33f));
            Material pillow = Mat(new Color(.72f, .68f, .53f));
            Material metal = Mat(new Color(.22f, .24f, .26f));
            Material gold = Mat(new Color(1, .69f, .12f));
            Material glass = Mat(new Color(.37f, .68f, .72f, .18f), true);
            Material green = Mat(new Color(.18f, .32f, .15f));

            // Solid wood subfloor foundation to ensure zero terrain peeking and seamless interior floor.
            Box(transform, "Interior subfloor", useAircraftWreck?new Vector3(0,.04f,0):new Vector3(1.5f, 0.04f, -0.5f), useAircraftWreck?new Vector3(7,.04f,20):new Vector3(17.5f, 0.04f, 16.0f), wood, false);

            // ─── BED (left room) ─────────────────────────────────────────
            GameObject bed = new GameObject("Field cot - search underneath");
            bed.transform.SetParent(transform, false);
            bed.transform.localPosition = useAircraftWreck?new Vector3(-2.1f,.07f,-3):new Vector3(-4.0f, 0.07f, 1.5f);
            Target(bed, CabinInteractable.Target.Bed);

            Box(bed.transform, "Bed frame", new Vector3(0, .72f, 0), new Vector3(1.85f, .15f, 2.6f), trim);
            Box(bed.transform, "Mattress", new Vector3(0, .91f, 0), new Vector3(1.75f, .25f, 2.5f), cloth);
            Box(bed.transform, "Pillow", new Vector3(0, 1.1f, .82f), new Vector3(1.2f, .15f, .5f), pillow);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Box(bed.transform, "Bed leg", new Vector3(x * .78f, .42f, z * 1.1f), new Vector3(.12f, .55f, .12f), trim);

            // Hidden key under the bed (only if keySpot == 0).
            if (keySpot == 0)
            {
                hiddenKey = BuildKeyVisual(bed.transform, new Vector3(.65f, .23f, -.3f), gold);
            }

            // ─── DESK WITH DRAWER (right side, near entrance) ────────────
            GameObject desk = new GameObject("Salvaged communications desk");
            desk.transform.SetParent(transform, false);
            desk.transform.localPosition = new Vector3(useAircraftWreck?2.2f:4.5f, 0.07f, -2.5f);
            Target(desk, CabinInteractable.Target.Drawer);

            Box(desk.transform, "Desktop", new Vector3(0, .82f, 0), new Vector3(1.6f, .08f, .8f), wood);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Box(desk.transform, "Desk leg", new Vector3(x * .7f, .41f, z * .3f), new Vector3(.08f, .82f, .08f), trim);

            // Drawer body.
            GameObject drawer = new GameObject("Desk drawer - search inside");
            drawer.transform.SetParent(desk.transform, false);
            drawer.transform.localPosition = new Vector3(0, .62f, -.08f);
            Target(drawer, CabinInteractable.Target.Drawer);

            Box(drawer.transform, "Drawer front", new Vector3(0, 0, -.38f), new Vector3(.6f, .22f, .04f), trim);
            Box(drawer.transform, "Drawer handle", new Vector3(0, 0, -.42f), new Vector3(.18f, .04f, .05f), metal);
            Box(drawer.transform, "Drawer bottom", new Vector3(0, -.09f, -.12f), new Vector3(.56f, .04f, .5f), wood);

            // Hidden key in drawer (only if keySpot == 1).
            if (keySpot == 1)
            {
                hiddenKey = BuildKeyVisual(drawer.transform, new Vector3(.12f, .02f, -.15f), gold);
            }

            // Desk decorations: lantern and papers.
            Box(desk.transform, "Paper stack", new Vector3(-.3f, .9f, .1f), new Vector3(.4f, .06f, .3f), Mat(new Color(.9f, .87f, .78f)));
            GameObject lantern = new GameObject("Desk lantern");
            lantern.transform.SetParent(desk.transform, false);
            lantern.transform.localPosition = new Vector3(.45f, .86f, .05f);
            Box(lantern.transform, "Lantern base", Vector3.zero, new Vector3(.18f, .06f, .18f), metal, false);
            Box(lantern.transform, "Lantern body", new Vector3(0, .18f, 0), new Vector3(.12f, .3f, .12f), Mat(new Color(1, .92f, .6f, .35f), true), false);
            Box(lantern.transform, "Lantern top", new Vector3(0, .35f, 0), new Vector3(.14f, .04f, .14f), metal, false);

            // ─── BOOKSHELF (back wall, center-left) ──────────────────────
            GameObject bookshelf = new GameObject("Bookshelf");
            bookshelf.transform.SetParent(transform, false);
            bookshelf.transform.localPosition = new Vector3(-1.5f, 0.07f, useAircraftWreck?7:5);
            Target(bookshelf, CabinInteractable.Target.Bookshelf);

            // Shelf frame.
            Box(bookshelf.transform, "Shelf back", new Vector3(0, 1.1f, .22f), new Vector3(1.3f, 2.0f, .08f), wood);
            foreach (float y in new[] { .15f, .65f, 1.15f, 1.65f, 2.05f })
                Box(bookshelf.transform, "Shelf plank", new Vector3(0, y, 0), new Vector3(1.3f, .08f, .42f), wood);
            for (int x = -1; x <= 1; x += 2)
                Box(bookshelf.transform, "Shelf side", new Vector3(x * .65f, 1.1f, 0), new Vector3(.06f, 2.0f, .42f), wood);

            // Books on shelves (decorative).
            Color[] bookColors = { new Color(.6f, .15f, .1f), new Color(.1f, .2f, .55f), new Color(.45f, .35f, .1f), new Color(.15f, .45f, .2f), new Color(.5f, .1f, .4f) };
            for (int shelf = 0; shelf < 3; shelf++)
            {
                float shelfY = .19f + shelf * .5f;
                int bookCount = Random.Range(3, 6);
                float startX = -.5f;
                for (int b = 0; b < bookCount; b++)
                {
                    float bookWidth = Random.Range(.06f, .14f);
                    float bookHeight = Random.Range(.28f, .42f);
                    Material bookMat = Mat(bookColors[Random.Range(0, bookColors.Length)]);
                    Box(bookshelf.transform, "Book", new Vector3(startX + bookWidth / 2, shelfY + bookHeight / 2, .02f),
                        new Vector3(bookWidth, bookHeight, .22f), bookMat, false);
                    startX += bookWidth + .02f;
                    if (startX > .5f) break;
                }
            }

            // Hidden key behind books (only if keySpot == 2).
            if (keySpot == 2)
            {
                hiddenKey = BuildKeyVisual(bookshelf.transform, new Vector3(.35f, .85f, .15f), gold);
            }

            // A second key is hidden under a loose floorboard near the entrance.
            GameObject floorboard = new GameObject("Loose floorboard - victory key");
            floorboard.transform.SetParent(transform, false);
            floorboard.transform.localPosition = new Vector3(-2.0f, .07f, -2.4f);
            Target(floorboard, CabinInteractable.Target.WinKey);
            Box(floorboard.transform, "Loose plank", new Vector3(0, .06f, 0), new Vector3(.75f, .1f, .65f), wood);
            Box(floorboard.transform, "Brass marker", new Vector3(.25f, .115f, -.22f), new Vector3(.12f, .01f, .12f), gold, false);
            hiddenWinKey = BuildKeyVisual(floorboard.transform, new Vector3(0, .005f, .05f), gold);

            // ─── GUN CABINET (right side, back wall) ─────────────────────
            GameObject cabinet = new GameObject("Locked gun cabinet");
            cabinet.transform.SetParent(transform, false);
            cabinet.transform.localPosition = new Vector3(useAircraftWreck?2.2f:4.5f, 0.07f, 4.5f);
            cabinetInteractable = Target(cabinet, CabinInteractable.Target.Cabinet);

            // Cabinet body — taller than the old glass cabinet.
            Box(cabinet.transform, "Back", new Vector3(0, 1.1f, .35f), new Vector3(1.4f, 2.0f, .1f), metal);
            foreach (float sx in new[] { -.7f, .7f })
                Box(cabinet.transform, "Side", new Vector3(sx, 1.1f, 0), new Vector3(.08f, 2.0f, .7f), metal);
            foreach (float top in new[] { BottomShelfTop, MiddleShelfTop, 2.10f })
                Box(cabinet.transform, "Shelf", new Vector3(0, top - .05f, 0), new Vector3(1.4f, .1f, .75f), metal);

            // Cabinet door (opens when unlocked).
            cabinetDoor = new GameObject("Cabinet door hinge").transform;
            cabinetDoor.SetParent(cabinet.transform, false);
            cabinetDoor.localPosition = new Vector3(-.7f, 0, -.4f);
            Box(cabinetDoor, "Metal door", new Vector3(.7f, 1.1f, 0), new Vector3(1.38f, 1.9f, .06f), metal);
            Box(cabinetDoor, "Door handle", new Vector3(1.25f, 1.1f, -.06f), new Vector3(.06f, .18f, .08f), gold);

            // Lock indicator — small padlock shape on the door.
            Box(cabinetDoor, "Padlock body", new Vector3(1.25f, .9f, -.06f), new Vector3(.1f, .12f, .06f), gold);
            Box(cabinetDoor, "Padlock shackle", new Vector3(1.25f, 1.0f, -.06f), new Vector3(.06f, .06f, .04f), gold, false);

            // Warning/label strip on the cabinet.
            Material warningMat = Mat(new Color(.85f, .65f, .08f));
            Box(cabinet.transform, "Warning strip", new Vector3(0, .45f, -.39f), new Vector3(.8f, .12f, .01f), warningMat, false);

            // Interior gun rack outline.
            Material gunSilhouette = Mat(new Color(.08f, .08f, .1f));
            Box(cabinet.transform, "Gun rack outline", new Vector3(0, 1.5f, .15f), new Vector3(.7f, .22f, .16f), gunSilhouette, false);

            // Separate locked cabinet holding the fragment that wins the round.
            GameObject winCabinet = new GameObject("Locked victory cabinet");
            winCabinet.transform.SetParent(transform, false);
            winCabinet.transform.localPosition = new Vector3(-2.4f, .07f, 2.5f);
            Target(winCabinet, CabinInteractable.Target.WinCabinet);
            Box(winCabinet.transform, "Back", new Vector3(0, .9f, .25f), new Vector3(1.2f, 1.7f, .1f), wood);
            foreach (float side in new[] { -.6f, .6f })
                Box(winCabinet.transform, "Side", new Vector3(side, .9f, 0), new Vector3(.08f, 1.7f, .6f), trim);
            Box(winCabinet.transform, "Base", new Vector3(0, .1f, 0), new Vector3(1.2f, .15f, .6f), trim);
            Box(winCabinet.transform, "Top", new Vector3(0, 1.75f, 0), new Vector3(1.2f, .12f, .6f), trim);
            Box(winCabinet.transform, "Key fragment", new Vector3(0, 1.0f, .05f), new Vector3(.18f, .32f, .06f), gold, false);
            winCabinetDoor = new GameObject("Victory cabinet door hinge").transform;
            winCabinetDoor.SetParent(winCabinet.transform, false);
            winCabinetDoor.localPosition = new Vector3(-.6f, 0, -.35f);
            Box(winCabinetDoor, "Wood door", new Vector3(.6f, .9f, 0), new Vector3(1.16f, 1.65f, .06f), wood);
            Box(winCabinetDoor, "Gold lock", new Vector3(1.02f, .9f, -.04f), new Vector3(.14f, .18f, .05f), gold);

            // ─── CHAIR at the desk ───────────────────────────────────────
            GameObject chair = new GameObject("Chair");
            chair.transform.SetParent(transform, false);
            chair.transform.localPosition = new Vector3(useAircraftWreck?2.2f:4.5f, 0.07f, -3.3f);
            Box(chair.transform, "Seat", new Vector3(0, .48f, 0), new Vector3(.5f, .06f, .5f), wood);
            Box(chair.transform, "Backrest", new Vector3(0, .82f, .23f), new Vector3(.5f, .62f, .06f), wood);
            for (int cx = -1; cx <= 1; cx += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                    Box(chair.transform, "Chair leg", new Vector3(cx * .2f, .24f, cz * .2f), new Vector3(.05f, .48f, .05f), trim);

            // ─── RUG on the floor ────────────────────────────────────────
            Material rugMat = Mat(new Color(.42f, .18f, .12f));
            Box(transform, "Floor rug", new Vector3(1.5f, 0.08f, 1.0f), new Vector3(4.5f, .02f, 3.5f), rugMat, false);

            // ─── WARM LIGHTING ───────────────────────────────────────────
            Light lamp = new GameObject("Warm cabin lamp").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = new Vector3(1.5f, 3.2f, 1.0f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1, .78f, .48f);
            lamp.intensity = 2.0f;
            lamp.range = 14;
            lamp.shadows = LightShadows.None;

            // Smaller accent light near the gun cabinet.
            Light cabinetLight = new GameObject("Cabinet accent light").AddComponent<Light>();
            cabinetLight.transform.SetParent(transform, false);
            cabinetLight.transform.localPosition = new Vector3(useAircraftWreck?2.2f:4.5f, 2.5f, 4.5f);
            cabinetLight.type = LightType.Point;
            cabinetLight.color = new Color(.6f, .7f, 1f);
            cabinetLight.intensity = .6f;
            cabinetLight.range = 5;
            cabinetLight.shadows = LightShadows.None;
        }

        // ─── Build fallback procedural shell ─────────────────────────────
        void SpawnCrashSupplies()
        {
            SpawnLootInCabinet(LootItem.Kind.Gun,transform.TransformPoint(new Vector3(-2.4f,.22f,-4)));
            SpawnLootInCabinet(LootItem.Kind.Flashlight, transform.TransformPoint(new Vector3(2.4f, .22f, -4)),
                restingSurface: transform.TransformPoint(new Vector3(2.4f, AircraftSet.CargoDeckTop, -4)));
            SpawnLootInCabinet(LootItem.Kind.Ammo, transform.TransformPoint(new Vector3(-2.54f, .22f, -2)), 48,
                transform.TransformPoint(new Vector3(-2.54f, AircraftSet.CargoDeckTop, -2)));
            SpawnLootInCabinet(LootItem.Kind.Battery, transform.TransformPoint(new Vector3(2.4f, .22f, -2)), 2,
                transform.TransformPoint(new Vector3(2.4f, AircraftSet.CargoDeckTop, -2)));
            foreach(var item in cabinetLoot)item.name=item.name.Replace("(cabinet)","(crash supplies)");
        }
        void BuildProceduralShell()
        {
            Material wood = Mat(new Color(.26f, .14f, .075f));
            Material floor = Mat(new Color(.39f, .27f, .16f));
            Material roof = Mat(new Color(.11f, .16f, .15f));
            Material trim = Mat(new Color(.12f, .07f, .04f));
            Material glass = Mat(new Color(.37f, .68f, .72f, .18f), true);

            Box(transform, "Wood floor", new Vector3(0, .08f, 0), new Vector3(8.2f, .16f, 7.2f), floor);
            Box(transform, "Back wall", new Vector3(0, 1.65f, 3.5f), new Vector3(8, 3, .2f), wood);
            foreach (float side in new[] { -1f, 1f })
            {
                Box(transform, "Side wall", new Vector3(side * 4, 1.65f, 0), new Vector3(.2f, 3, 7), wood);
                Box(transform, "Front sill", new Vector3(side * 2.5f, .6f, -3.5f), new Vector3(3, .9f, .2f), wood);
                Box(transform, "Front upper wall", new Vector3(side * 2.5f, 2.75f, -3.5f), new Vector3(3, .8f, .2f), wood);
                foreach (float edge in new[] { -1f, 1f })
                    Box(transform, "Window surround", new Vector3(side * 2.5f + edge * 1.15f, 1.7f, -3.5f), new Vector3(.7f, 1.3f, .2f), wood);
                Box(transform, "Window glass", new Vector3(side * 2.5f, 1.7f, -3.5f), new Vector3(1.6f, 1.3f, .05f), glass);
                Box(transform, "Window crossbar", new Vector3(side * 2.5f, 1.7f, -3.54f), new Vector3(.06f, 1.3f, .08f), trim);
                GameObject slope = Box(transform, "Sloping roof", new Vector3(side * 2.15f, 3.65f, 0), new Vector3(4.65f, .18f, 7.8f), roof);
                slope.transform.localRotation = Quaternion.Euler(0, 0, -side * 18);
            }
            Box(transform, "Door lintel", new Vector3(0, 2.85f, -3.5f), new Vector3(2, .6f, .2f), trim);
        }

        // ─── Build key visual ────────────────────────────────────────────
        GameObject BuildKeyVisual(Transform parent, Vector3 position, Material gold)
        {
            GameObject key = new GameObject("Hidden key");
            key.transform.SetParent(parent, false);
            key.transform.localPosition = position;
            Box(key.transform, "Key shaft", Vector3.zero, new Vector3(.3f, .035f, .045f), gold, false);
            Box(key.transform, "Key bow", new Vector3(-.2f, 0, 0), new Vector3(.13f, .04f, .14f), gold, false);
            Box(key.transform, "Key tooth", new Vector3(.1f, 0, .055f), new Vector3(.04f, .04f, .1f), gold, false);
            return key;
        }

        // ─── Interaction ─────────────────────────────────────────────────
        public void Interact(CabinInteractable.Target target, Survivor player)
        {
            if(useAircraftWreck)return;
            if (!player.CanAct || !ForestRound.Active.IsPlaying || player.InventoryOpen || Cursor.lockState != CursorLockMode.Locked)
                return;

            switch (target)
            {
                case CabinInteractable.Target.Bed:
                    HandleSearch(player, 0, "Supply key found beneath the field cot!", "Nothing left beneath the cot.");
                    break;

                case CabinInteractable.Target.Drawer:
                    HandleSearch(player, 1, "Supply key found in the drawer!", "The drawer is empty.");
                    break;

                case CabinInteractable.Target.Bookshelf:
                    HandleSearch(player, 2, "Supply key found behind the documents!", "Nothing else in the document rack.");
                    break;

                case CabinInteractable.Target.Cabinet:
                    if (Progress.Unlock())
                    {
                        // Swing door open.
                        cabinetDoor.localRotation = Quaternion.Euler(0, 105, 0);

                        // Spawn lootable items inside the cabinet.
                        SpawnCabinetLoot();

                        // Disable cabinet frame interactable so player can directly loot items inside.
                        if (cabinetInteractable != null)
                            cabinetInteractable.enabled = false;

                        Physics.SyncTransforms();
                        if (player.Sounds != null) player.Sounds.CabinetOpen();
                        player.Notify("Supply locker unlocked. Take the equipment inside.");
                    }
                    else if (Progress.CabinetUnlocked)
                    {
                        // Cabinet is open — check if loot remains.
                        if (!Progress.LootTaken)
                            player.Notify("Supplies remain inside. Look at them and press E.");
                        else
                            player.Notify("Supply locker empty. All items recovered.");
                    }
                    else
                    {
                        player.Notify("Locker locked. Search the cot, drawer and document rack in the wreck.");
                    }
                    break;

                case CabinInteractable.Target.Fragment:
                    break;

                case CabinInteractable.Target.WinKey:
                    if (Progress.PickWinKey())
                    {
                        if (hiddenWinKey != null) hiddenWinKey.SetActive(false);
                        if (player.Sounds != null) player.Sounds.KeyTurn();
                        player.Notify("Secured locker key found beneath the deck plate!");
                    }
                    else player.Notify("Nothing else beneath the deck plate.");
                    break;

                case CabinInteractable.Target.WinCabinet:
                    if (!Progress.HasWinKey)
                    {
                        player.Notify("Locker locked. Check the loose deck plate near the entrance.");
                        break;
                    }
                    if (Progress.TakeFragment())
                    {
                        winCabinetDoor.localRotation = Quaternion.Euler(0, 105, 0);
                        Physics.SyncTransforms();
                        if (player.Sounds != null) player.Sounds.CabinetOpen();
                        ForestRound.Active.WinWithFragment();
                    }
                    break;
            }
        }

        void HandleSearch(Survivor player, int spot, string foundMsg, string emptyMsg)
        {
            if (keySpot == spot && Progress.PickKey())
            {
                if (hiddenKey != null) hiddenKey.SetActive(false);
                if (player.Sounds != null) player.Sounds.KeyTurn();
                player.Notify(foundMsg);
            }
            else
            {
                player.Notify(Progress.KeyPicked ? emptyMsg : "No key here. Search another compartment.");
            }
        }

        void SpawnCabinetLoot()
        {
            if (lootSpawned) return;
            lootSpawned = true;

            // Spawn items on the cabinet shelves.
            Vector3 cabinetWorld = transform.TransformPoint(new Vector3(useAircraftWreck?2.2f:4.5f, 0.07f, 4.5f));

            // Gun on the middle shelf.
            SpawnLootInCabinet(LootItem.Kind.Gun, cabinetWorld + new Vector3(-.28f, 1.25f, -.1f));

            // Flashlight on the middle shelf.
            SpawnLootInCabinet(LootItem.Kind.Flashlight, cabinetWorld + new Vector3(.28f, 1.25f, -.1f),
                restingSurface: cabinetWorld + new Vector3(.28f, MiddleShelfTop, -.1f));

            // Ammo on the bottom shelf (x48).
            SpawnLootInCabinet(LootItem.Kind.Ammo, cabinetWorld + new Vector3(-.25f, .30f, -.05f), 48,
                cabinetWorld + new Vector3(-.25f, BottomShelfTop, -.05f));

            // Battery on the bottom shelf (x2).
            SpawnLootInCabinet(LootItem.Kind.Battery, cabinetWorld + new Vector3(.25f, .30f, -.05f), 2,
                cabinetWorld + new Vector3(.25f, BottomShelfTop, -.05f));
        }

        void SpawnLootInCabinet(LootItem.Kind kind, Vector3 position, int amount = 0, Vector3? restingSurface = null)
        {
            GameObject item = new GameObject(kind.ToString() + " (cabinet)");
            item.transform.SetParent(ForestRound.Active.transform);
            item.transform.position = position;
            LootItem loot = item.AddComponent<LootItem>();
            loot.kind = kind;
            if (amount > 0) loot.amount = amount;
            if (kind == Kind_Gun()) loot.grantsStarterAmmo = true;

            // Build visual using the same color system as ForestRound.
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = kind == LootItem.Kind.Gun ? Color.yellow
                : kind == LootItem.Kind.Flashlight ? Color.cyan
                : kind == LootItem.Kind.Ammo ? new Color(1, .5f, 0)
                : kind == LootItem.Kind.Battery ? new Color(0.2f, 0.8f, 1f)
                : Color.green;
            materials.Add(mat);
            loot.BuildVisual(mat);
            if (restingSurface.HasValue) loot.RestOnSurface(restingSurface.Value, transform.up);

            cabinetLoot.Add(item);
        }

        void Update()
        {
            if (Progress.CabinetUnlocked && !Progress.LootTaken && lootSpawned)
            {
                cabinetLoot.RemoveAll(item => item == null);
                if (cabinetLoot.Count == 0)
                {
                    Progress.TakeLoot();
                }
            }
        }

        static LootItem.Kind Kind_Gun() => LootItem.Kind.Gun;

        void OnDestroy()
        {
            foreach (Material material in materials)
                if (material != null) Destroy(material);
        }
    }
}
