using UnityEngine;

// Фоновая музыка: спокойный «призрачный» эмбиент, который создаётся прямо в коде
// (мягкие аккорды и перебор), поэтому аудиофайлы не нужны. Включается в настройках.
public class Music : MonoBehaviour
{
    private const int Rate = 22050;
    private const float Beat = 0.5f;          // секунд на ноту перебора
    private static readonly int[][] Chords =  // аккорды в полутонах от ля (A3 = 220 Гц): Am, F, C, G
    {
        new[] { 0, 3, 7 }, new[] { -4, 0, 3 }, new[] { 3, 7, 10 }, new[] { -2, 2, 5 },
    };

    private AudioSource source;

    private void Start()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.clip = Compose();
        source.loop = true;
        source.spatialBlend = 0f; // звучит «в голове», а не из точки комнаты
        source.volume = 0f;
        source.Play();
    }

    private void Update()
    {
        // В бою чуть громче и тревожнее.
        bool battle = GameManager.Instance.Phase == GamePhase.Battle;
        float target = Settings.MusicOn ? (battle ? 0.22f : 0.15f) : 0f;
        source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * 0.3f);
        source.pitch = Mathf.MoveTowards(source.pitch, battle ? 1.06f : 1f, Time.unscaledDeltaTime * 0.1f);
    }

    private static AudioClip Compose()
    {
        int notesPerChord = 8;
        float chordLength = notesPerChord * Beat;
        int count = (int)(Rate * chordLength * Chords.Length);
        float[] data = new float[count];

        for (int c = 0; c < Chords.Length; c++)
        {
            int start = (int)(c * chordLength * Rate);
            int[] chord = Chords[c];

            // Мягкий фон: аккорд на октаву ниже, плавно нарастает и затухает.
            for (int i = 0; i < chordLength * Rate; i++)
            {
                float t = i / (float)Rate;
                float envelope = Mathf.Sin(Mathf.PI * t / chordLength);
                float sample = 0f;
                foreach (int note in chord)
                    sample += Mathf.Sin(2f * Mathf.PI * Freq(note - 12) * t);
                data[start + i] += sample / chord.Length * 0.25f * envelope;
            }

            // Перебор: ноты аккорда по очереди, каждая звенит и затихает.
            for (int n = 0; n < notesPerChord; n++)
            {
                float freq = Freq(chord[n % chord.Length] + (n >= 4 ? 12 : 0));
                int noteStart = start + (int)(n * Beat * Rate);
                int length = (int)(Beat * 2f * Rate);
                for (int i = 0; i < length && noteStart + i < count; i++)
                {
                    float t = i / (float)Rate;
                    float tone = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * freq * t);
                    data[noteStart + i] += tone * Mathf.Exp(-t * 3f) * 0.12f;
                }
            }
        }

        AudioClip clip = AudioClip.Create("Music", count, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static float Freq(int semitones) => 220f * Mathf.Pow(2f, semitones / 12f);
}
