// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
using UnityEngine;

namespace ForestSurvival
{
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(-50)]
    public class Survivor : MonoBehaviour, IDamageable
    {
        public Camera view;
        public Light flashlight;
        public Renderer body;
        Renderer[] bodyRenderers;
        public float health = 100f;
        [Header("Stamina")]
        public PlayerStamina stamina = new PlayerStamina();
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
            && GunEquipped && !Healing && !Reloading && Input.GetMouseButton(1);
        public bool hasGun;
        public bool hasRifle;
        public bool hasKnife;
        public bool KnifeEquipped { get; private set; }
        public int ReloadVariant { get; private set; }
        public float HealDuration => BurnerModel.Duration(BurnerModel.GetDefinition("Syringe"), BurnerModel.GetDefinition("Syringe").heal);
        public int KnifeAttackVariant { get; private set; }
        int knifeSwingCounter;
        public const float KnifeAttackSpeed = 2f;
        public const float KnifeFlourishSpeed = 2f;
        readonly KnifeDeflect deflect = new KnifeDeflect();
        public bool KnifeDeflecting => KnifeEquipped && deflect.Posing;
        public float KnifeDeflectAmount => KnifeDeflecting ? deflect.PoseAmount : 0;
        public int DeflectCount => deflect.Count;
        BurnerModel.Definition KnifeData => BurnerModel.GetDefinition("ButterflyKnife");
        int[] KnifeAttackFrames => KnifeAttackVariant == 0 ? KnifeData.attack : KnifeData.attack2;
        public float KnifeDuration => BurnerModel.Duration(KnifeData, KnifeAttackFrames) / KnifeAttackSpeed;
        public float KnifeHitProgress => ((KnifeAttackVariant == 0 ? KnifeData.attackHitFrame : KnifeData.attack2HitFrame) - KnifeAttackFrames[0]) / (float)(KnifeAttackFrames[1] - KnifeAttackFrames[0]);
        float healingRemaining, knifeRemaining, knifeCooldown, flourishRemaining, flourishDuration;
        public bool KnifeFlourishing => KnifeEquipped && flourishRemaining > 0;
        public bool KnifeOpening { get; private set; }
        public bool KnifeStowing { get; private set; }
        public float KnifeFlourishProgress => flourishDuration > 0 ? 1 - flourishRemaining / flourishDuration : 0;
        bool healingApplied, pendingKnifeHit;
        public bool Healing => healingRemaining > 0;
        public float HealingProgress => 1 - healingRemaining / HealDuration;
        public bool KnifeAttacking => knifeRemaining > 0;
        public float KnifeAttackProgress => 1 - knifeRemaining / KnifeDuration;
        public bool RifleSelected { get; private set; }
        public bool HasAnyWeapon => hasGun || hasRifle;
        public bool HasSelectedWeapon => RifleSelected ? hasRifle : hasGun;
        public int MagazineCapacity => RifleSelected ? 30 : 12;
        public float ReloadDuration
        {
            get
            {
                var data = BurnerModel.GetDefinition(RifleSelected ? "AKM" : "Beretta");
                return BurnerModel.Duration(data, ReloadVariant == 0 ? data.reload1 : data.reload2);
            }
        }
        public string WeaponName => KnifeEquipped ? "DAO BƯỚM" : RifleSelected ? "AKM" : "BERETTA";
        public void SelectWeapon(bool rifle, bool toggleIfSelected = false)
        {
            if (Healing) return;
            if (rifle ? !hasRifle : !hasGun) { Notify(rifle ? "Chua co AKM." : "Chua co Beretta."); return; }
            if (toggleIfSelected && RifleSelected == rifle && GunEquipped)
            {
                EquipGun(false);
                Notify("Da cat " + WeaponName + " — tay khong.");
                return;
            }
            reloadRemaining = 0;
            if (sounds != null) sounds.CancelReload();
            KnifeEquipped = false; KnifeStowing = false; knifeRemaining = 0; pendingKnifeHit = false; flourishRemaining = 0;
            deflect.Cancel();
            RifleSelected = rifle; gunHolstered = false; blockFireUntilRelease = true;
            nextShot = Time.time + .15f;
            Notify("Da chon " + WeaponName);
            if (sounds != null) sounds.DrawGun(rifle);
        }
        public bool gunHolstered;
        public bool GunEquipped => HasSelectedWeapon && !gunHolstered && !KnifeEquipped;
        public void SelectKnife()
        {
            if (Healing || !hasKnife || KnifeStowing) return;
            KnifeStowing = KnifeEquipped;
            deflect.Cancel();
            KnifeEquipped = true; gunHolstered = true; reloadRemaining = 0;
            knifeRemaining = 0; pendingKnifeHit = false; blockFireUntilRelease = true;
            flourishRemaining = 0;
            BeginKnifeFlourish(!KnifeStowing);
            if (sounds != null)
            {
                sounds.CancelReload();
                if (!KnifeStowing) sounds.DrawKnife();
            }
        }
        void BeginKnifeFlourish(bool opening)
        {
            if (!KnifeEquipped || Healing || KnifeAttacking || KnifeFlourishing) return;
            var data = BurnerModel.GetDefinition("ButterflyKnife");
            KnifeOpening = opening;
            flourishRemaining = flourishDuration = BurnerModel.Duration(data, opening ? data.draw : data.holster) / KnifeFlourishSpeed;
        }
        public bool SkipKnifeDraw()
        {
            if (!CanAct || !ForestRound.Active.IsPlaying || InventoryOpen || IsStunned || Healing
                || !KnifeFlourishing || !KnifeOpening || KnifeStowing) return false;
            flourishRemaining = 0; KnifeOpening = false;
            blockFireUntilRelease = true;
            if (sounds != null) sounds.CancelKnifeDraw();
            if (Equipment != null) Equipment.OnKnifeDrawSkipped();
            return true;
        }
        public void BeginKnifeAttack()
        {
            if (!CanAct || IsStunned || Healing || !KnifeEquipped || KnifeFlourishing || KnifeStowing || KnifeAttacking || KnifeDeflecting || knifeCooldown > 0 || !stamina.TrySpend(stamina.knifeSlashCost)) return;
            KnifeAttackVariant = knifeSwingCounter++ % 2;
            flourishRemaining = 0; knifeRemaining = KnifeDuration; knifeCooldown = KnifeDuration + .08f / KnifeAttackSpeed;
            if (sounds != null) sounds.KnifeSwing();
        }
        public void EquipGun(bool equip = true)
        {
            if (!HasSelectedWeapon) return;
            gunHolstered = !equip;
            deflect.Cancel();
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
        public PlayerAudio Sounds => sounds;
        float aimBlend;
        float yaw, pitch = 12f, vertical, nextShot, reloadRemaining;
        float orbitYaw, orbitPitch;
        float footstepTimer;
        int pistolMagazine, rifleMagazine;
        int magazine { get => RifleSelected ? rifleMagazine : pistolMagazine; set { if (RifleSelected) rifleMagazine = value; else pistolMagazine = value; } }
        bool firstPerson;
        bool blockFireUntilRelease;
        Vector3 impactVelocity;
        SurvivorHitFeedback hitFeedback;
        public Vector3 KnockbackVelocity => impactVelocity;
        // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
        public float PoisonFlash => hitFeedback!=null?hitFeedback.PoisonFlash:0;
        float stunRemaining, groundShakeRemaining, groundShakePower;
        public bool IsStunned => stunRemaining > 0;
        public float StunRemaining => stunRemaining;
        float impactRecoveryUntil, impactShake;
        public float DamageFlash => Mathf.Clamp01(impactShake);
        const int WorldMask = ~(1 << 2);

        void Start()
        {
            motor = GetComponent<CharacterController>();
            stamina.Reset();
            sounds = gameObject.AddComponent<PlayerAudio>();
            SetMenuPaused(!ForestRound.Active.IsPlaying);
        }

        void Update()
        {
            if (!CanAct) { deflect.Cancel(); InventoryOpen = false; sounds.StopGameplay(); aimBlend = 0; view.fieldOfView = 70; return; }
            if (!ForestRound.Active.IsPlaying) { deflect.Cancel(); return; }
            if (Input.GetKeyDown(KeyCode.Tab)) { SetInventory(!InventoryOpen); return; }
            sounds.SetPaused(InventoryOpen || Cursor.lockState != CursorLockMode.Locked);
            if (InventoryOpen || Cursor.lockState != CursorLockMode.Locked) { deflect.Cancel(); return; }
            stamina.Tick(Time.deltaTime);
            TickActions(Time.deltaTime);
            // HOC: Giảm thời gian choáng mỗi frame đang chơi; các hành động kiểm tra IsStunned để chặn input.
            stunRemaining = Mathf.Max(0, stunRemaining - Time.deltaTime);
            groundShakeRemaining = Mathf.Max(0, groundShakeRemaining - Time.deltaTime);
            if (crouchPose != null) crouchPose.Restore();
            if (Input.GetKeyDown(KeyCode.C)) SetCrouching(!IsCrouching);
            CrouchAmount = Mathf.MoveTowards(CrouchAmount, IsCrouching ? 1 : 0, Time.deltaTime * 7);
            if (!Input.GetMouseButton(0)) blockFireUntilRelease = false;
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectWeapon(true, true);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectWeapon(false, true);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SelectKnife();
            if (Input.GetKeyDown(KeyCode.V))
            {
                firstPerson = !firstPerson;
                orbitYaw = orbitPitch = 0;
            }
            float sensitivity = (IsAiming ? 1.05f : 2f) * GamePreferences.Sensitivity;
            bool freeLook = !firstPerson && !GunEquipped && !KnifeEquipped && Input.GetMouseButton(1);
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
                if (!IsStunned && !IsCrouching && Input.GetKeyDown(KeyCode.Space) && stamina.TrySpend(stamina.jumpCost))
                {
                    vertical = 6f;
                    if (sounds != null) sounds.Jump();
                }
            }
            vertical -= 18f * Time.deltaTime;
            bool sprinting = !IsStunned && !Healing && !IsCrouching && !IsAiming && move.sqrMagnitude > .01f
                && Input.GetKey(KeyCode.LeftShift) && stamina.TrySprint(Time.deltaTime);
            float speed = IsCrouching ? 1.8f : IsAiming ? 2.4f : sprinting ? 7f : 4f;
            // HOC: Choáng khóa di chuyển chủ động; knockback và trọng lực vẫn được cộng vào motor.Move.
            if (IsStunned) speed = 0;
            // HOC: Cộng QUÃNG ĐƯỜNG knockback vào displacement điều khiển. Không nhân ConsumeKnockbackStep thêm dt lần nữa.
            motor.Move((move.normalized * speed + Vector3.up * vertical) * Time.deltaTime + ConsumeKnockbackStep(Time.deltaTime));

            Vector3 actualMotion = motor.velocity; actualMotion.y = 0;
            if (!IsStunned && motor.isGrounded && move.sqrMagnitude > .01f && actualMotion.sqrMagnitude > .04f)
            {
                float stepInterval = IsCrouching ? .65f : sprinting ? .32f : .46f;
                footstepTimer -= Time.deltaTime;
                if (footstepTimer <= 0)
                {
                    footstepTimer = stepInterval;
                    if (sounds != null) sounds.Footstep(sprinting, IsCrouching);
                }
            }
            else
            {
                footstepTimer = Mathf.Min(footstepTimer, 0.15f);
            }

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
            if (Input.GetMouseButtonDown(0)) SkipKnifeDraw();
            if (KnifeEquipped && Input.GetMouseButtonDown(1)) BeginKnifeDeflect();
            if (Input.GetKeyDown(KeyCode.Q)) UseFood();
            if (Input.GetKeyDown(KeyCode.B)) UseBattery();
            TickReload(Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.R) && !KnifeEquipped) BeginReload();
        }

        public void TickReload(float dt)
        {
            if (!CanAct || dt <= 0) return;
            if (Reloading)
            {
                reloadRemaining = Mathf.Max(0, reloadRemaining - dt);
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
        }

        public void TickActions(float dt)
        {
            if (!CanAct || dt <= 0) return;
            deflect.Tick(dt);
            flourishRemaining = Mathf.Max(0, flourishRemaining - dt);
            if (KnifeStowing && flourishRemaining <= 0)
            {
                KnifeEquipped = false; KnifeStowing = false; KnifeOpening = false;
            }
            knifeCooldown = Mathf.Max(0, knifeCooldown - dt);
            if (Healing)
            {
                healingRemaining = Mathf.Max(0, healingRemaining - dt);
                if (!healingApplied && HealingProgress >= .6f)
                {
                    health = Mathf.Min(100, health + 35);
                    healingApplied = true;
                    if (sounds != null) sounds.Heal();
                    Notify("Đã tiêm: +35 HP.");
                }
            }
            if (KnifeAttacking)
            {
                float before = KnifeAttackProgress;
                knifeRemaining = Mathf.Max(0, knifeRemaining - dt);
                if (before < KnifeHitProgress && KnifeAttackProgress >= KnifeHitProgress) pendingKnifeHit = true;
            }
        }

        void LateUpdate()
        {
            if (!CanAct || !ForestRound.Active.IsPlaying || InventoryOpen || Cursor.lockState != CursorLockMode.Locked) return;
            Quaternion rotation = Quaternion.Euler(Mathf.Clamp(pitch + orbitPitch, -65f, 75f), yaw + orbitYaw, 0);
            Vector3 eye = transform.position + Vector3.up * (1.65f - .6f * CrouchAmount);
            aimBlend = Mathf.MoveTowards(aimBlend, IsAiming ? 1 : 0, Time.deltaTime * 7);
            view.fieldOfView = Mathf.Lerp(70, firstPerson ? 58 : 50, aimBlend);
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
            if (pendingKnifeHit)
            {
                pendingKnifeHit = false;
                if (KnifeEquipped && Physics.SphereCast(eye, .18f, view.transform.forward, out RaycastHit melee, 1.65f, WorldMask, QueryTriggerInteraction.Ignore))
                {
                    IDamageable target = melee.collider.GetComponentInParent<IDamageable>();
                    if (target != null)
                    {
                        target.TakeDamage(35, melee.point);
                        HitMarkerUntil = Time.time + .15f;
                        if (sounds != null) sounds.MeleeHit();
                    }
                }
            }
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
                if (Healing) return;
                if (KnifeEquipped)
                {
                    BeginKnifeAttack();
                    return;
                }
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
            if (!CanAct || IsStunned || !ForestRound.Active.IsPlaying || InventoryOpen || Healing || !GunEquipped || Reloading || magazine <= 0 || Time.time < nextShot) return;
            // Check before ammo, sound, tracer and damage: a denied shot has no side effects.
            if (!stamina.TrySpend(RifleSelected ? stamina.rifleShotCost : stamina.pistolShotCost)) return;
            magazine--; nextShot = Time.time + (RifleSelected ? .10f : .22f);
            if (sounds != null) sounds.Fire(RifleSelected); LastShotTime = Time.time;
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

        // HOC: Trừ HP, xét chế độ bất tử phòng tập, báo thua khi HP về 0. Không tự thêm knockback.
        public void Damage(float amount)
        {
            if (amount <= 0 || !CanAct) return;
            health = Mathf.Max(PracticeInvulnerable ? 1 : 0, health - amount);
            if (sounds != null) sounds.Hurt();
            if (health <= 0) ForestRound.Active.NightDirector.PlayerDefeated();
        }
        // HOC: Điểm vào chung của IDamageable; xử lý HP theo lớp nhận damage.
        public void TakeDamage(float amount, Vector3 hitPoint) { Damage(amount); }
        // HOC: Đổi vận tốc đẩy lùi thành QUÃNG ĐƯỜNG trong dt, tính cả trường hợp dừng giữa frame. Kết quả cộng trực tiếp vào motor.Move.
        public Vector3 ConsumeKnockbackStep(float dt)
        {
            if(dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return Vector3.zero;
            float speed=impactVelocity.magnitude;if(speed<.0001f){impactVelocity=Vector3.zero;return Vector3.zero;}
            // HOC: Ở knockback, drag là gia tốc hãm tuyến tính 13 m/s², khác hệ số lực cản bậc hai của cầu độc.
            const float drag=13;
            // Integrate deceleration, including the exact stop inside a long frame.
            // HOC: t_di_chuyển = min(dt, v/a). Không tích phân quá thời điểm vận tốc về 0.
            float movingTime=Mathf.Min(dt,speed/drag);
            Vector3 direction=impactVelocity/speed;
            Vector3 distance=direction*(speed*movingTime-.5f*drag*movingTime*movingTime);
            impactVelocity=direction*Mathf.Max(0,speed-drag*dt);return distance;
        }
        // HOC: Trừ máu và lấy hướng ngang từ vận tốc đạn/hướng nổ để đẩy. Không dùng miễn hit 0,25 giây của ReceiveImpact.
        public void ReceiveToxicImpact(float amount, Vector3 incomingVelocity, float force)
        {
            if(amount<=0||!CanAct||!ForestRound.Active.SimulationRunning)return;
            Damage(amount);
            Vector3 push=Vector3.ProjectOnPlane(incomingVelocity,Vector3.up);
            if(push.sqrMagnitude<.001f)push=-transform.forward;
            impactVelocity=push.normalized*Mathf.Clamp(force,0,12);
            impactShake=Mathf.Max(impactShake,.7f);
            ShakeGroundSmash(.3f);
        }
        // HOC: Damage theo tick vũng độc; không áp dụng knockback cho mỗi tick. Nháy xanh chỉ là phản hồi hình ảnh.
        public void ReceivePoisonTick(float amount,Vector3 point)
        {
            if(amount<=0||!CanAct||!ForestRound.Active.SimulationRunning)return;
            Damage(amount);
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            if(hitFeedback==null){hitFeedback=gameObject.AddComponent<SurvivorHitFeedback>();if(bodyRenderers!=null)hitFeedback.Bind(bodyRenderers);}
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            hitFeedback.PoisonTick();
        }
        // HOC: Mở cửa sổ phản đòn nếu người chơi đủ điều kiện hành động, không choáng và đang cầm dao.
        public bool BeginKnifeDeflect()
        {
            if (!CanAct || !ForestRound.Active.IsPlaying || InventoryOpen || !KnifeEquipped || Healing || IsStunned
                || KnifeFlourishing || KnifeStowing || KnifeAttacking) return false;
            return deflect.Begin();
        }
        // HOC: Kiểm tra trạng thái dao, cửa sổ phản đòn và góc quay mặt. Trả true để cầu lửa đổi chủ và bật ngược.
        public bool TryDeflect(Vector3 source, bool projectile = false)
        {
            if (!CanAct || !ForestRound.Active.IsPlaying || InventoryOpen || !KnifeEquipped || Healing || IsStunned
                || KnifeFlourishing || KnifeStowing || KnifeAttacking || !deflect.ActiveFor(projectile)) return false;
            Vector3 incoming = source - transform.position; incoming.y = 0;
            Vector3 facing = BodyLookRotation * Vector3.forward; facing.y = 0;
            if (incoming.sqrMagnitude < .0001f || Vector3.Dot(facing.normalized, incoming.normalized) < .35f) return false;
            int previousCount = deflect.Count;
            if (!deflect.Consume(projectile)) return false;
            if (deflect.Count != previousCount)
            {
                if (sounds != null) sounds.Deflect();
                if (Equipment != null) Equipment.OnDeflect();
            }
            return true;
        }
        public bool ReceiveMeleeImpact(float amount, Vector3 source, float force)
        {
            if (amount <= 0 || !CanAct) return false;
            if (TryDeflect(source)) return true;
            ReceiveImpact(amount, source, force);
            return false;
        }
        // HOC: Hit thông thường/cầu lửa: miễn hit ngắn 0,25 giây, trừ HP rồi đặt vận tốc đẩy trên mặt phẳng ngang.
        public void ReceiveImpact(float amount, Vector3 source, float force)
        {
            if (!CanAct || amount <= 0 || Time.time < impactRecoveryUntil) return;
            // HOC: Hai cầu lửa gần như đồng thời có thể chỉ gây một hit do miễn hit 0,25 giây ở player.
            impactRecoveryUntil = Time.time + .25f;
            Damage(amount);
            Vector3 direction = transform.position - source; direction.y = 0;
            impactVelocity = direction.normalized * Mathf.Clamp(force, 0, 8);
            impactShake = Mathf.Clamp01(amount / 24f);
        }
        // HOC: Chỉ phản hồi camera; có thể bỏ qua khi học vật lý, không thay đổi quỹ đạo/damage.
        public void ShakeGroundSmash(float strength)
        {
            if (strength <= 0 || !CanAct) return;
            groundShakePower = Mathf.Max(groundShakePower * groundShakeRemaining / .7f, Mathf.Clamp01(strength));
            groundShakeRemaining = .7f;
        }
        // HOC: Cú đập có xử lý riêng: cả rìa 0 damage vẫn bị đẩy và choáng. Hủy deflect/đòn dao và yêu cầu nhả nút bắn.
        public void ReceiveGroundSmash(float amount, Vector3 source, float force, float stun)
        {
            if (!CanAct) return;
            deflect.Cancel();
            // This one-shot event is independent of ordinary contact-hit immunity.
            Damage(amount);
            Vector3 direction = transform.position - source; direction.y = 0;
            if (direction.sqrMagnitude < .001f) direction = -transform.forward;
            impactVelocity = direction.normalized * Mathf.Clamp(force, 0, 12);
            // HOC: Giữ thời gian choáng dài hơn giữa hiệu ứng hiện tại và cú mới, thay vì cộng dồn không giới hạn.
            stunRemaining = Mathf.Max(stunRemaining, stun);
            knifeRemaining = 0; pendingKnifeHit = false;
            impactShake = 1;
            blockFireUntilRelease = true;
            ShakeGroundSmash(1);
        }
        public void SetBody(GameObject visual)
        {
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            crouchPose = new SurvivorCrouchPose(visual.transform, transform);
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            bodyRenderers = visual.GetComponentsInChildren<Renderer>(true);
            if(hitFeedback==null)hitFeedback=GetComponent<SurvivorHitFeedback>()??gameObject.AddComponent<SurvivorHitFeedback>();
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            hitFeedback.Bind(bodyRenderers);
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
            deflect.Cancel();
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
            if (InventoryOpen) deflect.Cancel();
            prompt = ""; selectedLoot = null;
            Cursor.lockState = InventoryOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = InventoryOpen;
            sounds.SetPaused(InventoryOpen);
            if (InventoryOpen) { aimBlend = 0; view.fieldOfView = 70; }
        }
        public void BeginReload()
        {
            if (!CanAct || Healing || KnifeEquipped || Reloading) return;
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
            ReloadVariant = Random.Range(0, 2);
            reloadRemaining = ReloadDuration;
            if (sounds != null) sounds.Reload(ReloadDuration);
            Notify("Dang nap dan...");
        }
        public void UseFood(int slot = -1)
        {
            if (!CanAct || Healing) return;
            if (health >= 100) { Notify("Mau da day — giu lai vat pham."); return; }
            bool used = slot < 0 ? Inventory.Consume(SupplyKind.Food, 1) : Inventory[slot].Kind == SupplyKind.Food && Inventory.RemoveAt(slot, 1);
            if (!used) { Notify("Khong con vat pham hoi mau."); return; }
            reloadRemaining = 0; if (sounds != null) sounds.CancelReload();
            healingRemaining = HealDuration; healingApplied = false; blockFireUntilRelease = true;
            deflect.Cancel();
            if (KnifeStowing) { KnifeEquipped = false; KnifeStowing = false; }
            knifeRemaining = 0; pendingKnifeHit = false; flourishRemaining = 0;
            if (InventoryOpen) SetInventory(false);
            Notify("Đang tiêm hồi máu…");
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
