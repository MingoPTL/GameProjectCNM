// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
using UnityEngine;

namespace ForestSurvival
{
    // One button press opens one short contact window. Holding the button never guards.
    public sealed class KnifeDeflect
    {
        public const float Window = .18f;
        const float Recovery = .26f, PoseDuration = .30f;
        float window, recovery, pose, projectileGrace;
        public bool Posing => pose > 0;
        public bool Active => window > 0;
        public bool ActiveFor(bool projectile) => Active || (projectile && projectileGrace > 0);
        public int Count { get; private set; }
        public float PoseAmount => Mathf.Min(Mathf.Clamp01((PoseDuration - pose) / .035f), Mathf.Clamp01(pose / .12f));

        // HOC: Mở cửa sổ deflect 0,18 giây nếu hết recovery. Giữ nút không tự kéo dài cửa sổ.
        public bool Begin()
        {
            if (recovery > 0) return false;
            float previousPose = PoseAmount;
            window = Window; recovery = Recovery; pose = PoseDuration - previousPose * .035f; projectileGrace = 0;
            return true;
        }
        // HOC: Dùng một lần phản đòn; thêm 0,04 giây dung sai để bắt cặp hai cầu lửa gần đồng thời.
        public bool Consume(bool projectile = false)
        {
            // The boss releases a twin volley. Catch near-simultaneous projectiles in
            // the same clash, without extending the window or awarding extra feedback.
            if (projectile && projectileGrace > 0) return true;
            if (!Active) return false;
            window = 0;
            projectileGrace = projectile ? .04f : 0;
            // A successful deflect can be followed immediately by a new timed press.
            recovery = 0; pose = .23f; Count++;
            return true;
        }
        // HOC: Bước mô phỏng theo dt (giây). Kiểm tra pause/trạng thái trước; cập nhật thời gian, chuyển động và va chạm.
        public void Tick(float dt)
        {
            if (dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            window = Mathf.Max(0, window - dt);
            recovery = Mathf.Max(0, recovery - dt);
            pose = Mathf.Max(0, pose - dt);
            projectileGrace = Mathf.Max(0, projectileGrace - dt);
        }
        // HOC: Hủy trạng thái hoạt động/đạn đang bay. Với mưa axit, xóa cả vòng cảnh báo để không báo sai.
        public void Cancel() { window = recovery = pose = projectileGrace = 0; }
    }
}
