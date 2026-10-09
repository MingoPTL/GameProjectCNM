using UnityEngine;

namespace ForestSurvival
{
    [RequireComponent(typeof(CharacterController))]
    public class Survivor : MonoBehaviour
    {
        public Camera view;
        public Light flashlight;
        public Renderer body;
        public float health = 100f;
        public PlayerInventory Inventory { get; } = new PlayerInventory();
        public int ammo => Inventory.Count(SupplyKind.Ammo);
        public int food => Inventory.Count(SupplyKind.Food);
        public int Magazine => magazine;
        public bool Reloading => reloadRemaining > 0;
        public float ReloadProgress => Reloading ? 1 - reloadRemaining / 1.4f : 0;
        public bool InventoryOpen { get; private set; }
        public bool CanAct => health > 0 && !ForestRound.Active.finished;
        public bool IsAiming => CanAct && ForestRound.Active.IsPlaying && !InventoryOpen && Cursor.lockState == CursorLockMode.Locked
            && hasGun && !Reloading && Input.GetMouseButton(1);
        public bool hasGun;
        public bool hasLight = true;
        public SurvivalMap Map { get; set; }
        public float battery = 100f;
        public string prompt = "";
        public LootItem selectedLoot;
        public string notification = "";
        public float notificationUntil;
        public void Notify(string message) { notification = message; notificationUntil = Time.unscaledTime + 3.5f; }
        CharacterController motor;
        PlayerAudio sounds;
        float aimBlend;
        float yaw, pitch = 12f, vertical, nextShot, reloadRemaining;
        int magazine;
        bool firstPerson;
        bool blockFireUntilRelease;
        const int WorldMask = ~(1 << 2);

        void Start()
        {
            motor = GetComponent<CharacterController>();
            sounds = gameObject.AddComponent<PlayerAudio>();
            SetMenuPaused(!ForestRound.Active.IsPlaying);
        }

        void Update()
        {
            if (!CanAct) { InventoryOpen = false; sounds.StopAll(); aimBlend = 0; view.fieldOfView = 70; return; }
            if (!ForestRound.Active.IsPlaying) return;
            if (Input.GetKeyDown(KeyCode.Tab)) { SetInventory(!InventoryOpen); return; }
            sounds.SetPaused(InventoryOpen || Cursor.lockState != CursorLockMode.Locked);
            if (InventoryOpen || Cursor.lockState != CursorLockMode.Locked) return;
            if (!Input.GetMouseButton(0)) blockFireUntilRelease = false;
            float sensitivity = (IsAiming ? 1.05f : 2f) * GamePreferences.Sensitivity;
            yaw += Input.GetAxis("Mouse X") * sensitivity;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivity, -65f, 75f);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 move = transform.forward * ((Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));
            move += transform.right * ((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0));
            if (motor.isGrounded)
            {
                vertical = -2f;
                if (Input.GetKeyDown(KeyCode.Space)) vertical = 6f;
            }
            vertical -= 18f * Time.deltaTime;
            float speed = IsAiming ? 2.4f : Input.GetKey(KeyCode.LeftShift) ? 7f : 4f;
            motor.Move((move.normalized * speed + Vector3.up * vertical) * Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.V)) firstPerson = !firstPerson;
            body.enabled = !firstPerson;
            if (Input.GetKeyDown(KeyCode.F) && hasLight && battery > 0)
            {
                flashlight.enabled = !flashlight.enabled;
                sounds.Switch(flashlight.enabled);
            }
            if (flashlight.enabled)
            {
                battery = Mathf.Max(0, battery - Time.deltaTime * .35f);
                if (battery <= 0) flashlight.enabled = false;
            }
            if (Input.GetKeyDown(KeyCode.H)) UseFood();
            if (Input.GetKeyDown(KeyCode.B)) UseBattery();
            if (Reloading)
            {
                reloadRemaining = Mathf.Max(0, reloadRemaining - Time.deltaTime);
                if (!Reloading)
                {
                    int count = Mathf.Min(12 - magazine, ammo);
                    if (count > 0 && Inventory.Consume(SupplyKind.Ammo, count)) magazine += count;
                }
            }
            if (Input.GetKeyDown(KeyCode.R)) BeginReload();
        }

        void LateUpdate()
        {
            if (!CanAct || !ForestRound.Active.IsPlaying || InventoryOpen || Cursor.lockState != CursorLockMode.Locked) return;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 eye = transform.position + Vector3.up * 1.65f;
            aimBlend = Mathf.MoveTowards(aimBlend, IsAiming ? 1 : 0, Time.deltaTime * 7);
            view.fieldOfView = Mathf.Lerp(70, firstPerson ? 48 : 50, aimBlend);
            Vector3 offset = rotation * Vector3.Lerp(new Vector3(.55f, .15f, -3.6f), new Vector3(.65f, .08f, -1.8f), aimBlend);
            Vector3 destination = eye + offset;
            if (!firstPerson && Physics.SphereCast(eye, .18f, offset.normalized, out RaycastHit obstruction, offset.magnitude, WorldMask, QueryTriggerInteraction.Ignore))
                destination = eye + offset.normalized * Mathf.Max(.05f, obstruction.distance - .08f);
            view.transform.SetPositionAndRotation(firstPerson ? eye : destination, rotation);
            prompt = "";
            Ray ray = view.ViewportPointToRay(new Vector3(.5f, .5f));
            selectedLoot = null;
            bool cabinSelected = false;
            if (Physics.Raycast(ray, out RaycastHit interactionHit, 8, WorldMask, QueryTriggerInteraction.Collide))
            {
                CabinInteractable target = interactionHit.collider.GetComponentInParent<CabinInteractable>();
                if (target != null && Vector3.Distance(eye, interactionHit.point) <= 3f &&
                    (!Physics.Linecast(eye, interactionHit.point, out RaycastHit blocker, WorldMask, QueryTriggerInteraction.Collide) ||
                     blocker.collider.GetComponentInParent<CabinInteractable>() == target))
                {
                    prompt = target.Prompt;
                    cabinSelected = true;
                    if (Input.GetKeyDown(KeyCode.E)) { target.Interact(this); prompt = ""; return; }
                }
            }
            float nearest = 2.8f;
            foreach (LootItem loot in LootItem.Items)
            {
                if (cabinSelected) break;
                float distance = Vector3.Distance(transform.position, loot.transform.position);
                if (distance < nearest && loot.VisibleTo(this))
                {
                    nearest = distance; selectedLoot = loot;
                }
            }
            if (selectedLoot != null)
            {
                prompt = "[E] " + selectedLoot.Label;
                if (Input.GetKeyDown(KeyCode.E)) { selectedLoot.Collect(this); selectedLoot = null; prompt = ""; }
            }
            if (!blockFireUntilRelease && Input.GetMouseButton(0) && hasGun && magazine > 0 && !Reloading && Time.time >= nextShot)
            {
                magazine--; nextShot = Time.time + .25f;
                sounds.Fire();
                Vector3 target = ray.GetPoint(100);
                if (Physics.Raycast(ray, out RaycastHit aim, 100, WorldMask, QueryTriggerInteraction.Ignore)) target = aim.point;
                Vector3 muzzle = eye + transform.forward * .55f;
                Vector3 direction = (target - muzzle).normalized;
                if (Physics.Raycast(muzzle, direction, out RaycastHit impact, 100, WorldMask, QueryTriggerInteraction.Ignore))
                {
                    target = impact.point;
                    ForestEnemy enemy = impact.collider.GetComponent<ForestEnemy>();
                    if (enemy != null) enemy.TakeHit();
                }
                ForestRound.Active.Tracer(muzzle, target);
            }
        }

        public void Damage(float amount) { health = Mathf.Max(0, health - amount); }
        public void SetMenuPaused(bool paused)
        {
            InventoryOpen = false; blockFireUntilRelease = true;
            prompt = ""; selectedLoot = null;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
            if (sounds != null) sounds.SetPaused(paused);
            aimBlend = 0; view.fieldOfView = 70;
        }
        public void SetInventory(bool open)
        {
            if (!ForestRound.Active.IsPlaying) return;
            InventoryOpen = open && CanAct; blockFireUntilRelease = true;
            prompt = ""; selectedLoot = null;
            Cursor.lockState = InventoryOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = InventoryOpen;
            sounds.SetPaused(InventoryOpen);
            if (InventoryOpen) { aimBlend = 0; view.fieldOfView = 70; }
        }
        public void BeginReload()
        {
            if (!CanAct || Reloading) return;
            if (!hasGun) { Notify("Chua co sung."); return; }
            if (ammo == 0) { Notify("Het dan du tru."); return; }
            if (magazine >= 12) { Notify("Bang dan da day."); return; }
            reloadRemaining = 1.4f;
            sounds.Reload(1.4f);
        }
        public void UseFood(int slot = -1)
        {
            if (!CanAct) return;
            if (health >= 100) { Notify("Mau da day — giu lai vat pham."); return; }
            bool used = slot < 0 ? Inventory.Consume(SupplyKind.Food, 1) : Inventory[slot].Kind == SupplyKind.Food && Inventory.RemoveAt(slot, 1);
            if (!used) { Notify("Khong con vat pham hoi mau."); return; }
            health = Mathf.Min(100, health + 35); Notify("Da dung thuc an: +35 HP (toi da 100).");
        }
        public void UseBattery(int slot = -1)
        {
            if (!CanAct) return;
            if (!hasLight) { Notify("Can nhat den pin truoc."); return; }
            if (battery >= 100) { Notify("Den pin da day nang luong."); return; }
            bool used = slot < 0 ? Inventory.Consume(SupplyKind.Battery, 1) : Inventory[slot].Kind == SupplyKind.Battery && Inventory.RemoveAt(slot, 1);
            if (!used) { Notify("Khong con pin du phong."); return; }
            battery = Mathf.Min(100, battery + 50); Notify("Da thay pin: +50% nang luong.");
        }
        public void DropSlot(int index, bool all)
        {
            if (!CanAct || !InventoryOpen || index < 0 || index >= Inventory.Capacity) return;
            PlayerInventory.Slot slot = Inventory[index]; if (slot.Empty) return;
            if (Reloading && slot.Kind == SupplyKind.Ammo) { Notify("Dang nap dan — dong tui de nap xong truoc khi bo dan."); return; }
            int count = all ? slot.Count : 1;
            if (!ForestRound.Active.DropSupply(slot.Kind, count)) { Notify("Cho nay khong the dat do. Thu o khoang dat trong."); return; }
            Inventory.RemoveAt(index, count); Notify("Da bo " + count + " " + SurvivalHud.SupplyName(slot.Kind) + " — co the nhat lai.");
        }
    }
}
