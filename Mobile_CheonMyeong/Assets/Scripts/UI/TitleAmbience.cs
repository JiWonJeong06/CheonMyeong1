using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 타이틀이 살아 있는 느낌 (2026-12-05). 그림은 멈춘 채(프레임 애니메이션 없음) 위치 · 크기만 살짝 움직인다.
    /// - 캐릭터: 숨 쉬듯 살짝 위아래 + 세로로 조금 늘었다 줄었다
    /// - 유령(그림 이름에 ghost): 둥둥 떠다니며 살짝 기울어짐
    /// - 억쇠(그림 이름에 Eoksoe): 느리게 크게 숨쉬기
    /// - 로고: 처음에 살짝 작게 → 제 크기로 나타난 뒤, 뒤에 푸른 빛이 천천히 밝아졌다 어두워짐
    /// - 혼불: 푸른 도트 조각이 아래에서 천천히 떠오르며 사라짐 / 별: 위쪽에서 작은 점이 반짝
    /// 처음 자리 · 크기(좌우 반전 포함)를 기억해 두고 그 위에 더한다. ScreenRoot에 붙인다.
    /// </summary>
    public class TitleAmbience : MonoBehaviour
    {
        [Header("대상")]
        [Tooltip("캐릭터 · 유령 · 억쇠 그림이 들어 있는 부모 (CharacterLineup)")]
        [SerializeField] RectTransform lineupRoot;
        [SerializeField] RectTransform logo;
        [Tooltip("혼불 · 별을 그릴 곳 (비우면 이 오브젝트). 캐릭터 뒤에 그리려면 배경 바로 다음 순서")]
        [SerializeField] RectTransform particleLayer;

        [Header("캐릭터 숨쉬기")]
        [SerializeField, Min(0.1f)] float heroBreathSeconds = 2.6f;
        [Tooltip("위아래 (UI 픽셀)")]
        [SerializeField] float heroBob = 1.5f;
        [Tooltip("세로로 늘어나는 비율")]
        [SerializeField] float heroStretch = 0.015f;

        [Header("유령 둥둥")]
        [SerializeField, Min(0.1f)] float ghostSeconds = 3.4f;
        [SerializeField] float ghostBob = 7f;
        [SerializeField] float ghostSway = 3f;
        [Tooltip("기울어지는 각도")]
        [SerializeField] float ghostTilt = 3f;

        [Header("억쇠 숨쉬기")]
        [SerializeField, Min(0.1f)] float bossBreathSeconds = 4f;
        [SerializeField] float bossScale = 0.02f;
        [SerializeField] float bossBob = 2f;

        [Header("로고")]
        [SerializeField, Min(0.01f)] float logoIntroSeconds = 0.9f;
        [SerializeField] float logoIntroFrom = 0.85f;
        [SerializeField] Color logoGlowColor = new Color(0.45f, 0.75f, 1f, 1f);
        [SerializeField, Range(0, 1)] float logoGlowMax = 0.35f;
        [SerializeField, Min(0.1f)] float logoGlowSeconds = 3f;
        [SerializeField] float logoGlowScale = 1.05f;

        [Header("혼불 (떠오르는 푸른 조각)")]
        [SerializeField, Min(0)] int emberCount = 18;
        [SerializeField] Color emberColor = new Color(0.55f, 0.85f, 1f, 1f);
        [Tooltip("크기 (UI 픽셀, 정수 배가 도트답다)")]
        [SerializeField] Vector2 emberSize = new Vector2(2f, 4f);
        [SerializeField] Vector2 emberSpeed = new Vector2(10f, 22f);
        [SerializeField] Vector2 emberLife = new Vector2(4f, 8f);

        [Header("별 반짝임")]
        [SerializeField, Min(0)] int starCount = 14;
        [SerializeField] Color starColor = new Color(1f, 0.97f, 0.85f, 1f);
        [Tooltip("화면 위쪽 몇 %에만 (0.4 = 위 40%)")]
        [SerializeField, Range(0.05f, 1f)] float starArea = 0.4f;

        class Item
        {
            public RectTransform rt;
            public Vector2 pos;
            public Vector3 scale;
            public Quaternion rot;
            public int kind; // 0 캐릭터 · 1 유령 · 2 억쇠
            public float phase, speed;
        }

        class Particle
        {
            public RectTransform rt;
            public Image img;
            public float age, life, speed, drift, phase, size;
            public bool star;
        }

        readonly List<Item> _items = new List<Item>();
        readonly List<Particle> _particles = new List<Particle>();
        Vector3 _logoScale;
        RectTransform _glow;
        Image _glowImg;
        float _time;
        static Sprite _dot;

        void Start()
        {
            if (lineupRoot != null)
                foreach (RectTransform c in lineupRoot)
                {
                    var img = c.GetComponent<Image>();
                    string n = img != null && img.sprite != null ? img.sprite.name.ToLowerInvariant() : "";
                    int kind = n.Contains("ghost") ? 1 : n.Contains("eoksoe") ? 2 : 0;
                    _items.Add(new Item
                    {
                        rt = c, pos = c.anchoredPosition, scale = c.localScale, rot = c.localRotation, kind = kind,
                        phase = Random.value * Mathf.PI * 2f, speed = Random.Range(0.85f, 1.15f),
                    });
                }

            if (logo != null)
            {
                _logoScale = logo.localScale;
                var src = logo.GetComponent<Image>();
                if (src != null && src.sprite != null)
                {
                    // 로고 뒤 빛: 같은 그림을 푸르게 · 조금 크게 · 투명하게
                    var go = new GameObject("LogoGlow", typeof(RectTransform), typeof(Image));
                    _glow = (RectTransform)go.transform;
                    _glow.SetParent(logo.parent, false);
                    _glow.SetSiblingIndex(logo.GetSiblingIndex());
                    _glow.anchorMin = logo.anchorMin; _glow.anchorMax = logo.anchorMax; _glow.pivot = logo.pivot;
                    _glow.anchoredPosition = logo.anchoredPosition; _glow.sizeDelta = logo.sizeDelta;
                    _glowImg = go.GetComponent<Image>();
                    _glowImg.sprite = src.sprite;
                    _glowImg.preserveAspect = src.preserveAspect;
                    _glowImg.raycastTarget = false;
                    _glowImg.color = new Color(logoGlowColor.r, logoGlowColor.g, logoGlowColor.b, 0f);
                }
                logo.localScale = _logoScale * logoIntroFrom;
            }

            var layer = particleLayer != null ? particleLayer : (RectTransform)transform;
            for (int i = 0; i < emberCount; i++) _particles.Add(NewParticle(layer, false));
            for (int i = 0; i < starCount; i++) _particles.Add(NewParticle(layer, true));
            foreach (var p in _particles) Respawn(p, layer, true);
        }

        static Sprite Dot()
        {
            if (_dot == null)
            {
                var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                _dot = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            }
            return _dot;
        }

        Particle NewParticle(RectTransform layer, bool star)
        {
            var go = new GameObject(star ? "Star" : "Ember", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(layer, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>();
            img.sprite = Dot();
            img.raycastTarget = false;
            return new Particle { rt = rt, img = img, star = star };
        }

        void Respawn(Particle p, RectTransform layer, bool first)
        {
            Rect r = layer.rect;
            p.phase = Random.value * Mathf.PI * 2f;
            if (p.star)
            {
                p.size = Random.value < 0.25f ? 2f : 1f;
                p.life = Random.Range(2f, 4.5f);
                p.rt.anchoredPosition = new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMax - r.height * starArea, r.yMax));
            }
            else
            {
                p.size = Mathf.Round(Random.Range(emberSize.x, emberSize.y));
                p.life = Random.Range(emberLife.x, emberLife.y);
                p.speed = Random.Range(emberSpeed.x, emberSpeed.y);
                p.drift = Random.Range(4f, 10f);
                p.rt.anchoredPosition = new Vector2(Random.Range(r.xMin, r.xMax), r.yMin + Random.Range(0f, r.height * 0.35f));
            }
            p.age = first ? Random.Range(0f, p.life) : 0f;
            p.rt.sizeDelta = new Vector2(p.size, p.size);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _time += dt;
            float t = _time;

            foreach (var it in _items)
            {
                if (it.rt == null) continue;
                switch (it.kind)
                {
                    case 1: // 유령
                    {
                        float a = (t * it.speed / ghostSeconds) * Mathf.PI * 2f + it.phase;
                        it.rt.anchoredPosition = it.pos + new Vector2(Mathf.Sin(a * 0.5f) * ghostSway, Mathf.Sin(a) * ghostBob);
                        it.rt.localRotation = it.rot * Quaternion.Euler(0f, 0f, Mathf.Sin(a * 0.5f + 1f) * ghostTilt);
                        break;
                    }
                    case 2: // 억쇠
                    {
                        float s = Mathf.Sin((t / bossBreathSeconds) * Mathf.PI * 2f + it.phase);
                        it.rt.localScale = new Vector3(it.scale.x * (1f + s * bossScale), it.scale.y * (1f + s * bossScale), it.scale.z);
                        it.rt.anchoredPosition = it.pos + new Vector2(0f, s * bossBob);
                        break;
                    }
                    default: // 캐릭터
                    {
                        float s = Mathf.Sin((t * it.speed / heroBreathSeconds) * Mathf.PI * 2f + it.phase);
                        it.rt.localScale = new Vector3(it.scale.x, it.scale.y * (1f + s * heroStretch), it.scale.z);
                        it.rt.anchoredPosition = it.pos + new Vector2(0f, s * heroBob);
                        break;
                    }
                }
            }

            if (logo != null)
            {
                float k = Mathf.Clamp01(t / logoIntroSeconds);
                float ease = 1f - (1f - k) * (1f - k) * (1f - k); // 빠르게 커졌다가 부드럽게 멈춤
                logo.localScale = _logoScale * Mathf.LerpUnclamped(logoIntroFrom, 1f, ease);
                if (_glow != null)
                {
                    float g = k < 1f ? 0f : (0.5f - 0.5f * Mathf.Cos(((t - logoIntroSeconds) / logoGlowSeconds) * Mathf.PI * 2f));
                    _glowImg.color = new Color(logoGlowColor.r, logoGlowColor.g, logoGlowColor.b, g * logoGlowMax);
                    _glow.localScale = logo.localScale * logoGlowScale;
                }
            }

            var layer = particleLayer != null ? particleLayer : (RectTransform)transform;
            foreach (var p in _particles)
            {
                p.age += dt;
                if (p.age >= p.life) { Respawn(p, layer, false); continue; }
                float u = p.age / p.life;
                float fade = Mathf.Sin(u * Mathf.PI); // 나타났다 사라짐
                if (p.star)
                {
                    p.img.color = new Color(starColor.r, starColor.g, starColor.b, fade * fade);
                }
                else
                {
                    var pos = p.rt.anchoredPosition;
                    pos.y += p.speed * dt;
                    pos.x += Mathf.Sin(t * 1.3f + p.phase) * p.drift * dt;
                    p.rt.anchoredPosition = pos;
                    p.img.color = new Color(emberColor.r, emberColor.g, emberColor.b, fade * 0.8f);
                }
            }
        }
    }
}
