using UnityEngine;

namespace ForestSurvival
{
    [RequireComponent(typeof(CharacterController))]
    public class Survivor : MonoBehaviour, IDamageable
    {
        public Camera view;
        public Light flashlight;
        public Renderer body;
        Renderer[] bodyRenderers;
        public float health = 100f;
        public bool PracticeInvulnerable { get; set; }
        public float LastShotTime { get; private set; } = -100;
        public float HitMarkerUntil { get; private set; }
        public PlayerInventory Inventory { get; } = new PlayerInventory();
        public int ammo => Inventory.Count(SupplyKind.Ammo);
        public int food => Inventory.Count(SupplyKind.Food);
        public int Magazine => magazine;
        public bool Reloading => reloadRemaining > 0;
        public float ReloadProgress => Reloading ? 1 - reloadRemaining / ReloadDuration : 0;
        public bool InventoryOpen { get; private set; }
        public bool CanAct => health > 0 && ForestRound.Active != null && !ForestRound.Active.finished;
        public bool IsAiming => CanAct && ForestRound.Active != null && ForestRound.Active.IsPlaying && !InventoryOpen && Cursor.lockState == CursorLockMode.Locked
            && GunEquipped && !Reloading && Input.GetMouseButton(1);
        public bool hasGun;
        public bool hasRifle;
        public bool RifleSelected { get; private set; }
        public bool HasAnyWeapon => hasGun || hasRifle;
        public bool HasSelectedWeapon => RifleSelected ? hasRifle : hasGun;
        public int MagazineCapacity => RifleSelected ? 30 : 12;
        public float ReloadDuration => RifleSelected ? 2.8f : 1.4f;
        public string WeaponName => RifleSelected ? "AK74U" : "SUNG LUC";
        public void SelectWeapon(bool rifle, bool toggleIfSelected = false)
        {
            if (rifle ? !hasRifle : !hasGun) { Notify(rifle ? "Chua co AK74U." : "Chua co sung luc."); return; }
            if (toggleIfSelected && RifleSelected == rifle && GunEquipped)
            {
                EquipGun(false);
                Notify("Da cat " + WeaponName + " — tay khong.");
                return;
            }
            reloadRemaining = 0;
            if (sounds != null) sounds.CancelReload();
            RifleSelected = rifle; gunHolstered = false; blockFireUntilRelease = true;
            nextShot = Time.time + .15f;
            Notify("Da chon " + WeaponName);
        }
        public bool gunHolstered;
        public bool GunEquipped => HasSelectedWeapon && !gunHolstered;
        public void EquipGun(bool equip = true)
        {
            if (!HasSelectedWeapon) return;
            gunHolstered = !equip;
            blockFireUntilRelease = true;
            if (gunHolstered)
            {
                reloadRemaining = 0;
                if (sounds != null) sounds.CancelReload();
                aimBlend = 0;
                view.fieldOfView = 70;
            }
        }
        public void LoadMagazine(int count)
        {
            magazine = Mathf.Clamp(magazine + count, 0, MagazineCapacity);
        }
        public bool FirstPerson => firstPerson;
        public bool IsCrouching { get; private set; }
        public float CrouchAmount { get; private set; }
        SurvivorCrouchPose crouchPose;
        public Quaternion BodyLookRotation => Quaternion.Euler(pitch, yaw, 0);
        public SurvivorEquipment Equipment { get; set; }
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
        float orbitYaw, orbitPitch;
        int pistolMagazine, rifleMagazine;
        int magazine { get => RifleSelected ? rifleMagazine : pistolMagazine; set { if (RifleSelected) rifleMagazine = value; else pistolMagazine = value; } }
        bool firstPerson;
        bool blockFireUntilRelease;
        Vector3 impactVelocity;
        float stunRemaining, groundShakeRemaining, groundShakePower;
        public bool IsStunned => stunRemaining > 0;
        public float StunRemaining => stunRemaining;
        float impactRecoveryUntil, impactShake;
        public float DamageFlash => Mathf.Clamp01(impactShake);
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
            stunRemaining = Mathf.Max(0, stunRemaining - Time.deltaTime);
            groundShakeRemaining = Mathf.Max(0, groundShakeRemaining - Time.deltaTime);
            if (crouchPose != null) crouchPose.Restore();
            if (Input.GetKeyDown(KeyCode.C)) SetCrouching(!IsCrouching);
            CrouchAmount = Mathf.MoveTowards(CrouchAmount, IsCrouching ? 1 : 0, Time.deltaTime * 7);
            if (!Input.GetMouseButton(0)) blockFireUntilRelease = false;
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectWeapon(true, true);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectWeapon(false, true);
            if (Input.GetKeyDown(KeyCode.V))
            {
                firstPerson = !firstPerson;
                orbitYaw = orbitPitch = 0;
            }
            float sensitivity = (IsAiming ? 1.05f : 2f) * GamePreferences.Sensitivity;
            bool freeLook = !firstPerson && !GunEquipped && Input.GetMouseButton(1);
            if (freeLook)
            {
                orbitYaw = Mathf.DeltaAngle(0, orbitYaw + Input.GetAxis("Mouse X") * sensitivity);
                orbitPitch = Mathf.Clamp(pitch + orbitPitch - Input.GetAxis("Mouse Y") * sensitivity, -65f, 75f) - pitch;
            }
            else
            {
                yaw += Input.GetAxis("Mouse X") * sensitivity;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivity, -65f, 75f);
                // Return behind the player without rotating the character to the orbit angle.
                float returnBlend = 1 - Mathf.Exp(-12f * Time.deltaTime);
                orbitYaw = Mathf.LerpAngle(orbitYaw, 0, returnBlend);
                orbitPitch = Mathf.Lerp(orbitPitch, 0, returnBlend);
                if (GunEquipped) orbitYaw = orbitPitch = 0;
            }
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 move = transform.forward * ((Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));
            move += transform.right * ((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0));
            if (motor.isGrounded)
            {
                vertical = -2f;
                if (!IsStunned && !IsCrouching && Input.GetKeyDown(KeyCode.Space)) vertical = 6f;
            }
            vertical -= 18f * Time.deltaTime;
            float speed = IsCrouching ? 1.8f : IsAiming ? 2.4f : Input.GetKey(KeyCode.LeftShift) ? 7f : 4f;
            if (IsStunned) speed = 0;
            motor.Move((move.normalized * speed + Vector3.up * vertical + impactVelocity) * Time.deltaTime);
            impactVelocity = Vector3.MoveTowards(impactVelocity, Vector3.zero, Time.deltaTime * 13);
            impactShake = Mathf.MoveTowards(impactShake, 0, Time.deltaTime * 3.5f);
            SetBodyVisible(!firstPerson);
            if (Input.GetKeyDown(KeyCode.F) && hasLight && battery > 0)
            {
                flashlight.enabled = !flashlight.enabled;
                sounds.Switch(flashlight.enabled);
            }
            if (flashlight.enabled)
            {
                battery = Mathf.Max(0, battery - Time.deltaTime * ForestRound.Active.NightDirector.Config.lightDrainPerSecond);
                flashlight.intensity = Mathf.Lerp(2, 5, Mathf.Clamp01(battery / 20));
                flashlight.range = Mathf.Lerp(16, 28, Mathf.Clamp01(battery / 20));
                if (battery <= 0) flashlight.enabled = false;
            }
            if (IsStunned) return;
            if (Input.GetKeyDown(KeyCode.Q)) UseFood();
            if (Input.GetKeyDown(KeyCode.B)) UseBattery();
            if (Reloading)
            {
                reloadRemaining = Mathf.Max(0, reloadRemaining - Time.deltaTime);
                if (!Reloading)
                {
                    int count = Mathf.Min(MagazineCapacity - magazine, ammo);
                    if (count > 0 && Inventory.Consume(SupplyKind.Ammo, count))
                    {
                        magazine += count;
                        Notify("Da nap xong dan: " + magazine + "/" + MagazineCapacity + " vien!");
                    }
                }
            }
            if (Input.GetKeyDown(KeyCode.R)) BeginReload();
        }

        void LateUpdate()
        {
            if (!CanAct || !ForestRound.Active.IsPlaying || InventoryOpen || Cursor.lockState != CursorLockMode.Locked) return;
            Quaternion rotation = Quaternion.Euler(Mathf.Clamp(pitch + orbitPitch, -65f, 75f), yaw + orbitYaw, 0);
            Vector3 eye = transform.position + Vector3.up * (1.65f - .6f * CrouchAmount);
            aimBlend = Mathf.MoveTowards(aimBlend, IsAiming ? 1 : 0, Time.deltaTime * 7);
            view.fieldOfView = Mathf.Lerp(70, firstPerson ? 48 : 50, aimBlend);
            Vector3 offset = rotation * Vector3.Lerp(new Vector3(.55f, .15f, -3.6f), new Vector3(.65f, .08f, -1.8f), aimBlend);
            Vector3 destination = eye + offset;
            if (!firstPerson && Physics.SphereCast(eye, .18f, offset.normalized, out RaycastHit obstruction, offset.magnitude, WorldMask, QueryTriggerInteraction.Ignore))
                destination = eye + offset.normalized * Mathf.Max(.05f, obstruction.distance - .08f);
            view.transform.SetPositionAndRotation(firstPerson ? eye : destination, rotation);
            if (impactShake > 0)
                view.transform.rotation *= Quaternion.Euler(-impactShake * 2, 0, Mathf.Sin(Time.time * 32) * impactShake * 1.3f);
            if (groundShakeRemaining > 0)
            {
                float envelope = groundShakePower * Mathf.Pow(groundShakeRemaining / .7f, 2);
                float clock = Time.time * 43;
                view.transform.rotation *= Quaternion.Euler(Mathf.Sin(clock)*5.5f*envelope, Mathf.Sin(clock*1.37f)*2.8f*envelope, Mathf.Cos(clock*.83f)*4*envelope);
                view.transform.position += Vector3.up * (Mathf.Sin(clock*1.8f)*.055f*envelope);
            }
            if (crouchPose != null) crouchPose.Apply(CrouchAmount);
            if (Equipment != null) Equipment.Tick(Time.deltaTime);
            prompt = "";
            if (IsStunned) { selectedLoot = null; return; }
            Ray ray = view.ViewportPointToRay(new Vector3(.5f, .5f));
            selectedLoot = null;
            bool cabinSelected = false;
            if (Physics.Raycast(ray, out RaycastHit interactionHit, 8, WorldMask, QueryTriggerInteraction.Collide))
            {
                CabinInteractable target = interactionHit.collider.GetComponentInParent<CabinInteractable>();
                if (target != null && target.isActiveAndEnabled && !string.IsNullOrEmpty(target.Prompt) && Vector3.Distance(eye, interactionHit.point) <= 3f &&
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
            if (!blockFireUntilRelease && Input.GetMouseButton(0))
            {
                if (GunEquipped)
                {
                    if (magazine > 0)
                    {
                        if (!Reloading && Time.time >= nextShot)
                        {
                            FireRound(ray, eye);
                        }
                    }
                    else if (!Reloading && Time.time >= nextShot)
                    {
                        nextShot = Time.time + .35f;
                        if (ammo > 0)
                        {
                            BeginReload();
                        }
                        else
                        {
                            sounds.EmptyClick();
                            Notify("Het dan! Can nhat them hop dan du tru de nap.");
                        }
                    }
                }
            }
        }

        void FireRound(Ray ray, Vector3 eye)
        {
            if (!CanAct || !ForestRound.Active.IsPlaying || InventoryOpen || !GunEquipped || Reloading || magazine <= 0 || Time.time < nextShot) return;
            magazine--; nextShot = Time.time + (RifleSelected ? .10f : .22f);
            sounds.Fire(); LastShotTime = Time.time;
            Vector3 target = ray.GetPoint(100);
            if (Physics.Raycast(ray, out RaycastHit aim, 100, WorldMask, QueryTriggerInteraction.Ignore)) target = aim.point;
            Vector3 muzzle = Equipment != null ? Equipment.MuzzlePosition : eye + transform.forward * .55f;
            Vector3 direction = (target - muzzle).normalized;
            if (Physics.Raycast(muzzle, direction, out RaycastHit impact, 100, WorldMask, QueryTriggerInteraction.Ignore))
            {
                target = impact.point;
                IDamageable targetHealth = impact.collider.GetComponentInParent<IDamageable>();
                if (targetHealth != null) { targetHealth.TakeDamage(25, impact.point); HitMarkerUntil = Time.time + .15f; }
            }
            ForestRound.Active.Tracer(muzzle, target);
            if (Equipment != null) Equipment.OnShot();
            if (magazine == 0 && ammo > 0) BeginReload();
        }

        public void Damage(float amount)
        {
            if (amount <= 0 || !CanAct) return;
            health = Mathf.Max(PracticeInvulnerable ? 1 : 0, health - amount);
            if (health <= 0) ForestRound.Active.NightDirector.PlayerDefeated();
        }
        public void TakeDamage(float amount, Vector3 hitPoint) { Damage(amount); }
        public void ReceiveImpact(float amount, Vector3 source, float force)
        {
            if (!CanAct || amount <= 0 || Time.time < impactRecoveryUntil) return;
            impactRecoveryUntil = Time.time + .25f;
            Damage(amount);
            Vector3 direction = transform.position - source; direction.y = 0;
            impactVelocity = direction.normalized * Mathf.Clamp(force, 0, 8);
            impactShake = Mathf.Clamp01(amount / 24f);
        }
        public void ShakeGroundSmash(float strength)
        {
            if (strength <= 0 || !CanAct) return;
            groundShakePower = Mathf.Max(groundShakePower * groundShakeRemaining / .7f, Mathf.Clamp01(strength));
            groundShakeRemaining = .7f;
        }
        public void ReceiveGroundSmash(float amount, Vector3 source, float force, float stun)
        {
            if (!CanAct) return;
            // This one-shot event is independent of ordinary contact-hit immunity.
            Damage(amount);
            Vector3 direction = transform.position - source; direction.y = 0;
            if (direction.sqrMagnitude < .001f) direction = -transform.forward;
            impactVelocity = direction.normalized * Mathf.Clamp(force, 0, 12);
            stunRemaining = Mathf.Max(stunRemaining, stun);
            impactShake = 1;
            blockFireUntilRelease = true;
            ShakeGroundSmash(1);
        }
        public void SetBody(GameObject visual)
        {
            crouchPose = new SurvivorCrouchPose(visual.transform, transform);
            bodyRenderers = visual.GetComponentsInChildren<Renderer>(true);
            body = bodyRenderers.Length > 0 ? bodyRenderers[0] : null;
            SetBodyVisible(!firstPerson);
        }

        public bool SetCrouching(bool crouching)
        {
            if (motor == null) motor = GetComponent<CharacterController>();
            if (!crouching && IsCrouching)
            {
                // Check only the added headroom; exclude the player's layer and triggers.
                float radius = motor.radius - .02f;
                if (Physics.CheckCapsule(transform.position + Vector3.up * (1.1f - radius),
                    transform.position + Vector3.up * (1.8f - radius), radius, WorldMask, QueryTriggerInteraction.Ignore))
                {
                    Notify("Khong du cho de dung day."); return false;
                }
            }
            IsCrouching = crouching;
            motor.height = crouching ? 1.1f : 1.8f;
            motor.center = Vector3.up * (motor.height * .5f);
            motor.stepOffset = crouching ? .2f : .3f;
            return true;
        }

        void SetBodyVisible(bool visible)
        {
            if (bodyRenderers != null)
            {
                foreach (Renderer renderer in bodyRenderers)
                    if (renderer != null) renderer.enabled = visible;
            }
            else if (body != null) body.enabled = visible;
        }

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
            if (!HasSelectedWeapon) { Notify("Chua co sung."); return; }
            if (gunHolstered)
            {
                return;
            }
            if (ammo == 0)
            {
                sounds.EmptyClick();
                Notify("Het dan du tru! Can nhat them hop dan de nap.");
                return;
            }
            if (magazine >= MagazineCapacity) { Notify("Bang dan da day (" + magazine + "/" + MagazineCapacity + ")."); return; }
            reloadRemaining = ReloadDuration;
            sounds.Reload(ReloadDuration);
            Notify("Dang nap dan...");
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
