// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival
{
    [RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public partial class ForestEnemy : MonoBehaviour, IDamageable
    {
        public enum State { Patrol, Detect, Chase, Attack, Recover, DashWarning, Dash, Stunned, Dead, Ranged, GroundSmash, SmashRecovery }
        public State CurrentState { get; private set; }
        public CreatureKind Kind { get; private set; }
        public bool IsBoss => Kind == CreatureKind.DeerBoss;
        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        public float HealthFraction => MaxHealth > 0 ? Health / MaxHealth : 0;
        public float AttackProgress => duration > 0 ? Mathf.Clamp01(elapsed / duration) : 0;
        public string SkillLabel => CurrentState == State.Stunned ? "BOSS NAI - CHOANG" : "BOSS NAI";
        NavMeshAgent agent;
        CapsuleCollider hitbox;
        Survivor player;
        FirstNightDirector director;
        FirstNightConfig config;
        CreatureRig rig;
        Renderer[] renderers;
        MaterialPropertyBlock tint;
        TrailRenderer leftTrail, rightTrail;
        Material effectMaterial;
        AudioSource voice;
        readonly FireballController[] heldFireballs = new FireballController[2];
        public static bool BossArrivalAnnounced = false;
        AudioClip spawnClip, attackClip, hurtClip, deathClip;
        AudioClip[] zombieHurtClips;
        float lastHurtSoundTime;
        AudioClip bossArrivalClip, bossMeleeClip, bossDashClip, bossRangedClip, bossHurtClip, bossDeathClip;
        readonly RaycastHit[] hits = new RaycastHit[32];
        Vector3 home, lastKnown, dashDirection, rangedTarget, knockback, previousContact;
        float elapsed, duration, pathWait, dashWait, rangedWait, memory, flashRemaining, corpseTime;
        bool attackHit, released, wasPaused;
        int attackVariant;
        // Match the actual reach of the authored mouth/weapon/hand poses. Starting an
        // attack outside this distance makes a stationary target impossible to hit.
        public float MeleeRange => Kind == CreatureKind.Reaper ? 1.5f : IsBoss ? 1.6f * BossScale : 1.8f;
        public float BossScale => IsBoss && config != null ? config.bossScale : 1;
        float Range => MeleeRange;
        public float AttackDuration => Kind == CreatureKind.Wolf ? .95f : IsBoss ? 1.75f / Mathf.Max(.1f, config != null ? config.bossMeleeSpeed : 1) : 1.4f;
        public float AttackDamage => Kind == CreatureKind.Wolf ? config.wolfDamage : IsBoss ? config.hunterDamage : config.zombieDamage;

        // HOC: Gắn chủ sở hữu và dữ liệu khởi tạo. Owner dùng để bỏ qua collider của chính người bắn.
        public void Initialize(FirstNightDirector owner, bool boss)
        {
            rig = GetComponentInChildren<CreatureRig>();
            Initialize(owner, boss ? CreatureKind.DeerBoss : rig != null ? rig.kind : CreatureKind.Reaper);
        }
        // HOC: Gắn chủ sở hữu và dữ liệu khởi tạo. Owner dùng để bỏ qua collider của chính người bắn.
        public void Initialize(FirstNightDirector owner, CreatureKind kind)
        {
            director = owner; config = owner.Config; player = ForestRound.Active.player; Kind = kind;
            Health = MaxHealth = IsBoss ? config.hunterHealth : kind == CreatureKind.Wolf ? config.wolfHealth : config.zombieHealth;
            agent = GetComponent<NavMeshAgent>(); hitbox = GetComponent<CapsuleCollider>();
            agent.radius = IsBoss ? .55f * BossScale : .4f; agent.height = IsBoss ? 2.5f * BossScale : kind == CreatureKind.Wolf ? 1.2f : 2.1f;
            agent.speed = IsBoss ? config.hunterSpeed : kind == CreatureKind.Wolf ? config.wolfSpeed : config.zombieSpeed;
            agent.acceleration = kind == CreatureKind.Wolf ? 18 : 10; agent.angularSpeed = kind == CreatureKind.Wolf ? 480 : 300;
            agent.stoppingDistance = Range * .83f; agent.autoBraking = true;
            hitbox.height = agent.height; hitbox.radius = agent.radius; hitbox.center = Vector3.up * agent.height * .5f;
            rig = GetComponentInChildren<CreatureRig>();
            if (IsBoss && rig != null) rig.transform.localScale = Vector3.one * BossScale;
            if (kind == CreatureKind.Wolf) { hitbox.direction = 2; hitbox.height = 2.25f; hitbox.center = new Vector3(0,.72f,.03f); }
            renderers = GetComponentsInChildren<SkinnedMeshRenderer>(); tint = new MaterialPropertyBlock();
            voice = gameObject.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.spatialBlend = 1;
            voice.minDistance = IsBoss ? 6 : 3; voice.maxDistance = IsBoss ? 60 : 35; voice.rolloffMode = AudioRolloffMode.Linear;
            voice.pitch = 1f;
            home = transform.position; lastKnown = player.transform.position; memory = 8; dashWait = 6; rangedWait = 2;
            effectMaterial = new Material(Shader.Find("Sprites/Default"));

            if (IsBoss)
            {
                bossArrivalClip = Resources.Load<AudioClip>("Audio/Monsters/BossNai/BossNai_Spawn") ?? Resources.Load<AudioClip>("Audio/Boss/DeerBossArrival");
                bossMeleeClip = Resources.Load<AudioClip>("Audio/Monsters/BossNai/BossNai_Melee") ?? Resources.Load<AudioClip>("Audio/Boss/DeerBossMelee");
                bossDashClip = Resources.Load<AudioClip>("Audio/Monsters/BossNai/BossNai_Dash") ?? Resources.Load<AudioClip>("Audio/Boss/DeerBossDash");
                bossRangedClip = Resources.Load<AudioClip>("Audio/Monsters/BossNai/BossNai_Ranged") ?? Resources.Load<AudioClip>("Audio/Boss/DeerBossRanged");
                bossHurtClip = Resources.Load<AudioClip>("Audio/Monsters/BossNai/BossNai_Hurt") ?? Resources.Load<AudioClip>("Audio/Boss/DeerBossHurt");
                bossDeathClip = Resources.Load<AudioClip>("Audio/Monsters/BossNai/BossNai_Death") ?? Resources.Load<AudioClip>("Audio/Boss/DeerBossDeath");

                // Warning roar across the entire arena when boss appears for the first time
                if (!BossArrivalAnnounced)
                {
                    BossArrivalAnnounced = true;
                    if (bossArrivalClip != null)
                    {
                        voice.spatialBlend = .25f;
                        voice.pitch = 1f;
                        voice.PlayOneShot(bossArrivalClip, 1f);
                    }
                }

            }
            else if (kind == CreatureKind.Wolf)
            {
                spawnClip = Resources.Load<AudioClip>("Audio/Monsters/Wolf/Wolf_Spawn") ?? Resources.Load<AudioClip>("Audio/Monsters/WolfSpawn");
                attackClip = Resources.Load<AudioClip>("Audio/Monsters/Wolf/Wolf_Attack") ?? Resources.Load<AudioClip>("Audio/Monsters/WolfAttack");
                hurtClip = Resources.Load<AudioClip>("Audio/Monsters/Wolf/Wolf_Hurt") ?? Resources.Load<AudioClip>("Audio/Monsters/WolfHurt");
                deathClip = Resources.Load<AudioClip>("Audio/Monsters/Wolf/Wolf_Death") ?? Resources.Load<AudioClip>("Audio/Monsters/WolfDeath");

                if (spawnClip != null)
                {
                    voice.spatialBlend = .9f;
                    voice.pitch = 1f;
                    voice.PlayOneShot(spawnClip, .85f);
                }
            }
            else // Zombie (Reaper)
            {
                spawnClip = Resources.Load<AudioClip>("Audio/Monsters/Zombie/Zombie_Spawn") ?? Resources.Load<AudioClip>("Audio/Monsters/ReaperSpawn");
                attackClip = Resources.Load<AudioClip>("Audio/Monsters/Zombie/Zombie_Attack") ?? Resources.Load<AudioClip>("Audio/Monsters/ReaperAttack");
                hurtClip = Resources.Load<AudioClip>("Audio/Monsters/Zombie/Zombie_Hurt") ?? Resources.Load<AudioClip>("Audio/Monsters/ReaperHurt");
                deathClip = Resources.Load<AudioClip>("Audio/Monsters/Zombie/Zombie_Death") ?? Resources.Load<AudioClip>("Audio/Monsters/ReaperDeath");

                zombieHurtClips = new AudioClip[]
                {
                    hurtClip,
                    Resources.Load<AudioClip>("Audio/Monsters/Zombie/Zombie_Hurt2"),
                    Resources.Load<AudioClip>("Audio/Monsters/Zombie/Zombie_Hurt3"),
                    Resources.Load<AudioClip>("Audio/Monsters/Zombie/Zombie_Hurt4")
                };

                if (spawnClip != null)
                {
                    voice.spatialBlend = .95f;
                    voice.pitch = 1f;
                    voice.PlayOneShot(spawnClip, .8f);
                }
            }

            if (kind == CreatureKind.Reaper && rig != null)
            { leftTrail = BladeTrail(rig.leftBlade); rightTrail = BladeTrail(rig.rightBlade); }
            ChangeState(State.Detect, IsBoss ? 1.2f : .55f);
            if (IsBoss) InitializeSmashGlow();
        }
        TrailRenderer BladeTrail(Transform tip)
        {
            var trail = tip.gameObject.AddComponent<TrailRenderer>(); trail.sharedMaterial = effectMaterial;
            trail.time = .14f; trail.minVertexDistance = .06f; trail.startWidth = .22f; trail.endWidth = .005f;
            trail.startColor = new Color(.65f,.9f,1,.6f); trail.endColor = new Color(.2f,.6f,1,0); trail.emitting = false;
            return trail;
        }
        void Update() { Tick(Time.deltaTime); }
        // HOC: Bước mô phỏng theo dt (giây). Kiểm tra pause/trạng thái trước; cập nhật thời gian, chuyển động và va chạm.
        public void Tick(float dt)
        {
            if (director == null || ForestRound.Active == null) return;
            bool paused = !ForestRound.Active.SimulationRunning;
            if (paused)
            {
                if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
                if (!wasPaused) { voice.Pause(); SetTrails(false); }
                wasPaused = true; return;
            }
            if (wasPaused) { voice.UnPause(); wasPaused = false; SetAgentMovement(); }
            if (CurrentState == State.Dead)
            {
                UpdateSmashGlow(0);
                corpseTime += dt;
                flashRemaining -= dt; UpdateTint();
                rig?.Sample(0, State.Dead, corpseTime / 1.1f, 0, dt);
                if (corpseTime > 4) transform.position -= Vector3.up * dt * .4f;
                if (corpseTime > 6) Destroy(gameObject);
                return;
            }
            if (!agent.enabled || !agent.isOnNavMesh) return;
            float previousPhase = AttackProgress;
            elapsed += dt; pathWait -= dt; dashWait -= dt; rangedWait -= dt; memory -= dt; flashRemaining -= dt;
            if (!IsAirborne && knockback.sqrMagnitude > .001f)
            { MoveSwept(knockback.normalized, knockback.magnitude * dt); knockback = Vector3.MoveTowards(knockback, Vector3.zero, dt * 14); }
            Vector3 delta = player.transform.position - transform.position; delta.y = 0;
            float distance = delta.magnitude;
            bool visible = distance < 32 && HasSight();
            if (visible || (Time.time - player.LastShotTime < .6f && distance < 42))
            { lastKnown = player.transform.position; memory = 7; if (CurrentState == State.Patrol) ChangeState(State.Detect, .5f); }
            UpdateTint();
            switch (CurrentState)
            {
                case State.Patrol:
                    if (pathWait <= 0 && (!agent.hasPath || agent.remainingDistance < 1))
                    {
                        Vector2 offset = Random.insideUnitCircle * 6;
                        if (NavMesh.SamplePosition(home + new Vector3(offset.x,0,offset.y), out NavMeshHit patrol, 3, NavMesh.AllAreas)) MoveTo(patrol.position);
                        pathWait = 2;
                    }
                    break;
                case State.Detect:
                    Face(delta, dt); if (elapsed >= duration) ChangeState(State.Chase); break;
                case State.Chase:
                    if (distance <= Range && visible) { BeginAttack(); break; }
                    if (IsBoss && visible && distance > 5 && distance < 25 && rangedWait <= 0)
                    { BeginRanged(); break; }
                    if (IsBoss && visible && distance > 5 && distance < 14 && dashWait <= 0)
                    {
                        BeginGroundSmash(); break;
                    }
                    if (memory <= 0 && !IsBoss) { home = transform.position; ChangeState(State.Patrol); break; }
                    if (pathWait <= 0) { MoveTo(IsBoss ? player.transform.position : lastKnown); pathWait = .2f; }
                    break;
                case State.Attack:
                    if (AttackProgress < .25f) Face(delta, dt);
                    // Sweep several pose samples even on a slow frame; one attack can damage only once.
                    float from = Mathf.Max(previousPhase, .40f), to = Mathf.Min(AttackProgress, .68f);
                    if (to >= from && previousPhase < .68f && AttackProgress >= .40f)
                    {
                        int steps = Mathf.Max(1, Mathf.CeilToInt((to - from) / .035f));
                        for (int i = 0; i <= steps; i++)
                        {
                            float phase = Mathf.Lerp(from, to, (float)i / steps);
                            rig?.Sample(0, State.Attack, phase, attackVariant, 0);
                            if (Kind == CreatureKind.Wolf && phase < .55f) MoveSwept(transform.forward, .35f / (steps + 1) * Mathf.Clamp01((to - from) / .15f));
                            CheckMelee();
                        }
                    }
                    SetTrails(AttackProgress >= .34f && AttackProgress <= .7f);
                    if (elapsed >= duration) ChangeState(State.Recover, IsBoss ? 1.05f : Kind == CreatureKind.Wolf ? .55f : .65f);
                    break;
                case State.Ranged:
                    // Lock aim for the final ~0.3 seconds so sideways movement can dodge.
                    if (AttackProgress < .66f) { Face(delta, dt); rangedTarget = player.transform.position + Vector3.up * .95f; }
                    if (!released && AttackProgress >= CreatureRig.RangedReleasePhase)
                    {
                        rig?.Sample(0, State.Ranged, CreatureRig.RangedReleasePhase, 0, 0);
                        UpdateHeldFireballs(1); ReleaseFireballs(); released = true;
                    }
                    if (elapsed >= duration) { rangedWait = config.rangedCooldown; ChangeState(State.Recover, .8f); }
                    break;
                case State.DashWarning:
                    if (elapsed >= duration) BeginSmashLeap(); break;
                case State.Dash:
                    TickSmashLeap(dt);
                    break;
                case State.GroundSmash:
                    if (!smashImpacted && AttackProgress >= CreatureRig.SmashContactPhase)
                    {
                        rig?.Sample(0, State.GroundSmash, CreatureRig.SmashContactPhase, 0, 0);
                        OnGroundSmashImpact();
                    }
                    if (elapsed >= duration) { ChangeState(State.SmashRecovery, config.smashRecovery); PlayVoice(bossMeleeClip, .6f, .9f); }
                    break;
                case State.SmashRecovery:
                    if (elapsed >= duration) { dashWait = config.dashCooldown; ChangeState(State.Chase); }
                    break;
                case State.Recover:
                case State.Stunned:
                    if (elapsed >= duration) ChangeState(State.Chase); break;
            }
            rig?.Sample(CurrentState == State.Chase || CurrentState == State.Patrol ? agent.velocity.magnitude : CurrentState == State.Dash ? config.dashSpeed : 0,
                CurrentState, AttackProgress, attackVariant, dt);
            if (CurrentState == State.Ranged && !released) UpdateHeldFireballs(elapsed / config.fireballChargeTime);
            if (IsBoss) UpdateSmashGlow(dt);
        }
        void BeginAttack()
        {
            attackVariant++; attackHit = false;
            Face(player.transform.position - transform.position, 1); ChangeState(State.Attack, AttackDuration);
            rig?.Sample(0, State.Attack, .4f, attackVariant, 0); previousContact = ContactPoint();
            rig?.Sample(0, State.Attack, 0, attackVariant, 0);
            voice.pitch = 1f;
            if (IsBoss && bossMeleeClip != null)
            {
                voice.spatialBlend = 1f;
                voice.PlayOneShot(bossMeleeClip, .9f);
            }
            else if (attackClip != null)
            {
                voice.spatialBlend = 1f;
                voice.PlayOneShot(attackClip, .85f);
            }
        }
        // HOC: Boss nai tạo đúng hai cầu lửa, ghi đè tốc độ/damage từ FirstNightConfig rồi giữ tại hai tay.
        void BeginRanged()
        {
            released = false; rangedTarget = player.transform.position + Vector3.up * .95f;
            ChangeState(State.Ranged, config.fireballChargeTime / CreatureRig.RangedReleasePhase); PlayVoice(bossRangedClip, .9f, .85f);
            var prefab = config.fireballPrefab != null ? config.fireballPrefab : Resources.Load<GameObject>("Fireball/Fireball");
            if (prefab == null || prefab.GetComponent<FireballController>() == null)
            { Debug.LogError("BossNai requires the Fireball prefab.", this); rangedWait = config.rangedCooldown; ChangeState(State.Recover, .8f); return; }
            for (int i = 0; i < 2; i++)
            {
                var ball = Instantiate(prefab, HandFireballPosition(i), transform.rotation).GetComponent<FireballController>();
                ball.transform.SetParent(ForestRound.Active.transform, true);
                ball.speed = config.rangedSpeed; ball.damage = config.rangedDamage; ball.playerImpactForce = config.bossFireballKnockback;
                ball.sizeMultiplier = config.bossFireballScale;
                ball.cancelOnOwnerDeath = true; ball.HoldForCharge(transform); heldFireballs[i] = ball;
            }
        }
        Vector3 ContactPoint()
        {
            if (rig == null) return transform.position + transform.forward * Range + Vector3.up;
            if (Kind == CreatureKind.Wolf) return rig.mouth.position;
            if (Kind == CreatureKind.Reaper) return (attackVariant % 2 == 0 ? rig.rightBlade : rig.leftBlade).position;
            if (rig.compactBossMelee) return (attackVariant % 2 == 0 ? rig.rightBlade : rig.leftBlade).position;
            return rig.bones[11].position;
        }
        void CheckMelee()
        {
            Vector3 contact = ContactPoint();
            float radius = Kind == CreatureKind.Wolf ? .32f : IsBoss ? .55f * BossScale : .28f;
            Vector3 basePoint = rig != null && IsBoss ? rig.bones[8].position
                : Kind == CreatureKind.Reaper && rig != null ? rig.bones[attackVariant % 2 == 0 ? 11 : 8].position : contact;
            if (IsBoss && rig != null && rig.compactBossMelee)
                basePoint=rig.bones[attackVariant % 2 == 0 ? 11 : 8].position;
            bool touches = CreatureCombat.TouchesPlayer(player, previousContact, contact, radius)
                || CreatureCombat.TouchesPlayer(player, basePoint, contact, radius);
            if (!attackHit && touches && HasSight() && Vector3.Dot(transform.forward, (player.transform.position - transform.position).normalized) > .05f)
            { player.ReceiveMeleeImpact(AttackDamage, transform.position, IsBoss ? 6 : Kind == CreatureKind.Wolf ? 2.8f : 3.8f); attackHit = true; }
            previousContact = contact;
        }
        // HOC: Lấy vị trí xương bàn tay làm gốc phóng; đây là liên kết tọa độ giữa animation và projectile.
        Vector3 HandFireballPosition(int index)
        {
            Vector3 hand = rig != null ? rig.bones[index == 0 ? (int)CreatureBone.LeftHand : (int)CreatureBone.RightHand].position
                : transform.position + Vector3.up * 2.5f + transform.right * (index == 0 ? .6f : -.6f);
            return hand + Vector3.up * (.24f * config.bossFireballScale) + transform.forward * (.12f * BossScale);
        }
        // HOC: Mỗi frame đang tích tụ, cập nhật vị trí hai cầu theo tay và tiến độ charge.
        void UpdateHeldFireballs(float progress)
        {
            for (int i = 0; i < heldFireballs.Length; i++)
                if (heldFireballs[i] != null) heldFireballs[i].SetChargePose(HandFireballPosition(i), progress);
        }
        // HOC: Thả hai viên tới điểm ngắm đã chốt. Xóa tham chiếu held để đổi state không hủy đạn đã bắn.
        void ReleaseFireballs()
        {
            for (int i = 0; i < heldFireballs.Length; i++)
            {
                var ball = heldFireballs[i];
                if (ball != null) ball.Release(rangedTarget - ball.transform.position);
                heldFireballs[i] = null;
            }
        }
        // HOC: Chỉ hủy những viên còn đang giữ trên tay khi boss đổi trạng thái/chết.
        void CancelHeldFireballs()
        {
            for (int i = 0; i < heldFireballs.Length; i++)
            {
                if (heldFireballs[i] != null) heldFireballs[i].Cancel();
                heldFireballs[i] = null;
            }
        }
        // HOC: Kiểm tra đường nhìn để boss không bắt đầu đánh xuyên vật cản.
        bool HasSight() => CreatureCombat.ClearPath(transform.position + Vector3.up * (Kind == CreatureKind.Wolf ? .85f : 1.3f), player.transform.position + Vector3.up, transform, player);
        // HOC: Đồng bộ Transform và Rigidbody khi projectile tự di chuyển. Ở AI nai, hàm cùng tên giao điểm đích cho NavMeshAgent.
        void MoveTo(Vector3 destination)
        {
            if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, 5, NavMesh.AllAreas)) return;
            agent.isStopped = false; agent.SetDestination(hit.position);
        }
        bool MoveSwept(Vector3 direction, float distance)
        {
            if (distance <= 0) return false;
            Vector3 start = transform.position;
            bool blocked = agent.Raycast(start + direction * distance, out NavMeshHit navHit);
            float allowed = blocked ? Mathf.Max(0, Vector3.Distance(start, navHit.position) - .06f) : distance;
            float radius = agent.radius * .95f;
            int count = Physics.CapsuleCastNonAlloc(start + Vector3.up * (radius + .1f), start + Vector3.up * (agent.height - radius), radius,
                direction, hits, distance + .06f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var c = hits[i].collider;
                if (c.transform.IsChildOf(transform) || c.transform.IsChildOf(player.transform) || c == ForestRound.Active.Landscape.GroundCollider) continue;
                blocked = true; allowed = Mathf.Min(allowed, Mathf.Max(0, hits[i].distance - .06f));
            }
            if (count == hits.Length) { blocked = true; allowed = 0; }
            agent.Move(direction * allowed); return blocked;
        }
        // HOC: Đổi state, đặt lại đồng hồ; thoát bay/tích tụ thì dọn đúng trạng thái trước để tránh kẹt agent/đạn.
        void ChangeState(State state, float seconds = 0)
        {
            if (IsAirborne && state != State.Dash) CancelSmashLeap();
            if (CurrentState == State.Ranged) CancelHeldFireballs();
            CurrentState = state; elapsed = 0; duration = seconds;
            SetAgentMovement(); SetTrails(false);
            if (state == State.Dash) previousContact = transform.position + Vector3.up;
        }
        // HOC: Chỉ cho agent tự chạy trong Chase/Patrol; khi đánh thì dừng.
        void SetAgentMovement()
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            { agent.isStopped = CurrentState != State.Chase && CurrentState != State.Patrol; agent.updateRotation = !agent.isStopped; }
        }
        // HOC: Xoay hướng boss trên mặt phẳng ngang. Không phải lực đẩy hoặc vận tốc bay của projectile.
        void Face(Vector3 direction, float dt)
        {
            direction.y = 0;
            if (direction.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Mathf.Min(1, dt * (IsBoss ? 4 : 8)));
        }
        void Cue(bool charge) { if (ForestRound.Active.Soundscape != null) ForestRound.Active.Soundscape.Cue(voice, charge); }
        void PlayVoice(AudioClip clip, float volume, float spatialBlend)
        {
            if (clip == null || voice == null) return;
            voice.spatialBlend = spatialBlend; voice.pitch = 1f; voice.PlayOneShot(clip, volume);
        }
        void SetTrails(bool enabled)
        {
            if (leftTrail != null) leftTrail.emitting = enabled && attackVariant % 2 != 0;
            if (rightTrail != null) rightTrail.emitting = enabled && attackVariant % 2 == 0;
        }
        void UpdateTint()
        {
            Color color = flashRemaining > 0 ? new Color(1,.45f,.4f) : CurrentState == State.Stunned ? new Color(.65f,.8f,1) : Color.white;
            tint.SetColor("_Color", color);
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            foreach (var renderer in renderers) if (renderer != null) renderer.SetPropertyBlock(tint);
        }
        public void TakeHit() { TakeDamage(25, transform.position + Vector3.up); }
        // HOC: Điểm vào chung của IDamageable; xử lý HP theo lớp nhận damage.
        public void TakeDamage(float amount, Vector3 hitPoint)
        {
            if (Health <= 0 || amount <= 0 || director == null) return;
            Health = Mathf.Max(0, Health - amount); flashRemaining = .12f;
            Vector3 direction = transform.position - player.transform.position; direction.y = 0;
            if (direction.sqrMagnitude < .001f) direction = -transform.forward;
            rig?.Impact(direction.normalized, IsBoss ? .4f : 1);
            knockback = direction.normalized * (IsBoss ? .55f : Kind == CreatureKind.Wolf ? 2.8f : 1.8f);
            lastKnown = player.transform.position; memory = 8;
            if (Health <= 0)
            {
                ChangeState(State.Dead); agent.enabled = false; hitbox.enabled = false;
                voice.Stop();
                voice.pitch = IsBoss ? 0.95f : Kind == CreatureKind.Wolf ? Random.Range(0.96f, 1.02f) : 1f;
                AudioClip death = IsBoss ? bossDeathClip : deathClip;
                if (death != null)
                {
                    voice.spatialBlend = IsBoss ? .35f : .95f;
                    voice.PlayOneShot(death, IsBoss ? 1f : .9f);
                }
                director.RegisterDeath(this); UpdateTint();
            }
            else
            {
                AudioClip hurt = IsBoss ? bossHurtClip : hurtClip;
                if (Kind == CreatureKind.Reaper && zombieHurtClips != null && zombieHurtClips.Length > 0)
                {
                    var valid = System.Array.FindAll(zombieHurtClips, c => c != null);
                    if (valid.Length > 0) hurt = valid[Random.Range(0, valid.Length)];
                }

                if (hurt != null && Time.time - lastHurtSoundTime > 0.16f)
                {
                    lastHurtSoundTime = Time.time;
                    voice.pitch = IsBoss ? Random.Range(.92f, 1.02f) : Kind == CreatureKind.Wolf ? Random.Range(.95f, 1.05f) : Random.Range(.95f, 1.05f);
                    voice.spatialBlend = IsBoss ? .45f : .95f;
                    voice.PlayOneShot(hurt, IsBoss ? 1f : .85f);
                }
                // Bosses keep their telegraphed action; ordinary hits interrupt anticipation,
                // not an already active swing. This avoids a rapid-fire permanent stun lock.
                if (!IsBoss && (CurrentState != State.Attack || AttackProgress < .34f) && CurrentState != State.Stunned)
                    ChangeState(State.Stunned, .22f);
            }
        }
        // HOC: Dọn tài nguyên/tham chiếu khi object bị hủy. Không phải điểm gây sát thương.
        void OnDestroy() { CancelHeldFireballs(); if (effectMaterial != null) Destroy(effectMaterial); }
    }
}
