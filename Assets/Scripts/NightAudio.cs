using UnityEngine;

namespace ForestSurvival
{
    // Am thanh tong hop trong project, co the thay bang clip thu am khi co asset chinh thuc.
    public class NightAudio : MonoBehaviour
    {
        ForestRound round;
        AudioSource wind;
        AudioClip windClip, warningClip, strikeClip;
        bool paused;

        public void Initialize(ForestRound owner)
        {
            round = owner;
            windClip = MakeClip("Bloodwood wind", 6, 0);
            warningClip = MakeClip("BossNai warning", .8f, 1);
            strikeClip = MakeClip("Creature strike", .25f, 2);
            wind = gameObject.AddComponent<AudioSource>(); wind.playOnAwake = false;
            wind.loop = true; wind.spatialBlend = 0; wind.clip = windClip; wind.volume = 0;
            wind.Play();
        }

        public void Cue(AudioSource source, bool warning)
        {
            if (source != null) source.PlayOneShot(warning ? warningClip : strikeClip, warning ? .45f : .25f);
        }

        void Update()
        {
            if (round == null) return;
            bool stop = !round.SimulationRunning;
            if (stop != paused) { paused = stop; if (stop) wind.Pause(); else wind.UnPause(); }
            if (!stop) wind.volume = Mathf.MoveTowards(wind.volume, round.NightDirector.IsNight ? .22f : .07f, Time.deltaTime * .08f);
        }

        static AudioClip MakeClip(string name, float seconds, int type)
        {
            const int frequency = 22050;
            float[] samples = new float[Mathf.CeilToInt(seconds * frequency)];
            var random = new System.Random(706 + type);
            float smooth = 0, phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float progress = i / (float)(samples.Length - 1);
                smooth = Mathf.Lerp(smooth, (float)random.NextDouble() * 2 - 1, type == 0 ? .015f : .07f);
                float envelope = Mathf.Sin(progress * Mathf.PI);
                if (type == 0) samples[i] = smooth * 2 * envelope;
                else
                {
                    phase += 2 * Mathf.PI * Mathf.Lerp(type == 1 ? 180 : 90, 45, progress) / frequency;
                    samples[i] = (Mathf.Sin(phase) * .3f + smooth * .7f) * envelope;
                }
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, frequency, false);
            clip.SetData(samples, 0); return clip;
        }
        void OnDestroy()
        {
            if (wind != null) wind.Stop();
            if (windClip != null) Destroy(windClip);
            if (warningClip != null) Destroy(warningClip);
            if (strikeClip != null) Destroy(strikeClip);
        }
    }
}
