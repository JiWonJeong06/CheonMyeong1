using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 소리 (사운드 기획서 v1.2 기준). 앱이 켜질 때 Resources/SoundManager 프리팹을 하나 만들어 씬이 바뀌어도 유지한다.
    /// - 배경음: 씬 이름에 맞는 곡을 튼다 (sceneMusic). 보스전은 bossMusic. 같은 곡이면 이어서 튼다.
    /// - 효과음: Sound.Play(Sfx.Hit)처럼 이름으로 튼다. 소리마다 음량·피치 흔들림·동시 최대 수·최소 간격을 Inspector에서 고친다.
    /// - 레벨업·일시정지·결과·결계 중에는 배경음을 작고 먹먹하게.
    /// - 일시정지 창의 배경음/효과음 켜기·끄기(save.json의 bgmOn·sfxOn)를 따른다.
    /// - 씬의 모든 버튼에 누름 소리(SFX_UI_Click)를 붙인다.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        [Serializable]
        public class SfxEntry
        {
            [Tooltip("코드에서 부르는 이름 (파일 이름과 같게)")]
            public string key;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("자주 나는 소리는 피치를 이만큼 무작위로 흔든다 (0.05 = ±5%)")]
            [Range(0f, 0.2f)] public float pitchJitter;
            [Tooltip("같은 소리 동시 최대 수")]
            [Min(1)] public int maxVoices = 4;
            [Tooltip("같은 소리를 다시 틀 수 있는 최소 간격 (초)")]
            [Min(0f)] public float minInterval;
            [Tooltip("소리가 많을 때 먼저 남길 순서 (0이 가장 높음)")]
            [Range(0, 256)] public int priority = 128;
            [Tooltip("일시정지 중에도 들리게 (버튼 소리 등)")]
            public bool playWhilePaused;

            [NonSerialized] public float lastTime = -99f;
        }

        [Serializable]
        public class SceneMusic
        {
            public string scene;
            public AudioClip music;
        }

        public static SoundManager Instance { get; private set; }

        [Header("음량 (기획서: 배경음 70% · 효과음 90%)")]
        [Tooltip("저장 파일이 없을 때만 쓰는 음량. 평소엔 설정 창 슬라이더 값(save.json bgmVolume·sfxVolume)을 따른다")]
        [SerializeField, Range(0f, 1f)] float bgmVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] float sfxVolume = 0.9f;

        float BgmVol { get { var s = SaveData.Current; return s != null ? s.bgmVolume : bgmVolume; } }
        float SfxVol { get { var s = SaveData.Current; return s != null ? s.sfxVolume : sfxVolume; } }

        [Header("배경음")]
        [SerializeField] SceneMusic[] sceneMusic = Array.Empty<SceneMusic>();
        [SerializeField] AudioClip bossMusic;
        [Tooltip("정신병 결계 안에서 반복하는 소리")]
        [SerializeField] AudioClip dimensionAmbience;
        [SerializeField, Range(0f, 1f)] float ambienceVolume = 0.8f;
        [Tooltip("곡을 바꿀 때 줄었다가 커지는 시간 (초)")]
        [SerializeField, Min(0f)] float musicFadeSeconds = 0.6f;

        [Header("먹먹하게 (레벨업·일시정지·결과·결계)")]
        [SerializeField, Min(10f)] float muffledCutoff = 900f;
        [SerializeField, Range(0f, 1f)] float muffledVolume = 0.45f;
        [SerializeField, Min(0.01f)] float muffleSeconds = 0.25f;

        [Header("효과음")]
        [SerializeField] SfxEntry[] sfx = Array.Empty<SfxEntry>();
        [Tooltip("동시에 낼 수 있는 효과음 수")]
        [SerializeField, Min(4)] int voiceCount = 24;
        [Tooltip("씬의 모든 버튼에 누름 소리를 붙인다")]
        [SerializeField] bool buttonClickSound = true;

        readonly Dictionary<string, SfxEntry> _byKey = new Dictionary<string, SfxEntry>();
        readonly Dictionary<AudioClip, SfxEntry> _byClip = new Dictionary<AudioClip, SfxEntry>();
        readonly HashSet<string> _muffle = new HashSet<string>();
        AudioSource[] _voices;
        SfxEntry[] _voiceEntry;
        AudioSource _music;
        AudioLowPassFilter _lowPass;
        AudioSource _ambience;
        float _musicFade = 1f;
        float _muffleT;
        Coroutine _musicSwitch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var prefab = Resources.Load<SoundManager>("SoundManager");
            if (prefab != null) Instantiate(prefab).name = "SoundManager";
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            foreach (var e in sfx)
            {
                if (e == null || string.IsNullOrEmpty(e.key)) continue;
                _byKey[e.key] = e;
                if (e.clip != null) _byClip[e.clip] = e;
            }

            _voices = new AudioSource[voiceCount];
            _voiceEntry = new SfxEntry[voiceCount];
            for (int i = 0; i < voiceCount; i++)
                _voices[i] = NewSource("Voice" + i, false);

            _music = NewSource("Music", true);
            _music.ignoreListenerPause = true; // 일시정지 중에는 먹먹하게만
            _lowPass = _music.gameObject.AddComponent<AudioLowPassFilter>();
            _lowPass.cutoffFrequency = 22000f;
            _ambience = NewSource("Ambience", true);

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void Start()
        {
            // 처음 켠 씬(타이틀)에서 sceneLoaded를 놓쳤어도 배경음이 나오게
            if (_music != null && _musicSwitch == null)
                PlaySceneMusicInternal(SceneManager.GetActiveScene().name); // 같은 곡이 이미 나오고 있으면 그대로 둠
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        AudioSource NewSource(string n, bool loop)
        {
            var go = new GameObject(n);
            go.SetActive(false); // 소리 칸을 붙이는 순간 빈 칸이 저절로 재생되지 않게 (playOnAwake 기본값이 켜짐)
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            go.SetActive(true);
            return s;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            _muffle.Clear();
            SetAmbience(false);
            PlaySceneMusicInternal(scene.name);
            if (buttonClickSound)
                foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    b.onClick.AddListener(() => Sound.Play(Sfx.UiClick));
        }

        void Update()
        {
            var save = SaveData.Current;
            bool bgmOn = save == null || save.bgmOn;
            bool sfxOn = save == null || save.sfxOn;

            float target = _muffle.Count > 0 ? 1f : 0f;
            _muffleT = Mathf.MoveTowards(_muffleT, target, Time.unscaledDeltaTime / muffleSeconds);
            _lowPass.cutoffFrequency = Mathf.Lerp(22000f, muffledCutoff, _muffleT);
            _music.volume = BgmVol * _musicFade * Mathf.Lerp(1f, muffledVolume, _muffleT);
            _music.mute = !bgmOn;
            _ambience.volume = SfxVol * ambienceVolume;
            _ambience.mute = !sfxOn;
            foreach (var v in _voices) v.mute = !sfxOn;
        }

        // ───── 배경음 ─────

        void PlaySceneMusicInternal(string sceneName)
        {
            AudioClip clip = FindSceneMusic(sceneName);
            // 에디터에서 저장 안 한 씬으로 Play하면 씬 이름이 다르게 올 수 있어, 씬 안의 대표 스크립트로 한 번 더 찾는다
            if (clip == null) clip = FindSceneMusic(GuessSceneByContent());
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[Sound] 씬 '{sceneName}' 배경음 = {(clip != null ? clip.name : "없음")}");
#endif
            SwitchMusic(clip);
        }

        AudioClip FindSceneMusic(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return null;
            foreach (var m in sceneMusic)
                if (m != null && m.scene == sceneName) return m.music;
            return null;
        }

        static string GuessSceneByContent()
        {
            if (FindAnyObjectByType<TitleScreen>() != null) return SceneFlow.Title;
            if (FindAnyObjectByType<LoadingScreen>() != null) return SceneFlow.Loading;
            if (FindAnyObjectByType<GameManager>() != null) return SceneFlow.Game;
            if (FindAnyObjectByType<LobbyHome>() != null) return SceneFlow.Lobby;
            return null;
        }

        void SwitchMusic(AudioClip clip)
        {
            if (_music.clip == clip && (_music.isPlaying || clip == null)) return;
            if (_musicSwitch != null) StopCoroutine(_musicSwitch);
            _musicSwitch = StartCoroutine(SwitchMusicRoutine(clip));
        }

        IEnumerator SwitchMusicRoutine(AudioClip clip)
        {
            if (_music.isPlaying && musicFadeSeconds > 0f)
                while (_musicFade > 0f)
                {
                    _musicFade = Mathf.MoveTowards(_musicFade, 0f, Time.unscaledDeltaTime / musicFadeSeconds);
                    yield return null;
                }
            _music.Stop();
            _music.clip = clip;
            if (clip == null) yield break;
            // 곡 데이터를 다 불러온 뒤에 튼다 (첫 화면에서 불러오기 전에 틀면 소리가 안 남)
            if (clip.loadState != AudioDataLoadState.Loaded)
            {
                clip.LoadAudioData();
                float wait = 0f;
                while (clip.loadState == AudioDataLoadState.Loading || clip.loadState == AudioDataLoadState.Unloaded)
                {
                    wait += Time.unscaledDeltaTime;
                    if (wait > 5f) break;
                    yield return null;
                }
                if (_music.clip != clip) yield break; // 그 사이 다른 곡으로 바뀜
            }
            _music.Play();
            while (_musicFade < 1f)
            {
                _musicFade = musicFadeSeconds > 0f ? Mathf.MoveTowards(_musicFade, 1f, Time.unscaledDeltaTime / musicFadeSeconds) : 1f;
                yield return null;
            }
            _musicSwitch = null;
        }

        void SetAmbience(bool on)
        {
            if (on && dimensionAmbience != null)
            {
                if (_ambience.clip != dimensionAmbience || !_ambience.isPlaying)
                {
                    _ambience.clip = dimensionAmbience;
                    _ambience.Play();
                }
            }
            else _ambience.Stop();
        }

        // ───── 효과음 ─────

        void PlayInternal(SfxEntry e, float pitch, float volume)
        {
            if (e == null || e.clip == null || volume <= 0f) return;
            float now = Time.unscaledTime;
            if (now - e.lastTime < e.minInterval) return;

            int sameCount = 0, free = -1, oldestSame = -1, weakest = -1;
            for (int i = 0; i < _voices.Length; i++)
            {
                var v = _voices[i];
                if (!v.isPlaying)
                {
                    if (free < 0) free = i;
                    continue;
                }
                var ve = _voiceEntry[i];
                if (ve == e)
                {
                    sameCount++;
                    if (oldestSame < 0 || v.time > _voices[oldestSame].time) oldestSame = i;
                }
                // 우선순위 숫자가 클수록 약하다
                if (ve != null && ve.priority >= e.priority && (weakest < 0 || ve.priority > _voiceEntry[weakest].priority))
                    weakest = i;
            }
            if (sameCount >= e.maxVoices)
                free = oldestSame; // 같은 소리가 꽉 찼으면 가장 오래된 것을 끊고 새로
            else if (free < 0)
                free = weakest;    // 빈 자리가 없으면 가장 약한 소리를 끊는다
            if (free < 0) return;

            e.lastTime = now;
            var s = _voices[free];
            _voiceEntry[free] = e;
            s.Stop();
            s.clip = e.clip;
            s.priority = e.priority;
            s.ignoreListenerPause = e.playWhilePaused;
            float jitter = e.pitchJitter > 0f ? UnityEngine.Random.Range(-e.pitchJitter, e.pitchJitter) : 0f;
            s.pitch = Mathf.Max(0.1f, pitch * (1f + jitter));
            s.volume = Mathf.Clamp01(SfxVol * e.volume * volume);
            s.Play();
        }

        IEnumerator RepeatRoutine(SfxEntry e, int count, float interval, float pitch, float volume)
        {
            for (int i = 0; i < count; i++)
            {
                e.lastTime = -99f;
                PlayInternal(e, pitch, volume);
                if (i < count - 1) yield return new WaitForSecondsRealtime(interval);
            }
        }

        // ───── 밖에서 부르는 곳 ─────

        public static void Play(string key, float pitch = 1f, float volume = 1f)
        {
            if (Instance == null || key == null) return;
            Instance._byKey.TryGetValue(key, out var e);
            Instance.PlayInternal(e, pitch, volume);
        }

        /// <summary>목록에 있는 클립이면 그 설정(음량 등)으로, 없으면 기본값으로 튼다 (캐릭터 공격 소리)</summary>
        public static void PlayClip(AudioClip clip, float pitch = 1f, float volume = 1f)
        {
            if (Instance == null || clip == null) return;
            if (!Instance._byClip.TryGetValue(clip, out var e))
            {
                e = new SfxEntry { key = clip.name, clip = clip, pitchJitter = 0.05f, maxVoices = 3, minInterval = 0.05f };
                Instance._byClip[clip] = e;
            }
            Instance.PlayInternal(e, pitch, volume);
        }

        /// <summary>같은 소리를 interval 간격으로 count번 (북 3타 등)</summary>
        public static void Repeat(string key, int count, float interval, float pitch = 1f, float volume = 1f)
        {
            if (Instance == null || key == null || !Instance._byKey.TryGetValue(key, out var e)) return;
            Instance.StartCoroutine(Instance.RepeatRoutine(e, count, interval, pitch, volume));
        }

        public static void PlayBossMusic()
        {
            if (Instance != null) Instance.SwitchMusic(Instance.bossMusic);
        }

        public static void PlaySceneMusic()
        {
            if (Instance != null) Instance.PlaySceneMusicInternal(SceneManager.GetActiveScene().name);
        }

        /// <summary>배경음을 작고 먹먹하게 (reason마다 따로 켜고 끈다)</summary>
        public static void SetMuffled(string reason, bool on)
        {
            if (Instance == null) return;
            if (on) Instance._muffle.Add(reason);
            else Instance._muffle.Remove(reason);
        }

        public static void SetDimension(bool on)
        {
            if (Instance == null) return;
            Instance.SetAmbience(on);
            SetMuffled("realm", on);
        }
    }

    /// <summary>짧게 부르기: Sound.Play(Sfx.Hit)</summary>
    public static class Sound
    {
        public static void Play(string key, float pitch = 1f, float volume = 1f) => SoundManager.Play(key, pitch, volume);
        public static void Repeat(string key, int count, float interval, float pitch = 1f, float volume = 1f) => SoundManager.Repeat(key, count, interval, pitch, volume);
    }

    /// <summary>효과음 이름 (SoundManager 목록의 key와 같다)</summary>
    public static class Sfx
    {
        public const string Hit = "SFX_HIT";
        public const string PlayerHit = "SFX_PL_Hit";
        public const string PlayerDown = "SFX_PL_Down";
        public const string Exorcise = "SFX_EN_Exorcise";
        public const string Absorb = "SFX_EN_Absorb";
        public const string Soul = "SFX_Soul";
        public const string Coin = "SFX_Coin";
        public const string Drum = "SFX_Drum";
        public const string Gong = "SFX_Gong";
        public const string Grudge = "SFX_Grudge";
        public const string BellRise = "SFX_Bell_Rise";
        public const string PaperFlip = "SFX_Paper_Flip";
        public const string PaperBurn = "SFX_Paper_Burn";
        public const string UiClick = "SFX_UI_Click";
        public const string UiHover = "SFX_UI_Hover";
        public const string GateOpen = "SFX_UI_Gate_Open";
        public const string BossLaugh = "SFX_BS_Laugh";
        public const string BossSeal = "SFX_BS_Seal";
        public const string BossWarn = "SFX_BS_Warn";
        public const string BossWhoosh = "SFX_BS_Whoosh";
        public const string BossImpact = "SFX_BS_Impact";
        public const string BossGrab = "SFX_BS_Grab";
        public const string BossWarp = "SFX_BS_Warp";
        public const string ThrowHanjuwon = "SFX_ATK_Throw_HANJUWON";

        /// <summary>반음 n개만큼 피치 (어린 억쇠 웃음 +5 등)</summary>
        public static float Semitones(float n) => Mathf.Pow(2f, n / 12f);
    }
}
