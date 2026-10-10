using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival
{
    [RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
    public class ForestEnemy : MonoBehaviour, IDamageable
    {
        public enum State { Patrol, Detect, Chase, Attack, Recover, DashWarning, Dash, Stunned, Dead }
        public State CurrentState { get; private set; }
        public bool IsBoss { get; private set; }
        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        public float HealthFraction => Health / MaxHealth;
        public string SkillLabel => CurrentState == State.DashWarning ? "SAP LAO! NE SANG HAI BEN"
            : CurrentState == State.Dash ? "DANG LAO"
            : CurrentState == State.Stunned ? "CHOANG - BAN NGAY!"
            : CurrentState == State.Attack ? "DON DANH NANG - LUI LAI" : "GA THO SAN";
        NavMeshAgent agent;
        CapsuleCollider hitbox;
        Survivor player;
        FirstNightDirector director;
        FirstNightConfig config;
        Animator animator;
        Renderer[] renderers;
        MaterialPropertyBlock tint;
        LineRenderer warning;
        Material warningMaterial;
        AudioSource voice;
        readonly RaycastHit[] hits = new RaycastHit[24];
        string animationState;
        float stateRemaining, pathWait, dashWait, memory, flashRemaining;
        Vector3 home, lastKnown, dashDirection;
        bool dashHit, wasPaused;
        float Range => IsBoss ? 2.4f : 1.8f;

        public void Initialize(FirstNightDirector owner, bool boss)
        {
            director = owner; config = owner.Config; player = ForestRound.Active.player; IsBoss = boss;
            Health = MaxHealth = boss ? config.hunterHealth : config.zombieHealth;
            agent = GetComponent<NavMeshAgent>(); hitbox = GetComponent<CapsuleCollider>();
            agent.radius = .45f; agent.height = 2; agent.speed = boss ? config.hunterSpeed : config.zombieSpeed;
            agent.acceleration = 12; agent.angularSpeed = 420; agent.stoppingDistance = Range * .8f;
            hitbox.radius = .45f; hitbox.height = 2; hitbox.center = Vector3.up;
            animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false;
            renderers = GetComponentsInChildren<Renderer>(); tint = new MaterialPropertyBlock();
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
                hitbox.height = Mathf.Clamp(bounds.size.y, .9f, 4);
                hitbox.center = Vector3.up * Mathf.Max(hitbox.height * .5f, bounds.center.y - transform.position.y);
            }
            voice = gameObject.AddComponent<AudioSource>(); voice.playOnAwake = false;
            voice.spatialBlend = 1; voice.minDistance = 4; voice.maxDistance = 32;
            voice.rolloffMode = AudioRolloffMode.Linear;
            home = transform.position; lastKnown = player.transform.position;
            dashWait = 3; memory = 8;
            ChangeState(State.Detect, boss ? 1.3f : .7f);
            if (boss)
            {
                var lineObject = new GameObject("Hunter dash warning"); lineObject.transform.SetParent(transform, false);
                warning = lineObject.AddComponent<LineRenderer>();
                warningMaterial = new Material(Shader.Find("Sprites/Default")); warning.sharedMaterial = warningMaterial;
                warning.startColor = new Color(1, .16f, .06f, .9f); warning.endColor = new Color(1, .4f, .1f, .5f);
                warning.startWidth = .8f; warning.endWidth = 1.2f; warning.positionCount = 2; warning.enabled = false;
            }
        }

        void Update()
        {
            if (director == null || CurrentState == State.Dead || !agent.isOnNavMesh) return;
            ForestRound round = ForestRound.Active;
            bool paused = !round.SimulationRunning;
            if (paused)
            {
                agent.isStopped = true;
                if (animator != null) animator.speed = 0;
                if (!wasPaused) voice.Pause();
                wasPaused = true;
                return;
            }
            if (wasPaused)
            {
                if (animator != null) animator.speed = 1;
                voice.UnPause();
                agent.isStopped = CurrentState != State.Chase && CurrentState != State.Patrol;
                wasPaused = false;
            }
            float dt = Time.deltaTime;
            stateRemaining -= dt; pathWait -= dt; dashWait -= dt; memory -= dt; flashRemaining -= dt;
            Vector3 delta = player.transform.position - transform.position; delta.y = 0;
            float distance = delta.magnitude;
            bool visible = distance < 28 && HasSight();
            if (visible || (Time.time - player.LastShotTime < .6f && distance < 42))
            {
                lastKnown = player.transform.position; memory = 7;
                if (CurrentState == State.Patrol) ChangeState(State.Detect, .7f);
            }
            UpdateTint();
            switch (CurrentState)
            {
                case State.Patrol:
                    if (pathWait <= 0 && (!agent.hasPath || agent.remainingDistance < 1))
                    {
                        Vector2 offset = Random.insideUnitCircle * 8;
                        if (NavMesh.SamplePosition(home + new Vector3(offset.x, 0, offset.y), out NavMeshHit patrol, 3, NavMesh.AllAreas)) MoveTo(patrol.position);
                        pathWait = 2;
                    }
                    Play("Run"); break;
                case State.Detect:
                    Face(delta, dt); Play("Idle");
                    if (stateRemaining <= 0) ChangeState(State.Chase);
                    break;
                case State.Chase:
                    if (distance <= Range && visible)
                    {
                        ChangeState(State.Attack, IsBoss ? .85f : .55f); Play("Attack");
                        round.Soundscape.Cue(voice, false); break;
                    }
                    if (IsBoss && visible && distance > 4 && distance < 16 && dashWait <= 0)
                    {
                        dashDirection = delta.normalized; dashHit = false;
                        ChangeState(State.DashWarning, config.dashWarning); Face(delta, 1); Play("Idle");
                        round.Soundscape.Cue(voice, true);
                        warning.enabled = true;
                        warning.SetPosition(0, transform.position + Vector3.up * .15f);
                        warning.SetPosition(1, transform.position + dashDirection * config.dashSpeed * config.dashDuration + Vector3.up * .15f);
                        break;
                    }
                    if (memory <= 0 && !IsBoss) { home = transform.position; ChangeState(State.Patrol); break; }
                    if (pathWait <= 0) { MoveTo(IsBoss ? player.transform.position : lastKnown); pathWait = .3f; }
                    Play("Run"); break;
                case State.Attack:
                    Face(delta, dt);
                    if (stateRemaining <= 0)
                    {
                        if (distance <= Range + .3f && Mathf.Abs(player.transform.position.y - transform.position.y) < 2 && HasSight()) player.Damage(IsBoss ? config.hunterDamage : config.zombieDamage);
                        ChangeState(State.Recover, IsBoss ? 1.3f : .9f);
                    }
                    break;
                case State.Recover:
                case State.Stunned:
                    Play("Idle"); if (stateRemaining <= 0) ChangeState(State.Chase); break;
                case State.DashWarning:
                    if (stateRemaining <= 0) { warning.enabled = false; ChangeState(State.Dash, config.dashDuration); Play("Run"); }
                    break;
                case State.Dash:
                    Dash(dt); break;
            }
        }

        bool HasSight()
        {
            Vector3 origin = transform.position + Vector3.up;
            Vector3 delta = player.transform.position + Vector3.up - origin;
            int count = Physics.RaycastNonAlloc(origin, delta.normalized, hits, delta.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (!hits[i].collider.transform.IsChildOf(transform)) return false;
            return count < hits.Length;
        }

        void MoveTo(Vector3 destination)
        {
            if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, 5, NavMesh.AllAreas)) return;
            agent.isStopped = false;
            agent.SetDestination(hit.position);
        }

        void Dash(float dt)
        {
            Vector3 start = transform.position;
            float distance = config.dashSpeed * dt;
            bool blocked = NavMesh.Raycast(start, start + dashDirection * distance, out NavMeshHit navHit, NavMesh.AllAreas);
            float allowed = blocked ? Mathf.Max(0, Vector3.Distance(start, navHit.position) - .08f) : distance;
            int count = Physics.CapsuleCastNonAlloc(start + Vector3.up * .55f, start + Vector3.up * 1.55f,
                .43f, dashDirection, hits, distance + .08f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider c = hits[i].collider;
                if (c.transform.IsChildOf(transform) || c == ForestRound.Active.Landscape.GroundCollider) continue;
                blocked = true; allowed = Mathf.Min(allowed, Mathf.Max(0, hits[i].distance - .08f));
            }
            agent.Move(dashDirection * allowed);
            Vector3 end = start + dashDirection * allowed;
            Vector3 toPlayer = player.transform.position - start; toPlayer.y = 0;
            float along = Mathf.Clamp(Vector3.Dot(toPlayer, dashDirection), 0, allowed);
            Vector3 nearest = start + dashDirection * along;
            Vector3 separation = player.transform.position - nearest; separation.y = 0;
            if (!dashHit && separation.sqrMagnitude < 1.15f * 1.15f && Mathf.Abs(player.transform.position.y - end.y) < 2 && HasSight())
            { player.Damage(config.dashDamage); dashHit = true; }
            if (blocked || stateRemaining <= 0)
            {
                dashWait = config.dashCooldown;
                ChangeState(blocked ? State.Stunned : State.Recover, blocked ? config.wallStun : 1.1f);
            }
        }

        void ChangeState(State state, float duration = 0)
        {
            CurrentState = state; stateRemaining = duration;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = state != State.Chase && state != State.Patrol;
        }
        void Face(Vector3 direction, float dt)
        {
            if (direction.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Mathf.Min(1, dt * 8));
        }
        void Play(string state)
        {
            if (animator == null || animationState == state || !animator.HasState(0, Animator.StringToHash(state))) return;
            animationState = state; animator.CrossFade(state, .12f);
        }
        void UpdateTint()
        {
            Color color = flashRemaining > 0 ? new Color(1, .35f, .3f) : CurrentState == State.DashWarning ? new Color(1, .25f, .12f)
                : CurrentState == State.Stunned ? new Color(.45f, .7f, 1) : Color.white;
            tint.SetColor("_Color", color);
            foreach (Renderer renderer in renderers) if (renderer != null) renderer.SetPropertyBlock(tint);
        }
        public void TakeHit() { TakeDamage(25, transform.position + Vector3.up); }
        public void TakeDamage(float amount, Vector3 hitPoint)
        {
            if (Health <= 0 || amount <= 0 || director == null) return;
            Health = Mathf.Max(0, Health - amount); flashRemaining = .12f;
            lastKnown = player.transform.position; memory = 8;
            if (Health <= 0)
            {
                ChangeState(State.Dead);
                agent.enabled = false; hitbox.enabled = false;
                if (warning != null) warning.enabled = false;
                if (animator != null) animator.enabled = false;
                director.RegisterDeath(this);
                Destroy(gameObject);
            }
            else if (!IsBoss) ChangeState(State.Stunned, .18f);
        }
        void OnDestroy() { if (warningMaterial != null) Destroy(warningMaterial); }
    }
}
