// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
using UnityEngine;

namespace ForestSurvival
{
    public interface IDamageable
    {
        // HOC: Điểm vào chung của IDamageable; xử lý HP theo lớp nhận damage.
        void TakeDamage(float amount, Vector3 hitPoint);
    }
}
