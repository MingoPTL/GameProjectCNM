// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
using UnityEngine;

namespace ForestSurvival
{
    public static class CreatureCombat
    {
        static readonly RaycastHit[] sightHits = new RaycastHit[48];
        // Squared shortest distance between two finite segments, including parallel/point cases.
        // HOC: Khoảng cách bình phương nhỏ nhất giữa hai đoạn thẳng; chủ yếu dùng đòn cận chiến, kèm để hiểu thư viện chung.
        public static float SegmentDistance(Vector3 p, Vector3 q, Vector3 a, Vector3 b)
        {
            Vector3 d1 = q - p, d2 = b - a, r = p - a;
            float x = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r), s, t;
            if (x <= .000001f && e <= .000001f) return r.sqrMagnitude;
            if (x <= .000001f) { s = 0; t = Mathf.Clamp01(f / e); }
            else
            {
                float c = Vector3.Dot(d1, r);
                if (e <= .000001f) { t = 0; s = Mathf.Clamp01(-c / x); }
                else
                {
                    float dot = Vector3.Dot(d1, d2), denominator = x * e - dot * dot;
                    s = denominator > .000001f ? Mathf.Clamp01((dot * f - c * e) / denominator) : 0;
                    t = (dot * s + f) / e;
                    if (t < 0) { t = 0; s = Mathf.Clamp01(-c / x); }
                    else if (t > 1) { t = 1; s = Mathf.Clamp01((dot - c) / x); }
                }
            }
            return (p + d1 * s - a - d2 * t).sqrMagnitude;
        }
        // HOC: Kiểm tra đoạn quét có chạm capsule người chơi; dùng đòn đánh thường, không thay SphereCast của projectile.
        public static bool TouchesPlayer(Survivor player, Vector3 a, Vector3 b, float radius)
        {
            var controller = player.GetComponent<CharacterController>();
            Vector3 center = player.transform.TransformPoint(controller.center);
            float half = Mathf.Max(0, controller.height * .5f - controller.radius);
            float combined = radius + controller.radius;
            return SegmentDistance(a, b, center - Vector3.up * half, center + Vector3.up * half) <= combined * combined;
        }
        // HOC: Raycast từ nguồn tới đích để lọc tường; collider boss/player không được tính là vật cản của chính truy vấn.
        public static bool ClearPath(Vector3 from, Vector3 to, Transform owner, Survivor player)
        {
            Vector3 delta = to - from;
            int count=Physics.RaycastNonAlloc(from,delta.normalized,sightHits,delta.magnitude,~0,QueryTriggerInteraction.Ignore);
            if(count==sightHits.Length)return false;
            for(int i=0;i<count;i++)
            {
                var collider=sightHits[i].collider;
                if (collider.transform.IsChildOf(owner) || collider.transform.IsChildOf(player.transform)) continue;
                // A crowd must not make pursuing enemies forget the player. Solid scenery
                // still blocks vision and contact; allies are handled by agent avoidance.
                if(collider.GetComponentInParent<ForestEnemy>()!=null)continue;
                return false;
            }
            return true;
        }
    }

}
