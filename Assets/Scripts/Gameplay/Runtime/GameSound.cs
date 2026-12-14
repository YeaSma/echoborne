using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoborne.Gameplay
{
    public enum Sfx
    {
        Savur1, Savur2, Savur3, Don, Isabet, Adim, Yuvarlan, Darbe, Olum,
        GolemVur, GolemSavur, GolemToplan, GolemDagil, LavFirlat, LavDus, LavSarj, LavHuzme,
        Sandik, Kapi, Kaya
    }

    // Oyunun bütün sesi. Kendini kurar, sahnelerde nesnesi yoktur; oda değişince de yaşar ki müzik kesilmesin.
    // Sesler Resources/Audio'da, koddan sentezlendi. Grafiksiz koşuda (eğitim, test) kapalıdır; Play o zaman hiçbir şey yapmaz.
    public class GameSound : MonoBehaviour
    {
        private const int Voices = 20;
        private const float Near = 9f;        // oyuncudan bu kadar uzaktaki ses yarıya iner

        private class Entry
        {
            public AudioClip[] Clips;
            public float Volume;
            public SoundGate Gate;
        }

        public static bool Headless { get { return Application.isBatchMode && !ForceInBatch; } }
        public static bool ForceInBatch { get; set; }            // ses testleri ve video çekimi için
        public static float EffectVolume { get; set; } = 0.65f;   // ayar menüsü bunlara bağlanır (0..1)
        public static float MusicVolume { get; set; } = 0.4f;
        public static event Action<string, float, float> Played; // dosya adı, ses seviyesi, perde

        private static GameSound instance;
        public static GameSound Instance { get { return instance; } }

        private readonly Dictionary<Sfx, Entry> sounds = new Dictionary<Sfx, Entry>();
        private readonly Dictionary<UnityEngine.Object, AudioSource> loops = new Dictionary<UnityEngine.Object, AudioSource>();
        private AudioSource[] pool;
        private int next;
        private AudioSource ambient, battle, boss;
        private MusicMix mix;
        private PlayerController player;
        private BossAwakening bossFlow;
        private float nextLook;

        public MusicMood Mood { get; private set; }
        public MusicMix Mix { get { return mix; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (!Headless)
                Create();
        }

        public static void Create()
        {
            if (instance != null)
                return;
            GameObject go = new GameObject("Ses");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GameSound>();
        }

        private void Awake()
        {
            // (en az aralık, en çok eşzamanlı kopya, seviye)
            Add(Sfx.Savur1, 0.05f, 2, 0.5f);
            Add(Sfx.Savur2, 0.05f, 2, 0.5f);
            Add(Sfx.Savur3, 0.05f, 2, 0.6f);
            Add(Sfx.Don, 0.1f, 1, 0.65f);
            Add(Sfx.Isabet, 0.05f, 3, 0.6f, 3);
            Add(Sfx.Adim, 0.12f, 2, 0.22f, 4);
            Add(Sfx.Yuvarlan, 0.2f, 1, 0.5f);
            Add(Sfx.Darbe, 0.1f, 2, 0.75f, 2);
            Add(Sfx.Olum, 1f, 1, 0.9f);
            Add(Sfx.GolemVur, 0.06f, 3, 0.85f);
            Add(Sfx.GolemSavur, 0.1f, 2, 0.6f);
            Add(Sfx.GolemToplan, 0.25f, 2, 0.55f);
            Add(Sfx.GolemDagil, 0.1f, 2, 0.75f);
            Add(Sfx.LavFirlat, 0.07f, 3, 0.45f);
            Add(Sfx.LavDus, 0.07f, 4, 0.55f, 2);
            Add(Sfx.LavSarj, 0.2f, 2, 0.6f);
            Add(Sfx.LavHuzme, 0f, 1, 0.6f);
            Add(Sfx.Sandik, 0.5f, 1, 0.8f);
            Add(Sfx.Kapi, 0.5f, 1, 0.8f);
            Add(Sfx.Kaya, 0.5f, 1, 0.85f);

            pool = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
                pool[i] = Source(false);

            ambient = Music("MuzikOrtam");
            battle = Music("MuzikSavas");
            boss = Music("MuzikBoss");
            double at = AudioSettings.dspTime + 0.2;   // üçü aynı örnekte başlar
            ambient.PlayScheduled(at);
            battle.PlayScheduled(at);
            boss.PlayScheduled(at);
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        private void OnEnable() { SceneManager.sceneLoaded += OnScene; }
        private void OnDisable() { SceneManager.sceneLoaded -= OnScene; }

        private void OnScene(Scene scene, LoadSceneMode mode)
        {
            player = FindAnyObjectByType<PlayerController>();
            bossFlow = FindAnyObjectByType<BossAwakening>();
            nextLook = 0f;
            // sahneyle birlikte yok olanların süren sesi kalmasın
            foreach (AudioSource s in loops.Values)
                Destroy(s);
            loops.Clear();
        }

        private void Add(Sfx id, float interval, int voices, float volume, int variants = 0)
        {
            AudioClip[] clips = new AudioClip[Mathf.Max(1, variants)];
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i] = Resources.Load<AudioClip>("Audio/" + id + (variants > 0 ? (i + 1).ToString() : ""));
                if (clips[i] == null)
                    Debug.LogError("Ses dosyası yok: " + id);
            }
            sounds[id] = new Entry { Clips = clips, Volume = volume, Gate = new SoundGate(interval, voices) };
        }

        private AudioSource Source(bool loop)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;   // kamera uzakta ve uzaklığı değişiyor: yönü ve uzaklığı oyuncuya göre biz veririz
            return s;
        }

        private AudioSource Music(string file)
        {
            AudioSource s = Source(true);
            s.clip = Resources.Load<AudioClip>("Audio/" + file);
            s.volume = 0f;
            s.priority = 0;
            s.ignoreListenerPause = true;
            return s;
        }

        public static void Play(Sfx id, Vector3 at, float pitch = 1f)
        {
            if (instance != null)
                instance.PlayHere(id, at, pitch);
        }

        // owner yaşadıkça süren ses (göz lavı); on=false ya da owner yok olunca susar
        public static void Loop(UnityEngine.Object owner, Sfx id, bool on, Vector3 at)
        {
            if (instance != null)
                instance.LoopHere(owner, id, on, at);
        }

        private void PlayHere(Sfx id, Vector3 at, float pitch)
        {
            Entry e = sounds[id];
            AudioClip clip = e.Clips[UnityEngine.Random.Range(0, e.Clips.Length)];
            if (clip == null || !e.Gate.TryPlay(Time.time, clip.length / pitch))
                return;
            AudioSource s = pool[next];
            next = (next + 1) % pool.Length;
            s.Stop();
            s.clip = clip;
            s.pitch = pitch * UnityEngine.Random.Range(0.95f, 1.05f);
            Place(s, e.Volume, at);
            s.Play();
            Played?.Invoke(clip.name, s.volume, s.pitch);
        }

        private void LoopHere(UnityEngine.Object owner, Sfx id, bool on, Vector3 at)
        {
            AudioSource s;
            if (!loops.TryGetValue(owner, out s))
            {
                if (!on)
                    return;
                s = Source(true);
                s.clip = sounds[id].Clips[0];
                s.Play();
                loops[owner] = s;
                Played?.Invoke(s.clip.name, sounds[id].Volume * EffectVolume, 1f);
            }
            if (on)
                Place(s, sounds[id].Volume, at);
            else
            {
                Destroy(s);
                loops.Remove(owner);
                Played?.Invoke("-LavHuzme", 0f, 1f);
            }
        }

        private void Place(AudioSource s, float volume, Vector3 at)
        {
            Vector3 d = player != null ? at - player.transform.position : Vector3.zero;
            d.y = 0f;
            s.volume = volume * EffectVolume / (1f + d.sqrMagnitude / (Near * Near));
            s.panStereo = Mathf.Clamp(d.x / 14f, -0.6f, 0.6f);   // kamera hep +z'ye bakar: ekranın sağı +x
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + 0.25f;
                Mood = Look();
            }
            MusicMix want = MusicMix.For(Mood, player != null && player.Health.IsDead);
            float dt = Time.unscaledDeltaTime;
            mix.Ambient = MusicMix.Approach(mix.Ambient, want.Ambient, dt);
            mix.Battle = MusicMix.Approach(mix.Battle, want.Battle, dt);
            mix.Boss = MusicMix.Approach(mix.Boss, want.Boss, dt);
            ambient.volume = mix.Ambient * MusicVolume;
            battle.volume = mix.Battle * MusicVolume;
            boss.volume = mix.Boss * MusicVolume;
        }

        private MusicMood Look()
        {
            if (bossFlow != null && bossFlow.Boss != null && !bossFlow.Boss.IsAsleep && !bossFlow.Boss.Health.IsDead)
                return MusicMood.Boss;
            IReadOnlyList<Damageable> all = Damageable.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Team == Team.Enemy && !all[i].IsDead && all[i].GetComponent<Golem>() != null)
                    return MusicMood.Battle;
            return MusicMood.Calm;
        }
    }
}
