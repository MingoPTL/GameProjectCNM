namespace ForestSurvival
{
    // Quest items are separate from the supply inventory, so a full bag cannot block the puzzle.
    public sealed class CabinProgress
    {
        public bool KeyPicked { get; private set; }
        public bool Unlocked { get; private set; }
        public bool FragmentRecovered { get; private set; }
        public bool HasKey => KeyPicked && !Unlocked;
        public bool PickKey()
        {
            if (KeyPicked) return false;
            KeyPicked = true; return true;
        }
        public bool Unlock()
        {
            if (!HasKey) return false;
            Unlocked = true; return true;
        }
        public bool TakeFragment()
        {
            if (!Unlocked || FragmentRecovered) return false;
            FragmentRecovered = true; return true;
        }
    }
}
