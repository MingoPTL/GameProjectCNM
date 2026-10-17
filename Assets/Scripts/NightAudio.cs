using UnityEngine;

namespace ForestSurvival
{
    // Ambient soundscape and music manager handling day/night transitions, horror music, and atmospheric cues.
    public class NightAudio : MonoBehaviour
    {
        ForestRound round;
        AudioSource daySource;
        AudioSource nightSource;
        AudioSource crowSource;

        AudioClip dayClip;
        AudioClip nightClip;
        AudioClip crowClip;
        AudioClip warningClip;
        AudioClip strikeClip;

        float crowTimer;
        bool wasNight;
        bool paused;
        bool ownsWarning, ownsStrike;

        const float DayTargetVolume = 0.35f;
        const float NightTargetVolume = 0.38f;
        const float FadeSpeed = 0.15f;

        public void Initialize(ForestRound owner)
        {
            round = owner;

            // Load high-quality recorded atmospheric tracks
            dayClip = Resources.Load<AudioClip>("Audio/Ambience/DayAmbience");
            nightClip = Resources.Load<AudioClip>("Audio/Music/NightHorror");
            crowClip = Resources.Load<AudioClip>("Audio/Ambience/CrowCaw");

            // Fallbacks for procedural cues
            warningClip = Resources.Load<AudioClip>("Audio/Boss/DeerBossArrival");
            if (warningClip == null) { warningClip = MakeClip("BossNai warning", .8f, 1); ownsWarning = true; }
            strikeClip = Resources.Load<AudioClip>("Audio/Weapons/KnifeHit");
            if (strikeClip == null) { strikeClip = MakeClip("Creature strike", .25f, 2); ownsStrike = true; }

            daySource = CreateLoopSource("DayAmbienceSource", dayClip);
            nightSource = CreateLoopSource("NightMusicSource", nightClip);

            crowSource = gameObject.AddComponent<AudioSource>();
            crowSource.playOnAwake = false;
            crowSource.loop = false;
            crowSource.spatialBlend = 0f;

            // Start with daytime atmosphere active
            if (daySource != null && dayClip != null)
            {
                daySource.volume = DayTargetVolume;
                daySource.Play();
            }

            if (nightSource != null && nightClip != null)
            {
                nightSource.volume = 0f;
                nightSource.Play();
            }

            ResetCrowTimer();
        }

        AudioSource CreateLoopSource(string name, AudioClip clip)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(transform, false);
            AudioSource source = obj.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.clip = clip;
            return source;
        }

        void ResetCrowTimer()
        {
            crowTimer = Random.Range(25f, 50f);
        }

        public void Cue(AudioSource source, bool warning)
        {
            if (source != null)
            {
                source.PlayOneShot(warning ? warningClip : strikeClip, warning ? .55f : .35f);
            }
        }

        void Update()
        {
            if (round == null || round.NightDirector == null) return;

            bool isSimRunning = round.SimulationRunning;
            if (isSimRunning == paused)
            {
                paused = !isSimRunning;
                if (paused)
                {
                    if (daySource != null) daySource.Pause();
                    if (nightSource != null) nightSource.Pause();
                    if (crowSource != null) crowSource.Pause();
                }
                else
                {
                    if (daySource != null) daySource.UnPause();
                    if (nightSource != null) nightSource.UnPause();
                    if (crowSource != null) crowSource.UnPause();
                }
            }

            if (paused) return;

            bool isNight = round.NightDirector.IsNight;

            // Smooth cross-fade between day peaceful ambience and night horror atmosphere
            float targetDayVol = isNight ? 0f : DayTargetVolume;
            float targetNightVol = isNight ? NightTargetVolume : 0f;

            if (daySource != null)
            {
                daySource.volume = Mathf.MoveTowards(daySource.volume, targetDayVol, Time.deltaTime * FadeSpeed);
            }

            if (nightSource != null)
            {
                nightSource.volume = Mathf.MoveTowards(nightSource.volume, targetNightVol, Time.deltaTime * FadeSpeed);
            }

            // State change notifications
            if (isNight != wasNight)
            {
                wasNight = isNight;
                if (isNight)
                {
                    // Slightly quicker initial crow cue when night falls (10-20 seconds in)
                    crowTimer = Random.Range(10f, 20f);
                }
            }

            // Night crow sound at reasonable, non-repetitive random intervals
            if (isNight)
            {
                crowTimer -= Time.deltaTime;
                if (crowTimer <= 0f)
                {
                    PlayNightCrow();
                    ResetCrowTimer();
                }
            }
        }

        void PlayNightCrow()
        {
            if (crowClip == null || crowSource == null) return;

            // Pan subtly to give an immersive sense of a raven in the dark forest trees
            crowSource.panStereo = Random.Range(-0.65f, 0.65f);
            crowSource.pitch = Random.Range(0.88f, 1.12f);
            crowSource.PlayOneShot(crowClip, Random.Range(0.35f, 0.5f));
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
            clip.SetData(samples, 0);
            return clip;
        }

        void OnDestroy()
        {
            if (daySource != null) daySource.Stop();
            if (nightSource != null) nightSource.Stop();
            if (crowSource != null) crowSource.Stop();
            if (ownsWarning && warningClip != null) Destroy(warningClip);
            if (ownsStrike && strikeClip != null) Destroy(strikeClip);
        }
    }
}
