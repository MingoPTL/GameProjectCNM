using UnityEngine;

namespace ForestSurvival
{
    public class CabinInteractable : MonoBehaviour
    {
        public enum Target { Bed, Cabinet, Fragment, Drawer, Bookshelf, WinKey, WinCabinet }
        public Target target;
        public SpawnCabin cabin;

        public string Prompt
        {
            get
            {
                switch (target)
                {
                    case Target.Bed:
                        return cabin.Progress.KeyPicked
                            ? "Duoi giuong khong con gi"
                            : "[E] Tim duoi giuong";
                    case Target.Drawer:
                        return cabin.Progress.KeyPicked
                            ? "Ngan keo da kiem tra roi"
                            : "[E] Kiem tra ngan keo ban";
                    case Target.Bookshelf:
                        return cabin.Progress.KeyPicked
                            ? "Ke sach da kiem tra roi"
                            : "[E] Kiem tra ke sach";
                    case Target.Cabinet:
                        return cabin.Progress.CabinetUnlocked
                            ? (cabin.Progress.LootTaken
                                ? "Tu sung da trong"
                                : "[E] Lay do trong tu sung")
                            : cabin.Progress.HasKey
                                ? "[E] Dung chia khoa mo tu sung"
                                : "[E] Kiem tra tu sung (dang khoa)";
                    case Target.Fragment:
                        return "";
                    case Target.WinKey:
                        return cabin.Progress.WinKeyPicked ? "Tam san da duoc kiem tra" : "[E] Kiem tra tam san long";
                    case Target.WinCabinet:
                        return cabin.Progress.FragmentRecovered ? "Tu manh chia da mo"
                            : cabin.Progress.HasWinKey ? "[E] Mo tu manh chia" : "[E] Kiem tra tu manh chia (dang khoa)";
                    default:
                        return "";
                }
            }
        }

        public void Interact(Survivor player) { cabin.Interact(target, player); }
    }
}
