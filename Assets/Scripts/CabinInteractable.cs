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
                            ? "Nothing beneath the cot"
                            : "[E] Search beneath the field cot";
                    case Target.Drawer:
                        return cabin.Progress.KeyPicked
                            ? "Drawer already searched"
                            : "[E] Search the communications drawer";
                    case Target.Bookshelf:
                        return cabin.Progress.KeyPicked
                            ? "Document rack already searched"
                            : "[E] Search the document rack";
                    case Target.Cabinet:
                        return cabin.Progress.CabinetUnlocked
                            ? (cabin.Progress.LootTaken
                                ? "Supply locker is empty"
                                : "[E] Take supplies")
                            : cabin.Progress.HasKey
                                ? "[E] Unlock supply locker"
                                : "[E] Inspect supply locker (locked)";
                    case Target.Fragment:
                        return "";
                    case Target.WinKey:
                        return cabin.Progress.WinKeyPicked ? "Deck plate already searched" : "[E] Search loose deck plate";
                    case Target.WinCabinet:
                        return cabin.Progress.FragmentRecovered ? "Secured locker is open"
                            : cabin.Progress.HasWinKey ? "[E] Open secured locker" : "[E] Inspect secured locker (locked)";
                    default:
                        return "";
                }
            }
        }

        public void Interact(Survivor player) { cabin.Interact(target, player); }
    }
}
