using UnityEngine;

namespace ForestSurvival
{
    public sealed class BurnerEquipment
    {
        readonly Survivor player;
        readonly BurnerModel[] views = new BurnerModel[4], worlds = new BurnerModel[4];
        float clock, shotTime = 10, deltaTime;
        int shotId;
        int active;
        bool firstPersonView;
        public Vector3 MuzzlePosition => (firstPersonView ? views[active] : worlds[active]).Muzzle.position;
        public Vector3 MuzzleForward => (firstPersonView ? views[active] : worlds[active]).MuzzleForward;
        public Vector3 BladeTip => (firstPersonView ? views[active] : worlds[active]).BladeTip;
        public Vector3 RightHand => worlds[active].RightHand.position;
        public Vector3 LeftHand => worlds[active].LeftHand.position;
        public Quaternion HandRotation => worlds[active].transform.rotation;
        public bool RifleGrip => active == 0;

        public BurnerEquipment(Survivor owner)
        {
            player = owner;
            string[] keys = { "AKM", "Beretta", "ButterflyKnife", "Syringe" };
            for (int i = 0; i < keys.Length; i++)
            {
                views[i] = BurnerModel.Create(keys[i], player.view.transform);
                worlds[i] = BurnerModel.Create(keys[i], player.transform);
                worlds[i].name = keys[i] + "World"; worlds[i].ShowWeaponOnly();
            }
        }
        public void OnShot() { shotTime = 0; shotId++; }
        public void SkipKnifeDraw()
        {
            // Finish the transition too, so later frames cannot blend back into the flourish.
            views[2].Transition(views[2].Data.idle[0], 0, 1, 0);
            worlds[2].Transition(worlds[2].Data.idle[0], 0, 1, 0);
        }
        public void SetVenomArms(bool enabled)
        {
            foreach (var view in views) view.SetVenomArms(enabled);
        }
        public void SetStrongmanArms(bool enabled)
        {
            foreach (var view in views) view.SetStrongmanArms(enabled);
        }
        public void Tick(float dt) { deltaTime = dt; clock += dt; shotTime += dt; }
        public void Pose(float aiming, bool firstPerson, bool reloading, float reloadProgress, SurvivorEquipmentFit fit = null)
        {
            firstPersonView = firstPerson;
            active = player.Healing ? 3 : player.KnifeEquipped ? 2 : player.RifleSelected ? 0 : 1;
            bool equipped = player.Healing || player.KnifeEquipped || player.GunEquipped;
            for (int i = 0; i < 4; i++)
            { views[i].gameObject.SetActive(equipped && firstPerson && i == active); worlds[i].gameObject.SetActive(equipped && !firstPerson && i == active); }
            var view = views[active];
            Sample(view, reloading, reloadProgress); Sample(worlds[active], reloading, reloadProgress);
            // Align the iron sights in the authored rest pose, not the moving muzzle/barrel axis.
            // Keeping the calibration fixed preserves recoil and leaves space behind the stock.
            Vector3 hip = new Vector3(0, -.015f, .04f);
            view.transform.localPosition = active < 2 ? Vector3.Lerp(hip, BurnerModel.Vector(view.Data.aimPosition), aiming) : new Vector3(0, -.015f, .04f);
            view.transform.localRotation = Quaternion.identity;
            float breath = Mathf.Sin(clock * 1.7f) * .0012f * (1 - aiming);
            view.transform.localPosition += Vector3.up * breath;
            Quaternion rotation = player.BodyLookRotation;
            Vector3 shoulder = player.transform.position + Vector3.up * (1.43f - (fit != null ? fit.crouchDrop : .55f) * player.CrouchAmount);
            Vector3 position = active == 0 ? new Vector3(.20f, -.20f, .10f) : active == 1 ? new Vector3(.22f, -.07f, .36f) : new Vector3(.22f, -.17f, .32f);
            if (fit != null) position += fit.Offset(active);
            Quaternion worldRotation = rotation * view.transform.localRotation;
            worlds[active].transform.localScale = Vector3.one * (fit != null ? fit.worldWeaponScale : 1);
            // The grip of a broad torso stays in front of the body when aiming down;
            // rotating its entire offset by pitch pushes the weapon into the chest.
            Quaternion placement = fit != null && fit.keepGripOutsideBody ? player.transform.rotation : rotation;
            worlds[active].transform.SetPositionAndRotation(shoulder + placement * position - worldRotation * Vector3.Scale(worlds[active].IdleRightHand, worlds[active].transform.localScale), worldRotation);
        }
        void Sample(BurnerModel model, bool reloading, float progress)
        {
            int motion = 0; int[] range = model.Data.idle; float t = 0;
            if (player.Healing) { motion = 1; range = model.Data.heal; t = player.HealingProgress; }
            else if (player.KnifeDeflecting) { motion = 8; }
            else if (player.KnifeEquipped && player.KnifeAttacking)
            { motion = 2 + player.KnifeAttackVariant * 5; range = player.KnifeAttackVariant == 0 ? model.Data.attack : model.Data.attack2; t = player.KnifeAttackProgress; }
            else if (player.KnifeEquipped && player.KnifeFlourishing)
            { motion = player.KnifeOpening ? 3 : 4; range = player.KnifeOpening ? model.Data.draw : model.Data.holster; t = player.KnifeFlourishProgress; }
            else if (active < 2 && reloading) { motion = 5 + player.ReloadVariant; range = player.ReloadVariant == 0 ? model.Data.reload1 : model.Data.reload2; t = progress; }
            else if (active < 2 && shotTime < BurnerModel.ShotDuration(model.Data))
            { motion = 10 + shotId; range = model.Data.shoot; t = shotTime / BurnerModel.ShotDuration(model.Data); }
            float blendSeconds = motion >= 10 ? .035f : .18f;
            if (player.KnifeDeflecting) blendSeconds = .04f;
            if (player.KnifeEquipped && player.KnifeAttacking) blendSeconds /= Survivor.KnifeAttackSpeed;
            else if (player.KnifeEquipped && player.KnifeFlourishing) blendSeconds /= Survivor.KnifeFlourishSpeed;
            model.Transition(Mathf.Lerp(range[0], range[1], Mathf.Clamp01(t)), motion, deltaTime, blendSeconds);
            if (player.KnifeDeflecting) model.PoseKnifeDeflect(player.KnifeDeflectAmount);
        }
        public void Dispose()
        {
            foreach (var view in views) if (view != null) Release(view.gameObject);
            foreach (var world in worlds) if (world != null) Release(world.gameObject);
        }
        static void Release(Object value) { if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value); }
    }
}
