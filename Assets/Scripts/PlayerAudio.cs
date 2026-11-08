using UnityEngine;

namespace ForestSurvival
{
    // Local player audio manager for weapons, equipment, movement and feedback effects.
    public class PlayerAudio : MonoBehaviour
    {
        [Range(0, 1)] public float effectsVolume = .7f;

        AudioSource actions, weapon, reload, movement, body;
        AudioClip switchOn, switchOff, pistolShot, rifleShot, knifeSwing, knifeHit, knifeDeflect, emptyClickClip;
        AudioClip knifeDraw, pistolDraw, rifleDraw;
        AudioClip reloadClip, pickup, jump, hurt, heal, keyTurn, cabinetOpen;
        AudioClip[] rifleReloadClips;
        readonly float[] rifleReloadTimes = new float[3];
        int nextReloadCue;
        int rifleReloadCueCount;
        bool rifleReloadActive;
        AudioClip[] footsteps;
        int footstepIndex;
        bool paused;

        void Awake()
        {
            actions = Source();
            weapon = Source();
            reload = Source();
            movement = Source();
            body = Source();

            switchOn = Load("FlashlightOn");
            switchOff = Load("FlashlightOff");
            pistolShot = Load("Weapons/PistolShot", "PistolShot");
            rifleShot = Load("Weapons/RifleShot", "PistolShot");
            knifeSwing = Load("Weapons/KnifeSwing");
            knifeHit = Load("Weapons/KnifeHit");
            knifeDeflect = Load("Weapons/KnifeDeflect");
            knifeDraw = Load("Weapons/KnifeDraw", "Weapons/KnifeSwing");
            pistolDraw = Load("Weapons/PistolDraw", "Weapons/Reload");
            rifleDraw = Load("Weapons/RifleDraw", "Weapons/Reload");
            emptyClickClip = Load("Weapons/EmptyClick", "FlashlightOff");
            reloadClip = Load("Weapons/Reload", "Reload");
            rifleReloadClips = new[] { Load("Weapons/RifleMagazineOut"), Load("Weapons/RifleMagazineIn"), Load("Weapons/RifleBolt") };
            pickup = Load("Player/Interact", "Pickup");
            jump = Load("Player/Jump");
            hurt = Load("Player/Hurt");
            heal = Load("Player/Heal");
            keyTurn = Load("Player/KeyTurn");
            cabinetOpen = Load("Player/CabinetOpen");

            footsteps = new AudioClip[4];
            for (int i = 0; i < 4; i++)
            {
                footsteps[i] = Load("Player/Footstep" + (i + 1));
            }
        }

        AudioSource Source()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0;
            return source;
        }

        AudioClip Load(string path, string fallback = null)
        {
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + path);
            if (clip == null && !string.IsNullOrEmpty(fallback))
            {
                clip = Resources.Load<AudioClip>("Audio/" + fallback);
            }
            if (clip == null)
            {
                Debug.LogWarning("Missing player sound: Audio/" + path);
            }
            return clip;
        }

        public void Switch(bool on)
        {
            AudioClip clip = on ? switchOn : switchOff;
            if (clip != null) actions.PlayOneShot(clip, effectsVolume * .65f);
        }

        // Fire with specific sound for Beretta pistol or AKM assault rifle
        public void Fire(bool isRifle)
        {
            AudioClip clip = isRifle ? rifleShot : pistolShot;
            if (clip != null)
            {
                weapon.pitch = Random.Range(.97f, 1.03f);
                weapon.PlayOneShot(clip, effectsVolume * (isRifle ? .95f : .85f));
            }
        }

        public void Fire() => Fire(false);

        public void DrawGun(bool isRifle)
        {
            AudioClip clip = isRifle ? rifleDraw : pistolDraw;
            if (clip != null)
            {
                weapon.pitch = Random.Range(.98f, 1.02f);
                weapon.PlayOneShot(clip, effectsVolume * .75f);
            }
        }

        public void DrawKnife()
        {
            if (knifeDraw != null)
            {
                weapon.pitch = Random.Range(.98f, 1.03f);
                weapon.PlayOneShot(knifeDraw, effectsVolume * .8f);
            }
        }

        public void CancelKnifeDraw() { weapon.Stop(); }

        public void KnifeSwing()
        {
            if (knifeSwing != null)
            {
                weapon.pitch = Random.Range(.95f, 1.08f);
                weapon.PlayOneShot(knifeSwing, effectsVolume * .8f);
            }
        }

        public void MeleeHit()
        {
            if (knifeHit != null)
            {
                weapon.pitch = Random.Range(.92f, 1.05f);
                weapon.PlayOneShot(knifeHit, effectsVolume * .9f);
            }
        }
        public void Deflect()
        {
            if (knifeDeflect == null) return;
            weapon.pitch = 1;
            weapon.PlayOneShot(knifeDeflect, effectsVolume * .9f);
        }

        public void Footstep(bool sprinting, bool crouching)
        {
            if (footsteps == null || footsteps.Length == 0) return;
            AudioClip clip = footsteps[footstepIndex % footsteps.Length];
            footstepIndex = (footstepIndex + 1) % footsteps.Length;
            if (clip == null) return;

            float volume = effectsVolume * (crouching ? .25f : sprinting ? .75f : .45f);
            movement.pitch = Random.Range(.93f, 1.07f);
            movement.PlayOneShot(clip, volume);
        }

        public void Jump()
        {
            if (jump != null)
            {
                movement.pitch = 0.95f;
                movement.PlayOneShot(jump, effectsVolume * .7f);
            }
        }

        public void Hurt()
        {
            if (hurt != null)
            {
                body.pitch = Random.Range(.92f, 1.04f);
                body.PlayOneShot(hurt, effectsVolume * .85f);
            }
        }

        public void Heal()
        {
            if (heal != null)
            {
                body.pitch = 1f;
                body.PlayOneShot(heal, effectsVolume * .75f);
            }
        }

        public void KeyTurn()
        {
            if (keyTurn != null)
            {
                actions.pitch = Random.Range(.98f, 1.02f);
                actions.PlayOneShot(keyTurn, effectsVolume * .7f);
            }
        }

        public void CabinetOpen()
        {
            if (cabinetOpen != null)
            {
                actions.pitch = 1f;
                actions.PlayOneShot(cabinetOpen, effectsVolume * .75f);
            }
        }

        public void EmptyClick()
        {
            AudioClip clip = emptyClickClip != null ? emptyClickClip : switchOff;
            if (clip != null)
            {
                weapon.pitch = 1.6f;
                weapon.PlayOneShot(clip, effectsVolume * .65f);
                weapon.pitch = 1f;
            }
        }

        public void Pickup()
        {
            if (pickup != null) actions.PlayOneShot(pickup, effectsVolume * .6f);
        }

        public void Reload(float duration) => Reload(duration, false, 0);

        public void Reload(float duration, bool isRifle, int variant)
        {
            CancelReload();
            if (duration <= 0) return;
            if (isRifle)
            {
                var data = BurnerModel.GetDefinition("AKM");
                var range = variant == 0 ? data.reload1 : data.reload2;
                var cues = variant == 0 ? data.reload1SoundFrames : data.reload2SoundFrames;
                if (cues != null && cues.Length >= 2 && cues.Length <= 3 && rifleReloadClips[0] != null && rifleReloadClips[1] != null && rifleReloadClips[2] != null)
                {
                    rifleReloadCueCount = cues.Length;
                    for (int i = 0; i < rifleReloadCueCount; i++)
                        rifleReloadTimes[i] = Mathf.Clamp01((cues[i] - range[0]) / (float)Mathf.Max(1, range[1] - range[0])) * duration;
                    reload.clip = null;
                    reload.pitch = 1;
                    reload.volume = effectsVolume * .8f;
                    rifleReloadActive = true;
                    TickReloadAudio(0);
                    return;
                }
            }
            if (reloadClip == null) return;
            reload.clip = reloadClip;
            reload.volume = effectsVolume * .8f;
            reload.pitch = Mathf.Clamp(reloadClip.length / duration, .5f, 2f);
            reload.Play();
        }

        // Use the same elapsed gameplay time as the sampled hand animation.
        // Short mechanical cues retain their natural pitch across both reload takes.
        public void TickReloadAudio(float elapsed)
        {
            if (!rifleReloadActive || paused) return;
            while (nextReloadCue < rifleReloadCueCount && elapsed >= rifleReloadTimes[nextReloadCue])
                reload.PlayOneShot(rifleReloadClips[nextReloadCue++]);
            if (nextReloadCue == rifleReloadCueCount) rifleReloadActive = false;
        }

        public void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            if (value)
            {
                actions.Pause();
                weapon.Pause();
                reload.Pause();
                movement.Pause();
                body.Pause();
            }
            else
            {
                actions.UnPause();
                weapon.UnPause();
                reload.UnPause();
                movement.UnPause();
                body.UnPause();
            }
        }

        public void StopAll()
        {
            actions.Stop();
            weapon.Stop();
            CancelReload();
            movement.Stop();
            body.Stop();
        }

        public void StopGameplay()
        {
            weapon.Stop(); CancelReload(); movement.Stop();
            // Result menus stop gameplay, but the last hurt/key/cabinet cue should finish.
            actions.UnPause(); body.UnPause();
        }

        public void CancelReload()
        {
            rifleReloadActive = false;
            nextReloadCue = 0;
            rifleReloadCueCount = 0;
            reload.Stop();
        }
    }
}
