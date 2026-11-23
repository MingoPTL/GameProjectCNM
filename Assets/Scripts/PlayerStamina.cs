using System;

namespace ForestSurvival
{
    // Simulation time is supplied by Survivor, so menus, inventory and focus loss freeze recovery.
    [Serializable]
    public sealed class PlayerStamina
    {
        public float maximum = 100;
        public float sprintPerSecond = 18;
        public float jumpCost = 20;
        public float rifleShotCost = 4;
        public float pistolShotCost = 7;
        public float knifeSlashCost = 8;
        public float punchCost = 6;
        public float regenerationPerSecond = 26;
        public float regenerationDelay = 1.1f;
        public float exhaustedRecovery = 25;

        public float Current { get; private set; } = 100;
        public bool Exhausted { get; private set; }
        public float Maximum => Math.Max(1, maximum);
        public float Fraction => Current / Maximum;
        float recoveryWait;

        public void Reset()
        {
            Current = Maximum; Exhausted = false; recoveryWait = 0;
        }

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            float recoveringTime = Math.Max(0, dt - recoveryWait);
            recoveryWait = Math.Max(0, recoveryWait - dt);
            Current = Math.Min(Maximum, Current + Math.Max(0, regenerationPerSecond) * recoveringTime);
            if (Exhausted && Current >= Math.Min(Maximum, Math.Max(1, exhaustedRecovery))) Exhausted = false;
        }

        public bool TrySpend(float amount)
        {
            // Failed attempts must not restart the delay, even when Shift/fire is held down.
            if (Exhausted || amount < 0 || Current < amount) return false;
            if (amount == 0) return Current > 0;
            Current = Math.Max(0, Current - amount);
            recoveryWait = Math.Max(0, regenerationDelay);
            if (Current <= .0001f) { Current = 0; Exhausted = true; }
            return true;
        }

        public bool TrySprint(float dt)
        {
            if (dt <= 0 || Exhausted || Current <= 0) return false;
            // Running drains the remainder to zero rather than getting stuck below a frame's cost.
            float cost = Math.Max(0, sprintPerSecond) * dt;
            if (!TrySpend(Math.Min(Current, cost))) return false;
            return !Exhausted;
        }
    }
}
