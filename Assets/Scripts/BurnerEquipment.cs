using UnityEngine;

namespace ForestSurvival
{
    public sealed class BurnerEquipment
    {
        readonly Survivor player;
        readonly BurnerModel[] views = new BurnerModel[4], worlds = new BurnerModel[4];
        float clock, shotTime = 10, deltaTime;
        int shotId;
        int shotWeapon = -1;
        int active;
        bool firstPersonView;
        float rifleKick, rifleKickVelocity, rifleSide, rifleSideVelocity;
        public Vector3 MuzzlePosition => (firstPersonView ? views[active] : worlds[active]).Muzzle.position;
        public Vector3 MuzzleForward => (firstPersonView ? views[active] : worlds[active]).MuzzleForward;
        public Vector3 BladeTip => (firstPersonView ? views[active] : worlds[active]).BladeTip;
        public Vector3 RightHand => worlds[active].RightHand.position;
        public Vector3 LeftHand => worlds[active].LeftHand.position;
        internal BurnerModel ActiveView => views[active];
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
        public void OnShot()
        {
            shotTime = 0; shotId++;
            shotWeapon = player.RifleSelected ? 0 : 1;
            if (!player.RifleSelected) return;
            // Impulses preserve the recovery already in flight during automatic fire.
            rifleKickVelocity = Mathf.Min(168, rifleKickVelocity + 108);
            rifleSideVelocity += (shotId % 2 == 0 ? 1 : -1) * 18;
        }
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
        public void Tick(float dt)
        {
            dt = Mathf.Max(0, dt);
            deltaTime = dt; clock += dt; shotTime += dt;
            Spring(ref rifleKick, ref rifleKickVelocity, dt);
            Spring(ref rifleSide, ref rifleSideVelocity, dt);
        }
        static void Spring(ref float position, ref float velocity, float dt)
        {
            // Exact critically damped integration keeps the response stable at any FPS.
            const float frequency = 32;
            float decay = Mathf.Exp(-frequency * dt), change = velocity + frequency * position;
            position = (position + change * dt) * decay;
            velocity = (velocity - frequency * change * dt) * decay;
        }
        public void Pose(float aiming, bool firstPerson, bool reloading, float reloadProgress, SurvivorEquipmentFit fit = null)
        {
            firstPersonView = firstPerson;
            active = player.Healing ? 3 : player.KnifeEquipped ? 2 : player.RifleSelected ? 0 : 1;
            bool equipped = player.Healing || player.KnifeEquipped || player.GunEquipped;
            bool drawing = player.GunDrawing;
            if (drawing) aiming = 0;
            if (active != 0 || !equipped || reloading || drawing)
                rifleKick = rifleKickVelocity = rifleSide = rifleSideVelocity = 0;
            for (int i = 0; i < 4; i++)
            { views[i].gameObject.SetActive(equipped && firstPerson && i == active); worlds[i].gameObject.SetActive(equipped && !firstPerson && i == active); }
            var view = views[active];
            Sample(view, reloading, reloadProgress); Sample(worlds[active], reloading, reloadProgress);
            // Align the iron sights in the authored rest pose, not the moving muzzle/barrel axis.
            // Keeping the calibration fixed preserves recoil and leaves space behind the stock.
            Vector3 hip = new Vector3(0, -.015f, .04f);
            view.transform.localPosition = active < 2 ? Vector3.Lerp(hip, BurnerModel.Vector(view.Data.aimPosition), aiming) : new Vector3(0, -.015f, .04f);
            view.transform.localRotation = Quaternion.identity;
            Vector3 drawOffset = Vector3.zero;
            Vector3 recoilOffset = Vector3.zero;
            if (drawing)
            {
                float lowered = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .68f, player.GunDrawProgress));
                drawOffset = new Vector3(active == 0 ? .10f : .16f, -.26f, -.075f) * lowered;
                view.transform.localPosition += drawOffset;
                view.transform.localRotation = Quaternion.Euler(27f * lowered, -11f * lowered, 9f * lowered);
            }
            else if (active == 0 && equipped && !reloading)
            {
                float strength = Mathf.Lerp(1, .45f, aiming);
                recoilOffset = new Vector3(rifleSide * .002f, rifleKick * .0015f, -rifleKick * .014f) * strength;
                Quaternion recoil = Quaternion.Euler(-rifleKick * 2.5f * strength, rifleSide * .6f * strength, rifleSide * .9f * strength);
                // Rotate the full hand/weapon rig about the grip, preserving both hands.
                view.transform.localRotation = recoil;
                view.transform.localPosition += recoilOffset + view.IdleRightHand - recoil * view.IdleRightHand;
            }
            float breath = Mathf.Sin(clock * 1.7f) * .0012f * (1 - aiming);
            view.transform.localPosition += Vector3.up * breath;
            Quaternion rotation = player.BodyLookRotation;
            Vector3 shoulder = player.transform.position + Vector3.up * (1.43f - (fit != null ? fit.crouchDrop : .55f) * player.CrouchAmount);
            Vector3 position = active == 0 ? new Vector3(.20f, -.20f, .10f) : active == 1 ? new Vector3(.22f, -.07f, .36f) : new Vector3(.22f, -.17f, .32f);
            position += drawOffset * .75f;
            if (fit != null) position += fit.Offset(active);
            Quaternion worldRotation = rotation * view.transform.localRotation;
            worlds[active].transform.localScale = Vector3.one * (fit != null ? fit.worldWeaponScale : 1);
            // The grip of a broad torso stays in front of the body when aiming down;
            // rotating its entire offset by pitch pushes the weapon into the chest.
            Quaternion placement = fit != null && fit.keepGripOutsideBody ? player.transform.rotation : rotation;
            worlds[active].transform.SetPositionAndRotation(shoulder + placement * position + rotation * recoilOffset - worldRotation * Vector3.Scale(worlds[active].IdleRightHand, worlds[active].transform.localScale), worldRotation);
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
            else if (active < 2 && player.GunDrawing) { motion = 9; range = model.Data.draw; t = player.GunDrawProgress; }
            else if (active < 2 && reloading) { motion = 5 + player.ReloadVariant; range = player.ReloadVariant == 0 ? model.Data.reload1 : model.Data.reload2; t = progress; }
            // AKM recoil is a continuous whole-rig spring; do not restart its long
            // demonstration take every 0.1 seconds. Beretta retains its authored shot.
            else if (active == 1 && shotWeapon == active && shotTime < BurnerModel.ShotDuration(model.Data))
            { motion = 10 + shotId; range = model.Data.shoot; t = shotTime / BurnerModel.ShotDuration(model.Data); }
            float blendSeconds = motion == 9 ? 0 : motion >= 10 ? .035f : .18f;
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
