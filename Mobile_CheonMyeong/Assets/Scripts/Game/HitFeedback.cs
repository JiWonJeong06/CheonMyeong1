using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 타격감: 맞은 원귀·보스 하얗게 번쩍임, 데미지 숫자(굵게 + 검은 외곽선, 치명타는 크고 주황빛 노랑 + '!' + 튀어 오름),
    /// 푸른 영기 조각 파티클(치명타는 금색 조각 더 많이), 일반 원귀 살짝 밀림,
    /// 치명타 때 아주 짧은 멈춤(히트스톱) + 화면 흔들림, 보스를 때릴 때 약한 흔들림.
    /// Game 씬 GameManager 오브젝트에 붙어 있고 값은 Inspector에서 고친다.
    /// </summary>
    public class HitFeedback : MonoBehaviour
    {
        public static HitFeedback Instance { get; private set; }

        [Header("번쩍임")]
        [Tooltip("Materials/HitFlash (CheonMyeong/Sprite-Lit-HitFlash)")]
        [SerializeField] Material flashMaterial;
        [SerializeField, Min(0.01f)] float flashSeconds = 0.07f;

        [Header("데미지 숫자")]
        [SerializeField] TMP_FontAsset font;
        [SerializeField, Min(0.1f)] float numberSize = 3.5f;
        [SerializeField, Min(0.1f)] float critNumberSize = 5f;
        [SerializeField] Color numberColor = Color.white;
        [SerializeField] Color critNumberColor = new Color(1f, 0.72f, 0.1f, 1f);
        [Tooltip("숫자 외곽선 (0 = 없음)")]
        [SerializeField, Range(0f, 0.5f)] float numberOutline = 0.25f;
        [SerializeField] Color numberOutlineColor = Color.black;
        [Tooltip("나올 때 이 배율에서 1로 줄어든다 (일반 / 치명타)")]
        [SerializeField, Min(1f)] float numberPop = 1.25f;
        [SerializeField, Min(1f)] float critNumberPop = 1.7f;
        [SerializeField, Min(0.01f)] float popSeconds = 0.12f;
        [Tooltip("맞은 자리에서 얼마나 위에 나오는지 (유닛)")]
        [SerializeField] float numberHeight = 0.9f;
        [Tooltip("떠오르는 거리 (유닛)")]
        [SerializeField] float numberRise = 0.6f;
        [SerializeField, Min(0.05f)] float numberSeconds = 0.6f;
        [SerializeField] int numberSortingOrder = 200;

        [Header("파티클 (영기 조각, Art/FX/HitSpark-Sheet)")]
        [Tooltip("URP Sprite-Unlit-Default (어두운 달빛에도 밝게 보이게)")]
        [SerializeField] Material sparkMaterial;
        [Tooltip("혼불 조각: 날아가며 차례로 바뀜 (큰 방울 → 중간 → 점)")]
        [SerializeField] Sprite[] wispFrames;
        [Tooltip("반짝 별 조각: 날아가며 차례로 바뀜")]
        [SerializeField] Sprite[] starFrames;
        [Tooltip("맞는 순간 터지는 고리 (커지며 사라짐)")]
        [SerializeField] Sprite[] ringFrames;
        [SerializeField, Min(0)] int sparkCount = 8;
        [SerializeField, Min(0)] int critSparkCount = 14;
        [Tooltip("별 조각 비율 (나머지는 혼불)")]
        [SerializeField, Range(0f, 1f)] float starRatio = 0.3f;
        [SerializeField, Range(0f, 1f)] float critStarRatio = 0.5f;
        [Tooltip("도트 1칸을 몇 배로 그릴지 (정수면 맵 도트와 크기가 맞음)")]
        [SerializeField, Min(1)] int sparkPixelScale = 2;
        [SerializeField, Min(1)] int ringPixelScale = 2;
        [SerializeField, Min(1)] int critRingPixelScale = 3;
        [Header("파티클 색 (처음 → 가운데 → 끝)")]
        [SerializeField] Color sparkColorStart = Color.white;
        [SerializeField] Color sparkColorMid = new Color(0.55f, 0.85f, 1f, 1f);
        [SerializeField] Color sparkColorEnd = new Color(0.2f, 0.35f, 0.85f, 1f);
        [SerializeField] Color critColorStart = Color.white;
        [SerializeField] Color critColorMid = new Color(1f, 0.85f, 0.3f, 1f);
        [SerializeField] Color critColorEnd = new Color(0.95f, 0.4f, 0.1f, 1f);
        [SerializeField] Color ringColor = new Color(0.8f, 0.93f, 1f, 1f);
        [SerializeField] Color critRingColor = new Color(1f, 0.9f, 0.5f, 1f);
        [Header("파티클 움직임")]
        [Tooltip("튀는 속도 (유닛/초, 최소·최대)")]
        [SerializeField] Vector2 sparkSpeed = new Vector2(3f, 6f);
        [Tooltip("맞은 반대쪽으로 퍼지는 각도 (도, 360 = 사방)")]
        [SerializeField, Range(0f, 360f)] float sparkSpread = 140f;
        [Tooltip("조각이 사라지는 시간 (초, 최소·최대)")]
        [SerializeField] Vector2 sparkSeconds = new Vector2(0.35f, 0.55f);
        [SerializeField, Min(0.02f)] float ringSeconds = 0.16f;
        [Tooltip("조각이 멈추는 빠르기 (클수록 빨리 멈춤)")]
        [SerializeField, Min(0f)] float sparkDrag = 4f;
        [Tooltip("영기처럼 위로 떠오르는 속도 (유닛/초)")]
        [SerializeField] float sparkRise = 0.8f;
        [Tooltip("맞은 자리(발밑)에서 조각이 나오는 높이")]
        [SerializeField] float sparkHeight = 0.5f;

        [Header("밀림")]
        [Tooltip("일반 원귀가 맞을 때마다 밀리는 거리 (유닛, 캐릭터 밀어내기와 따로)")]
        [SerializeField, Min(0)] float smallPush = 0.1f;

        [Header("멈춤·흔들림")]
        [Tooltip("치명타 때 멈추는 시간 (실제 초)")]
        [SerializeField, Min(0)] float critHitStop = 0.04f;
        [Tooltip("멈춤 사이 최소 간격 (실제 초)")]
        [SerializeField, Min(0)] float hitStopCooldown = 0.25f;
        [SerializeField, Min(0)] float critShake = 0.08f;
        [SerializeField, Min(0)] float bossShake = 0.04f;
        [SerializeField, Min(0.01f)] float shakeSeconds = 0.12f;

        [Header("내 캐릭터 피격 (2026-12-05)")]
        [Tooltip("내가 맞았을 때 하얗게 번쩍이는 시간 (실제 초)")]
        [SerializeField, Min(0.01f)] float playerFlashSeconds = 0.12f;
        [SerializeField, Min(0)] int playerSparkCount = 12;
        [Tooltip("내 피격 조각 색 (처음 → 가운데 → 끝): 하얀 피격 (2026-12-05 빨강 → 하양)")]
        [SerializeField] Color playerColorStart = Color.white;
        [SerializeField] Color playerColorMid = new Color(0.95f, 0.95f, 0.95f, 1f);
        [SerializeField] Color playerColorEnd = new Color(0.75f, 0.75f, 0.78f, 1f);
        [SerializeField] Color playerRingColor = Color.white;
        [SerializeField, Min(1)] int playerRingPixelScale = 3;
        [SerializeField, Min(0)] float playerShake = 0.07f;
        [Tooltip("독 피해 때 조각 수 (독은 자주 들어와서 작게, 0 = 번쩍임만)")]
        [SerializeField, Min(0)] int poisonSparkCount = 0;

        [Header("적중 소리")]
        [Tooltip("원귀(일반 · 중형)를 때릴 때 소리")]
        [SerializeField] bool enemyHitSound = false;
        [Tooltip("보스를 때릴 때 소리")]
        [SerializeField] bool bossHitSound = true;

        readonly Stack<TextMeshPro> _pool = new Stack<TextMeshPro>();
        readonly Stack<SpriteRenderer> _sparkPool = new Stack<SpriteRenderer>();
        float _lastStop = -10f;

        public float FlashSeconds => flashSeconds;
        public Material FlashMaterial => flashMaterial;
        public float PlayerFlashSeconds => playerFlashSeconds;

        /// <summary>내 캐릭터가 맞았을 때: 붉은 조각 + 고리 + 약한 화면 흔들림 (번쩍임은 Player가 직접)</summary>
        public static void OnPlayerHurt(Vector2 at, bool poison)
        {
            var f = Instance;
            if (f == null) return;
            if (poison)
            {
                if (f.poisonSparkCount > 0)
                    f.Sparks(at, Vector2.zero, f.poisonSparkCount, 0f, f.playerColorStart, f.playerColorMid, f.playerColorEnd, 360f);
                return;
            }
            f.Ring(at, f.playerRingPixelScale, f.playerRingColor);
            f.Sparks(at, Vector2.zero, f.playerSparkCount, f.starRatio, f.playerColorStart, f.playerColorMid, f.playerColorEnd, 360f);
            if (f.playerShake > 0f) CameraFollow.Shake(f.playerShake, f.shakeSeconds);
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>플레이어 공격이 맞았을 때 (PlayerAttack.ApplyHit)</summary>
        public static void OnPlayerHit(Hittable h, Vector2 from, float damage, bool crit)
        {
            var f = Instance;
            if (f == null || h == null) return;
            // 적중 소리: 치명타는 높게, 보스는 낮게. 원귀(일반 · 중형)는 끔 (2026-12-05 사용자 결정, Inspector에서 켤 수 있음)
            bool boss = h is Boss;
            if (boss ? f.bossHitSound : f.enemyHitSound)
                Sound.Play(Sfx.Hit, crit ? Sfx.Semitones(4f) : boss ? Sfx.Semitones(-5f) : 1f, crit ? 1f : 0.8f);
            f.ShowNumber(h.transform.position, damage, crit);
            f.Sparks(h.transform.position, (Vector2)h.transform.position - from, crit);
            if (f.smallPush > 0f && h is Enemy e && h.TargetPriority == 0 && !e.IsDying)
                e.Knockback(from, f.smallPush);
            if (crit)
            {
                f.HitStop(f.critHitStop);
                CameraFollow.Shake(f.critShake, f.shakeSeconds);
            }
            else if (h is Boss)
            {
                CameraFollow.Shake(f.bossShake, f.shakeSeconds);
            }
        }

        void HitStop(float seconds)
        {
            if (seconds <= 0f || Time.unscaledTime - _lastStop < hitStopCooldown) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.IsPaused || Time.timeScale != 1f) return;
            _lastStop = Time.unscaledTime;
            StartCoroutine(HitStopRoutine(seconds));
        }

        IEnumerator HitStopRoutine(float seconds)
        {
            const float slow = 0.02f;
            Time.timeScale = slow;
            yield return new WaitForSecondsRealtime(seconds);
            // 그 사이 일시정지·레벨업이 시간을 바꿨으면 건드리지 않는다
            if (Mathf.Approximately(Time.timeScale, slow)) Time.timeScale = 1f;
        }

        /// <summary>머리 위에 글자를 잠깐 띄운다 (회복 등)</summary>
        public static void ShowText(Vector2 at, string text, Color color)
        {
            var f = Instance;
            if (f == null || f.font == null) return;
            var t = f.TakeNumber();
            t.text = text;
            t.fontSize = f.numberSize;
            t.color = color;
            Vector3 p = new Vector3(at.x, at.y + f.numberHeight, 0f);
            t.transform.position = p;
            f.StartCoroutine(f.NumberRoutine(t, p, f.numberPop, 1f));
        }

        void ShowNumber(Vector2 at, float damage, bool crit)
        {
            if (font == null) return;
            TextMeshPro t = TakeNumber();
            int n = Mathf.Max(1, Mathf.RoundToInt(damage));
            t.text = crit ? n + "!" : n.ToString();
            t.fontSize = crit ? critNumberSize : numberSize;
            t.color = crit ? critNumberColor : numberColor;
            Vector3 p = new Vector3(at.x + Random.Range(-0.15f, 0.15f), at.y + numberHeight, 0f);
            t.transform.position = p;
            StartCoroutine(NumberRoutine(t, p, crit ? critNumberPop : numberPop, crit ? 1.4f : 1f));
        }

        TextMeshPro TakeNumber()
        {
            TextMeshPro t = null;
            while (_pool.Count > 0 && t == null) t = _pool.Pop();
            if (t == null)
            {
                var go = new GameObject("DamageNumber");
                go.transform.SetParent(transform, false);
                t = go.AddComponent<TextMeshPro>();
                t.font = font;
                t.alignment = TextAlignmentOptions.Center;
                t.fontStyle = FontStyles.Bold;
                if (numberOutline > 0f)
                {
                    t.outlineWidth = numberOutline;
                    t.outlineColor = numberOutlineColor;
                }
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.rectTransform.sizeDelta = new Vector2(3f, 1f);
                t.sortingOrder = numberSortingOrder;
            }
            t.gameObject.SetActive(true);
            return t;
        }

        IEnumerator NumberRoutine(TextMeshPro t, Vector3 start, float pop, float rise)
        {
            Color c = t.color;
            for (float e = 0f; e < numberSeconds; e += Time.deltaTime)
            {
                float k = e / numberSeconds;
                float pk = Mathf.Clamp01(e / popSeconds);
                t.transform.localScale = Vector3.one * Mathf.Lerp(pop, 1f, pk * pk);
                t.transform.position = start + Vector3.up * (numberRise * rise * (1f - (1f - k) * (1f - k)));
                c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                t.color = c;
                yield return null;
            }
            t.transform.localScale = Vector3.one;
            t.gameObject.SetActive(false);
            _pool.Push(t);
        }

        // ───── 영기 조각 ─────

        SpriteRenderer TakeSpark()
        {
            SpriteRenderer r = null;
            while (_sparkPool.Count > 0 && r == null) r = _sparkPool.Pop();
            if (r == null)
            {
                var go = new GameObject("Spark");
                go.transform.SetParent(transform, false);
                r = go.AddComponent<SpriteRenderer>();
                if (sparkMaterial != null) r.sharedMaterial = sparkMaterial;
            }
            r.sortingOrder = numberSortingOrder - 1;
            r.gameObject.SetActive(true);
            return r;
        }

        void Sparks(Vector2 at, Vector2 dir, bool crit)
        {
            Ring(at, crit ? critRingPixelScale : ringPixelScale, crit ? critRingColor : ringColor);
            Sparks(at, dir, crit ? critSparkCount : sparkCount, crit ? critStarRatio : starRatio,
                   crit ? critColorStart : sparkColorStart, crit ? critColorMid : sparkColorMid, crit ? critColorEnd : sparkColorEnd,
                   sparkSpread, crit ? 1.2f : 1f);
        }

        // 맞는 순간 고리
        void Ring(Vector2 at, int scale, Color color)
        {
            if (ringFrames == null || ringFrames.Length == 0) return;
            var ring = TakeSpark();
            ring.sortingOrder = numberSortingOrder - 2;
            StartCoroutine(RingRoutine(ring, at + Vector2.up * sparkHeight, scale, color));
        }

        void Sparks(Vector2 at, Vector2 dir, int count, float ratio, Color c0, Color c1, Color c2, float spread, float speedMul = 1f)
        {
            Vector2 origin = at + Vector2.up * sparkHeight;
            if (count <= 0 || ((wispFrames == null || wispFrames.Length == 0) && (starFrames == null || starFrames.Length == 0))) return;
            float baseAngle = dir.sqrMagnitude > 0.0001f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                bool star = starFrames != null && starFrames.Length > 0 && (wispFrames == null || wispFrames.Length == 0 || Random.value < ratio);
                var frames = star ? starFrames : wispFrames;
                var r = TakeSpark();
                float a = (baseAngle + Random.Range(-0.5f, 0.5f) * spread) * Mathf.Deg2Rad;
                Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(sparkSpeed.x, sparkSpeed.y) * speedMul;
                float life = Random.Range(sparkSeconds.x, sparkSeconds.y);
                // 처음부터 작은 조각으로 시작하는 것도 섞어 크기가 고르지 않게
                int startFrame = Random.value < 0.35f ? 1 : 0;
                StartCoroutine(SparkRoutine(r, frames, startFrame, origin, v, life, c0, c1, c2));
            }
        }

        IEnumerator SparkRoutine(SpriteRenderer r, Sprite[] frames, int startFrame, Vector2 p, Vector2 v, float life, Color c0, Color c1, Color c2)
        {
            var tr = r.transform;
            tr.localScale = new Vector3(sparkPixelScale, sparkPixelScale, 1f);
            int n = frames.Length;
            startFrame = Mathf.Min(startFrame, n - 1);
            for (float e = 0f; e < life; e += Time.deltaTime)
            {
                float k = e / life;
                p += (v + Vector2.up * sparkRise) * Time.deltaTime;
                v *= Mathf.Max(0f, 1f - sparkDrag * Time.deltaTime);
                tr.position = new Vector3(p.x, p.y, 0f);
                // 날아가며 작은 그림으로 차례로 바뀜 (도트 크기 그대로)
                int f = Mathf.Min(n - 1, startFrame + Mathf.FloorToInt(k * (n - startFrame)));
                r.sprite = frames[f];
                Color c = k < 0.3f ? Color.Lerp(c0, c1, k / 0.3f) : Color.Lerp(c1, c2, (k - 0.3f) / 0.7f);
                c.a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
                r.color = c;
                yield return null;
            }
            r.gameObject.SetActive(false);
            _sparkPool.Push(r);
        }

        IEnumerator RingRoutine(SpriteRenderer r, Vector2 p, int scale, Color c)
        {
            var tr = r.transform;
            tr.position = new Vector3(p.x, p.y, 0f);
            tr.localScale = new Vector3(scale, scale, 1f);
            r.color = c;
            int n = ringFrames.Length;
            for (float e = 0f; e < ringSeconds; e += Time.deltaTime)
            {
                r.sprite = ringFrames[Mathf.Min(n - 1, Mathf.FloorToInt(e / ringSeconds * n))];
                yield return null;
            }
            r.gameObject.SetActive(false);
            _sparkPool.Push(r);
        }
    }
}
