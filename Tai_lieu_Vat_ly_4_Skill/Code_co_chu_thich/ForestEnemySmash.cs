// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival
{
    public partial class ForestEnemy
    {
        float smashTravel;
        bool smashImpacted;
        Vector3 leapVelocity;
        Vector3 leapGround;
        public bool IsAirborne { get; private set; }
        public float LeapVerticalSpeed => leapVelocity.y;
        public float LeapPeakHeight { get; private set; }
        float leapStartY;
        BossFistAura fistAura, leftFistAura;
        Light chestGlow, eyeGlow;
        public Vector3 SmashPoint { get; private set; }
        public int SmashImpactCount { get; private set; }
        // HOC: Điểm vào dùng trong arena thử nghiệm; chỉ cho boss còn sống trong phòng tập.
        public bool StartPracticeAttack(bool groundSmash)
        {
            if(!IsBoss || Health<=0 || !director.IsBossPractice) return false;
            if(groundSmash)BeginGroundSmash();else BeginRanged();
            return true;
        }
        // HOC: Đặt lại vị trí boss trong lab, xóa knockback và trở về trạng thái đuổi.
        public void ResetPracticePosition(Vector3 position)
        {
            if(!IsBoss || Health<=0 || !director.IsBossPractice)return;
            ChangeState(State.Chase);
            knockback=Vector3.zero;
            agent.Warp(position);
        }

        // HOC: Chốt hướng lao ngay lúc gồng. Người chơi còn thời gian né; không cập nhật mục tiêu liên tục trong cú nhảy.
        void BeginGroundSmash()
        {
            smashImpacted = false;
            // Commit here: the player can evade laterally throughout the wind-up.
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0;
            dashDirection = offset.sqrMagnitude > .01f ? offset.normalized : transform.forward;
            Face(dashDirection, 1);
            smashTravel = Mathf.Min(Mathf.Max(0, offset.magnitude - 1.2f * BossScale), config.dashSpeed * config.dashDuration);
            ChangeState(State.DashWarning, config.dashWarning + .25f);
            PlayVoice(bossDashClip, .95f, .8f);
        }

        // HOC: Tìm điểm đáp hợp lệ rồi tính vận tốc đầu cho quỹ đạo có trọng lực. Tạm tắt cập nhật vị trí của NavMeshAgent.
        void BeginSmashLeap()
        {
            Vector3 start=transform.position;
            Vector3 goal=start+dashDirection*smashTravel;
            // Keep the intended landing on connected walkable terrain. The airborne
            // capsule sweep below still checks real walls, branches and ceilings.
            if(agent.Raycast(goal,out NavMeshHit edge))goal=edge.position-dashDirection*(agent.radius+.08f);
            if(NavMesh.SamplePosition(goal,out NavMeshHit landing,2,NavMesh.AllAreas))goal=landing.position;
            else goal=start;
            leapGround=goal;leapStartY=start.y;LeapPeakHeight=0;
            float gravity=Mathf.Max(1,config.leapGravity);
            // HOC: T = 2√(2h/g): thời gian bay tham chiếu khi điểm đầu/cuối ngang nhau. Chênh độ cao được bù trong vy ở dòng sau.
            float seconds=2*Mathf.Sqrt(2*config.leapHeight/gravity);
            Vector3 offset=goal-start;offset.y=0;
            leapVelocity=offset/seconds;
            // HOC: vy = (Δy + 0,5gT²)/T. Khi hai đầu khác cao độ, đỉnh thực tế có thể khác leapHeight.
            leapVelocity.y=(goal.y-start.y+.5f*gravity*seconds*seconds)/seconds;
            ChangeState(State.Dash,seconds);
            // HOC: Tạm ngắt quyền cập nhật vị trí của agent để agent không kéo boss sát sàn khi đang bay.
            IsAirborne=true;agent.isStopped=true;agent.updatePosition=false;agent.updateRotation=false;
        }

        // HOC: Chia bước tối đa 0,02 giây, tích phân trọng lực và quét capsule. Tường/trần/sàn có thể chặn chuyển động.
        void TickSmashLeap(float dt)
        {
            // Analytic gravity in small swept steps: deterministic under a slow frame,
            // with no NavMeshAgent.Move dragging the airborne model along the ground.
            float remaining=Mathf.Min(dt,3);
            while(remaining>0 && IsAirborne)
            {
                float step=Mathf.Min(.02f,remaining);remaining-=step;
                // HOC: Δp = v·dt − 0,5g·dt². Tính vị trí trước rồi cập nhật vận tốc v := v − g·dt.
                Vector3 delta=leapVelocity*step-Vector3.up*(.5f*config.leapGravity*step*step);
                leapVelocity.y-=config.leapGravity*step;
                Vector3 start=transform.position;float radius=agent.radius*.95f;
                int count=Physics.CapsuleCastNonAlloc(start+Vector3.up*(radius+.1f),start+Vector3.up*(agent.height-radius),radius,
                    delta.normalized,hits,delta.magnitude+.03f,~(1<<2),QueryTriggerInteraction.Ignore);
                float allowed=delta.magnitude;Vector3 normal=Vector3.zero;
                for(int i=0;i<count;i++)
                {
                    var c=hits[i].collider;
                    if(c.transform.IsChildOf(transform) || c.transform.IsChildOf(player.transform) || c.GetComponentInParent<FireballController>()!=null)continue;
                    if(hits[i].distance<allowed){allowed=Mathf.Max(0,hits[i].distance-.03f);normal=hits[i].normal;}
                }
                // HOC: Buffer đầy: projectile truy vấn All; cú nhảy chọn dừng bảo thủ để không xuyên vật cản chưa được trả về.
                if(count==hits.Length){allowed=0;normal=-delta.normalized;}
                transform.position=start+delta.normalized*allowed;
                if(normal.sqrMagnitude>.01f)
                {
                    if(normal.y>.45f && leapVelocity.y<0){LandSmash();break;}
                    leapVelocity.x=leapVelocity.z=0;
                    if(normal.y<-.2f)leapVelocity.y=Mathf.Min(0,leapVelocity.y);
                }
                // HOC: Ngoài collider, cú nhảy còn dùng Height của địa hình dự án để xác định đáp đất; không phải bộ nhảy độc lập cho mọi map.
                float ground=ForestRound.Active.Landscape.Height(transform.position.x,transform.position.z);
                LeapPeakHeight=Mathf.Max(LeapPeakHeight,transform.position.y-leapStartY);
                if(leapVelocity.y<=0 && transform.position.y<=ground+.08f){LandSmash();break;}
            }
        }
        // HOC: Chân chạm đất trước; chuyển tới phase tiếp đất. Damage chỉ phát khi nắm đấm đạt phase tiếp xúc sau đó.
        void LandSmash()
        {
            CancelSmashLeap();
            BeginSmashContact();
            // Feet land extended, then absorb the load over 0.13 seconds. The normal
            // contact event fires when the fists finish descending, not in mid-air.
            elapsed=duration*CreatureRig.SmashLandingPhase;
            rig?.Sample(0,State.GroundSmash,CreatureRig.SmashLandingPhase,0,0);
        }
        // HOC: Kết thúc điều khiển trên không và trả vị trí cho NavMeshAgent bằng Warp lên mặt đi được.
        void CancelSmashLeap()
        {
            if(!IsAirborne)return;
            IsAirborne=false;leapVelocity=Vector3.zero;
            Vector3 ground=transform.position;ground.y=ForestRound.Active.Landscape.Height(ground.x,ground.z);
            if(NavMesh.SamplePosition(ground,out NavMeshHit landing,2,NavMesh.AllAreas))ground=landing.position;
            else ground=leapGround;
            agent.updatePosition=true;
            if(agent.enabled)agent.Warp(ground);else transform.position=ground;
        }

        // HOC: Dùng vị trí boss thực sự dừng để đặt điểm đấm; raycast ngăn điểm đấm nằm bên kia tường.
        void BeginSmashContact()
        {
            // Use the actual stopped position, never the locked target behind an obstacle.
            SmashPoint = transform.TransformPoint(new Vector3(0, 0, 1.2f)*BossScale);
            // Keep the fist on this side of any wall that stopped the dash.
            Vector3 start = transform.position + Vector3.up * .35f;
            Vector3 end = SmashPoint + Vector3.up * .35f;
            if (Physics.Linecast(start, end, out RaycastHit wall, ~(1 << 2), QueryTriggerInteraction.Ignore)
                && !wall.transform.IsChildOf(transform) && !wall.transform.IsChildOf(player.transform)
                && wall.collider != ForestRound.Active.Landscape.GroundCollider)
                SmashPoint = wall.point - (end - start).normalized * .2f;
            SmashPoint = GroundPoint(SmashPoint);
            if (rig != null) rig.SmashGroundTarget = SmashPoint;
            ChangeState(State.GroundSmash, config.smashStrikeTime);
        }

        // HOC: Đưa điểm đánh về độ cao địa hình của game, cộng khoảng hở nhỏ để tránh nằm dưới mặt đất.
        static Vector3 GroundPoint(Vector3 point)
        {
            point.y = ForestRound.Active.Landscape.Height(point.x, point.z) + .025f;
            return point;
        }

        // Animation Event receiver. The procedural rig invokes the same event at its
        // contact sample; a future imported clip can forward it via CreatureRig.
        // HOC: Sự kiện damage duy nhất của cú đập: truy vấn vùng, lọc trùng người chơi, kiểm tra tường và phân vùng tâm/rìa.
        public void OnGroundSmashImpact()
        {
            if (!IsBoss || Health <= 0 || CurrentState != State.GroundSmash || smashImpacted
                || ForestRound.Active == null || !ForestRound.Active.SimulationRunning
                || AttackProgress < CreatureRig.SmashContactPhase) return;
            smashImpacted = true;
            SmashImpactCount++;
            if (rig != null) SmashPoint = GroundPoint((rig.bones[8].position+rig.bones[11].position)*.5f);
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            BossSmashImpact.Spawn(SmashPoint, config.smashOuterRadius, ForestRound.Active.transform);
            float cameraDistance = Vector3.Distance(player.transform.position, SmashPoint);
            player.ShakeGroundSmash(Mathf.Clamp01(1 - cameraDistance / 16f));

            // One allocation per special attack avoids a fixed-buffer overflow silently
            // dropping the player in a dense debris/forest scene. Deduplicate compound colliders.
            var affected = new HashSet<Survivor>();
            // The survivor motor is intentionally on Ignore Raycast (layer 2).
            // Include it for area queries; filter recipients by component below.
            foreach (Collider collider in Physics.OverlapSphere(SmashPoint, config.smashOuterRadius, ~0, QueryTriggerInteraction.Ignore))
            {
                var target = collider.GetComponentInParent<Survivor>();
                if (target == null || !affected.Add(target)) continue;
                Vector3 offset = target.transform.position - SmashPoint;
                float verticalDistance = Mathf.Abs(offset.y); offset.y = 0;
                if (verticalDistance > 2.5f || offset.magnitude > config.smashOuterRadius) continue;
                if (!CreatureCombat.ClearPath(SmashPoint + Vector3.up * .4f,
                    target.transform.position + Vector3.up, transform, target)) continue;
                // HOC: Tâm gây damage nặng + đẩy; rìa damage = 0 nhưng lực đẩy mạnh hơn. Cả hai nhận stun.
                bool center = offset.magnitude <= config.smashCenterRadius;
                target.ReceiveGroundSmash(center ? config.smashDamage : 0, SmashPoint,
                    center ? config.smashKnockback * .6f : config.smashKnockback, config.smashStun);
            }
        }

        void InitializeSmashGlow()
        {
            if (rig == null) return;
            var lava=rig.bossLavaMaterial != null ? rig.bossLavaMaterial : Resources.Load<Material>("BossSmash/WendigoLava");
            if(lava!=null)foreach(var skin in renderers)skin.sharedMaterial=lava;
            chestGlow = AddGlow("Lava chest pulse", rig.bones[1], new Vector3(0, .03f, .22f), new Color(1,.18f,.025f), 3.2f);
            eyeGlow = AddGlow("Red eye pulse", rig.bones[3], new Vector3(0,.04f,.2f), new Color(1,.005f,0), .75f);
            var auraPrefab=Resources.Load<BossFistAura>("BossSmash/FistCharge");
            if(auraPrefab!=null)
            {
                fistAura=Instantiate(auraPrefab,rig.bones[11],false);
                leftFistAura=Instantiate(auraPrefab,rig.bones[8],false);
            }
        }
        static Light AddGlow(string name, Transform parent, Vector3 offset, Color color, float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false); light.transform.localPosition = offset;
            light.type = LightType.Point; light.color = color; light.range = range; light.intensity = 0;
            light.shadows = LightShadows.None;
            return light;
        }
        void UpdateSmashGlow(float dt)
        {
            if (chestGlow == null) return;
            float power = CurrentState == State.DashWarning ? Mathf.SmoothStep(0,1,AttackProgress)
                : CurrentState == State.Dash ? 1
                : CurrentState == State.GroundSmash ? 1 - AttackProgress * .65f
                : CurrentState == State.SmashRecovery ? .35f * (1 - AttackProgress) : 0;
            chestGlow.intensity = power * (3.5f + Mathf.Sin(elapsed * 29) * .35f);
            eyeGlow.intensity = CurrentState == State.DashWarning ? 4 * Mathf.Sin(Mathf.PI * Mathf.Clamp01(AttackProgress * 2)) : power * 1.1f;
            tint.SetFloat("_LavaPower",power);
            tint.SetFloat("_EyePower",eyeGlow.intensity*.5f);
            tint.SetVector("_HeadPosition",rig.bones[3].position);
            // HOC: [VFX/HIỂN THỊ] Giữ hook gốc để hiểu luồng gọi; không cần học phần này trong bài vật lý.
            foreach(var skin in renderers)if(skin!=null)skin.SetPropertyBlock(tint);
            float auraPower=CurrentState==State.DashWarning?power:CurrentState==State.Dash?1:0;
            float auraSize=CurrentState==State.Dash?2.5f:1;
            if(fistAura!=null)fistAura.SetPower(auraPower,auraSize);
            if(leftFistAura!=null)leftFistAura.SetPower(auraPower,auraSize);
        }
    }
}
