using UnityEngine;

namespace ForestSurvival
{
    public class CabinInteractable : MonoBehaviour
    {
        public enum Target { Bed, Cabinet, Fragment }
        public Target target;
        public SpawnCabin cabin;
        public string Prompt => target == Target.Bed ? (cabin.Progress.KeyPicked ? "Duoi giuong khong con gi" : "[E] Tim duoi giuong")
            : target == Target.Fragment ? "[E] Lay manh chia khoa"
            : cabin.Progress.Unlocked ? "Tu da mo - nhin vao manh chia de lay" : cabin.Progress.HasKey ? "[E] Dung chia khoa mo tu kinh" : "[E] Kiem tra tu kinh (dang khoa)";
        public void Interact(Survivor player) { cabin.Interact(target, player); }
    }
}
