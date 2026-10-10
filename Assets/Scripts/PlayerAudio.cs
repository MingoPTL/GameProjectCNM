using UnityEngine;

namespace ForestSurvival
{
    // Short local-player effects; Resources keeps the clips available in player builds.
    public class PlayerAudio : MonoBehaviour
    {
        [Range(0, 1)] public float effectsVolume = .7f;
        AudioSource actions, weapon, reload;
        AudioClip switchOn, switchOff, shot, reloadClip, pickup;
        bool paused;
        void Awake()
        {
            actions = Source(); weapon = Source(); reload = Source();
            switchOn = Load("FlashlightOn"); switchOff = Load("FlashlightOff");
            shot = Load("PistolShot"); reloadClip = Load("Reload");
            pickup = Load("Pickup");
        }
        AudioSource Source()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = false; source.spatialBlend = 0;
            return source;
        }
        AudioClip Load(string name)
        {
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) Debug.LogWarning("Missing player sound: Audio/" + name);
            return clip;
        }
        public void Switch(bool on) { AudioClip clip = on ? switchOn : switchOff; if (clip != null) actions.PlayOneShot(clip, effectsVolume * .65f); }
        public void Fire() { if (shot != null) weapon.PlayOneShot(shot, effectsVolume); }
        public void EmptyClick() { if (switchOff != null) { weapon.pitch = 1.8f; weapon.PlayOneShot(switchOff, effectsVolume * .7f); weapon.pitch = 1f; } }
        public void Pickup() { if (pickup != null) actions.PlayOneShot(pickup, effectsVolume * .6f); }
        public void Reload(float duration)
        {
            if (reloadClip == null) return;
            reload.clip = reloadClip; reload.volume = effectsVolume * .8f;
            reload.pitch = Mathf.Clamp(reloadClip.length / duration, .5f, 2f);
            reload.Play();
        }
        public void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            if (value) { actions.Pause(); weapon.Pause(); reload.Pause(); }
            else { actions.UnPause(); weapon.UnPause(); reload.UnPause(); }
        }
        public void StopAll() { actions.Stop(); weapon.Stop(); reload.Stop(); }
        public void CancelReload() { reload.Stop(); }
    }
}
