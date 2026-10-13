namespace ForestSurvival
{
    /// <summary>
    /// Tracks the independent gun-cabinet and victory-cabinet puzzles.
    /// Quest items are separate from the supply inventory, so a full bag cannot block the puzzle.
    /// </summary>
    public sealed class CabinProgress
    {
        public bool KeyPicked { get; private set; }
        public bool CabinetUnlocked { get; private set; }
        public bool LootTaken { get; private set; }
        public bool FragmentRecovered { get; private set; }
        public bool WinKeyPicked { get; private set; }
        public bool HasKey => KeyPicked && !CabinetUnlocked;
        public bool HasWinKey => WinKeyPicked && !FragmentRecovered;
        public bool Unlocked => CabinetUnlocked;

        /// <summary>Pick up the hidden key. Returns true the first time only.</summary>
        public bool PickKey()
        {
            if (KeyPicked) return false;
            KeyPicked = true; return true;
        }

        /// <summary>Unlock the gun cabinet with the key. Returns true on success.</summary>
        public bool Unlock()
        {
            if (!HasKey) return false;
            CabinetUnlocked = true; return true;
        }

        /// <summary>Mark the loot from the cabinet as taken.</summary>
        public bool TakeLoot()
        {
            if (!CabinetUnlocked || LootTaken) return false;
            LootTaken = true; return true;
        }

        public bool PickWinKey()
        {
            if (WinKeyPicked) return false;
            WinKeyPicked = true; return true;
        }

        /// <summary>Take the key fragment to win the round.</summary>
        public bool TakeFragment()
        {
            if (!HasWinKey) return false;
            FragmentRecovered = true; return true;
        }
    }
}
