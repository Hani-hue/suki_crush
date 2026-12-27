using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SukiCrush
{
    public enum Sfx
    {
        Click, Swap, Invalid, Match, Special, Explode, Hit, Heal, Shield, Hint, Star, Win, Lose,
        EnemyAttack, Block, Striped, Warning, Pause, Reward
    }

    /// <summary>
    /// Singleton audio: satu source BGM dan satu source SFX. SFX diambil dari Resources/Audio; kalau filenya tidak ada, dipakai nada sintetis.
    /// Taruh file di Resources/Audio dengan nama enum (misalnya "Match") untuk menggantinya.
    /// BGM adalah playlist acak dari semua lagu di Resources/Audio/BGM: ganti lagu tiap pindah scene dan tiap lagu habis.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        static AudioManager instance;
        AudioSource bgm, sfx;
        readonly Dictionary<Sfx, AudioClip> clips = new();
        readonly Dictionary<Sfx, float> lastPlayed = new();
        AudioClip[] playlist;
        readonly List<AudioClip> queue = new();   // sisa lagu di putaran acak ini
        bool bgmOn;
        int silentFrames;
        const float BgmScale = 0.5f;   // BGM selalu lebih pelan dari SFX

        public static AudioManager I
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("AudioManager");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<AudioManager>();
                }
                return instance;
            }
        }

        public float Volume
        {
            get => PlayerPrefs.GetFloat("volume", 0.7f);
            set
            {
                PlayerPrefs.SetFloat("volume", Mathf.Clamp01(value));
                PlayerPrefs.Save();
                ApplyVolume();
            }
        }

        void Awake()
        {
            bgm = gameObject.AddComponent<AudioSource>();
            playlist = Resources.LoadAll<AudioClip>("Audio/BGM");
            sfx = gameObject.AddComponent<AudioSource>();
            ApplyVolume();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        // Scene pertama sudah dimuat sebelum AudioManager ada, jadi lagu pertamanya dimulai di sini.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartPlaylist() => I.NextTrack();

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => NextTrack();

        void Update()
        {
            // Tunggu beberapa frame: isPlaying bisa sesaat false saat jendela game baru kembali aktif.
            if (!bgmOn || bgm.isPlaying) { silentFrames = 0; return; }
            if (++silentFrames > 20) NextTrack();
        }

        void ApplyVolume() { sfx.volume = Volume; bgm.volume = Volume * BgmScale; }

        public AudioClip CurrentTrack => bgm.clip;

        /// <summary>Putar lagu acak berikutnya. Semua lagu kebagian dulu sebelum ada yang terulang.</summary>
        public void NextTrack()
        {
            if (playlist.Length == 0) return;
            if (queue.Count == 0)
            {
                queue.AddRange(playlist);
                if (queue.Count > 1) queue.Remove(bgm.clip);   // jangan langsung mengulang lagu terakhir
            }
            int i = Random.Range(0, queue.Count);
            bgm.clip = queue[i];
            queue.RemoveAt(i);
            silentFrames = 0;
            bgmOn = true;
            bgm.Play();
        }

        public void StopBgm() { bgmOn = false; bgm.Stop(); }

        public void Play(Sfx id, float pitch = 1f)
        {
            // Batasi suara yang sama supaya tidak menumpuk.
            if (lastPlayed.TryGetValue(id, out float t) && Time.unscaledTime - t < 0.05f) return;
            lastPlayed[id] = Time.unscaledTime;
            if (!clips.TryGetValue(id, out var clip) || clip == null)
            {
                clip = Resources.Load<AudioClip>("Audio/" + id);
                if (clip == null) clip = Synth(id);
                clips[id] = clip;
            }
            sfx.pitch = pitch;
            sfx.PlayOneShot(clip);
        }

        static AudioClip Synth(Sfx id) => id switch
        {
            Sfx.Click => Tone(0.06f, 700),
            Sfx.Swap => Tone(0.1f, 400, 600),
            Sfx.Invalid => Tone(0.1f, 160, 130),
            Sfx.Match => Tone(0.08f, 520, 780),
            Sfx.Special => Tone(0.09f, 660, 880, 1320),
            Sfx.Explode => Tone(0.1f, 220, 150, 90),
            Sfx.Hit => Tone(0.09f, 190, 110),
            Sfx.Heal => Tone(0.09f, 523, 659),
            Sfx.Shield => Tone(0.1f, 330, 392),
            Sfx.Hint => Tone(0.12f, 1200),
            Sfx.Star => Tone(0.12f, 880, 1175),
            Sfx.EnemyAttack => Tone(0.1f, 150, 90),
            Sfx.Block => Tone(0.08f, 440, 330),
            Sfx.Striped => Tone(0.07f, 500, 800, 1100),
            Sfx.Warning => Tone(0.18f, 600, 450, 600),
            Sfx.Pause => Tone(0.08f, 600, 400),
            Sfx.Reward => Tone(0.1f, 660, 880, 1175),
            Sfx.Win => Tone(0.16f, 523, 659, 784, 1047),
            _ => Tone(0.22f, 392, 330, 262, 196)
        };

        static AudioClip Tone(float noteLength, params float[] notes)
        {
            const int rate = 44100;
            int per = (int)(noteLength * rate);
            var data = new float[per * notes.Length];
            for (int n = 0; n < notes.Length; n++)
                for (int i = 0; i < per; i++)
                {
                    float t = (float)i / per;
                    float env = Mathf.Min(1f, t * 20f) * (1f - t);
                    data[n * per + i] = Mathf.Sin(2f * Mathf.PI * notes[n] * i / rate) * env * 0.4f;
                }
            var clip = AudioClip.Create("sfx", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
