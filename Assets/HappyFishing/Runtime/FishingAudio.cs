using UnityEngine;

namespace HappyFishing
{
    internal sealed partial class FishingGame
    {
        private const float AmbienceVolume = .135f;
        private const float AmbienceFadeSeconds = .65f;
        private AudioSource musicSource;
        private AudioClip fishingTheme;
        private AudioClip finaleTheme;
        private int fishingMusicSample;
        private AudioSource effectsSource;
        private AudioSource ambienceSource;
        private AudioClip[] worldAmbience;
        private AudioClip ambienceTarget;
        private float ambienceGain;
        private AudioClip[] cues;
        private AudioClip levelCompleteCue;
        private AudioClip firstCatchCheer;
        private AudioClip masterCatchCheer;

        private void CreateAudio()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            effectsSource = gameObject.AddComponent<AudioSource>();
            effectsSource.playOnAwake = false;
            ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.playOnAwake = false;
            ambienceSource.loop = true;
            worldAmbience = new[]
            {
                Resources.Load<AudioClip>("HappyFishing/Ambience/lake"),
                Resources.Load<AudioClip>("HappyFishing/Ambience/river"),
                Resources.Load<AudioClip>("HappyFishing/Ambience/sea"),
                Resources.Load<AudioClip>("HappyFishing/Ambience/ocean")
            };
            levelCompleteCue = Resources.Load<AudioClip>("HappyFishing/level-complete");
            firstCatchCheer = Resources.Load<AudioClip>("HappyFishing/Celebration/yay");
            masterCatchCheer = Resources.Load<AudioClip>("HappyFishing/Celebration/hooray");
            cues = new[]
            {
                BuildClip("Confirm", new[] { 72, 76 }, .055f, .24f),
                BuildClip("Move", new[] { 76 }, .045f, .14f),
                BuildClip("Bite", new[] { 67, 72, 79 }, .105f, .32f),
                BuildClip("Catch", new[] { 72, 76, 79, 84 }, .12f, .29f),
                BuildClip("Escape", new[] { 69, 65, 60 }, .105f, .22f)
            };
            fishingTheme = BuildClip("Lakeside theme",
                new[] { 60, 64, 67, 72, 67, 64, 62, 67, 59, 62, 67, 71, 67, 62, 64, 67,
                    57, 60, 64, 69, 64, 62, 60, 64, 53, 57, 60, 65, 64, 60, 55, 59 },
                .39f, .16f);
            finaleTheme = Resources.Load<AudioClip>("HappyFishing/Finale/victory");
            UpdateAudio();
        }

        private void SelectMusic()
        {
            AudioClip next = screen == Screen.Finished && finaleTheme ? finaleTheme : fishingTheme;
            if (musicSource.clip == next) return;
            if (musicSource.clip == fishingTheme) fishingMusicSample = musicSource.timeSamples;
            musicSource.clip = next;
            if (next == fishingTheme) musicSource.timeSamples = fishingMusicSample;
            musicSource.Play();
        }

        private void UpdateAudio()
        {
            musicSource.volume = profile.music;
            effectsSource.volume = profile.effects;
            ApplyAmbienceVolume();
        }

        private void SelectAmbience()
        {
            bool inLocation = IsFishing || screen is Screen.Catch or Screen.Escaped or Screen.OutOfBait or Screen.Pause or Screen.Results;
            ambienceTarget = inLocation ? worldAmbience[world] : null;
        }

        private void UpdateAmbience(float delta)
        {
            AudioClip playing = ambienceSource.clip;
            float targetGain = playing && playing == ambienceTarget ? 1f : 0f;
            if (ambienceGain != targetGain)
            {
                ambienceGain = Mathf.MoveTowards(ambienceGain, targetGain, delta / AmbienceFadeSeconds);
                ApplyAmbienceVolume();
            }
            if (ambienceGain > 0f || playing == ambienceTarget) return;

            ambienceSource.Stop();
            ambienceSource.clip = ambienceTarget;
            if (ambienceTarget) ambienceSource.Play();
        }

        private void ApplyAmbienceVolume() => ambienceSource.volume = ambienceGain * AmbienceVolume * profile.effects;

        private void PlayCue(int index) => effectsSource.PlayOneShot(cues[index]);

        private void PlayCatchCue()
        {
            AudioClip cheer = IsMaster ? masterCatchCheer : IsFirstCatch ? firstCatchCheer : null;
            if (cheer) effectsSource.PlayOneShot(cheer);
            else PlayCue(3);
        }

        private void OnDestroy()
        {
            pad?.ResetHaptics();
            Destroy(reelSafeSprite);
            Destroy(reelYellowSprite);
            Destroy(reelRedSprite);
            Destroy(fishingTheme);
            if (cues == null) return;
            foreach (AudioClip cue in cues) Destroy(cue);
        }

        private static AudioClip BuildClip(string title, int[] notes, float beat, float amplitude)
        {
            const int sampleRate = 24000;
            int samplesPerNote = Mathf.RoundToInt(sampleRate * beat);
            var samples = new float[samplesPerNote * notes.Length];
            for (int note = 0; note < notes.Length; note++)
            {
                float frequency = 440 * Mathf.Pow(2, (notes[note] - 69) / 12f);
                for (int sample = 0; sample < samplesPerNote; sample++)
                {
                    float t = sample / (float)sampleRate;
                    float angle = 2 * Mathf.PI * frequency * t;
                    float envelope = Mathf.Min(1, t * 280) * Mathf.Clamp01((beat - t) * 80) * Mathf.Exp(-t * 7);
                    samples[note * samplesPerNote + sample] = amplitude * envelope *
                        (Mathf.Sin(angle) + .20f * Mathf.Sin(angle * 2) + .10f * Mathf.Sin(angle * 3));
                }
            }
            AudioClip clip = AudioClip.Create(title, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
