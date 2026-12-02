using UnityEngine;

namespace HappyFishing
{
    internal sealed partial class FishingGame
    {
        private AudioSource musicSource;
        private AudioSource effectsSource;
        private AudioClip[] cues;
        private AudioClip levelCompleteCue;

        private void CreateAudio()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            effectsSource = gameObject.AddComponent<AudioSource>();
            effectsSource.playOnAwake = false;
            levelCompleteCue = Resources.Load<AudioClip>("HappyFishing/level-complete");
            cues = new[]
            {
                BuildClip("Confirm", new[] { 72, 76 }, .055f, .24f),
                BuildClip("Move", new[] { 76 }, .045f, .14f),
                BuildClip("Bite", new[] { 67, 72, 79 }, .105f, .32f),
                BuildClip("Catch", new[] { 72, 76, 79, 84 }, .12f, .29f),
                BuildClip("Escape", new[] { 69, 65, 60 }, .105f, .22f)
            };
            musicSource.clip = BuildClip("Lakeside theme",
                new[] { 60, 64, 67, 72, 67, 64, 62, 67, 59, 62, 67, 71, 67, 62, 64, 67,
                    57, 60, 64, 69, 64, 62, 60, 64, 53, 57, 60, 65, 64, 60, 55, 59 },
                .39f, .16f);
            UpdateAudio();
            musicSource.Play();
        }

        private void UpdateAudio()
        {
            musicSource.volume = profile.music;
            effectsSource.volume = profile.effects;
        }

        private void PlayCue(int index) => effectsSource.PlayOneShot(cues[index]);

        private void OnDestroy()
        {
            pad?.ResetHaptics();
            Destroy(reelSafeSprite);
            Destroy(reelYellowSprite);
            Destroy(reelRedSprite);
            if (musicSource && musicSource.clip) Destroy(musicSource.clip);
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
