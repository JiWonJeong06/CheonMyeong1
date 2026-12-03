using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 타격감: 맞은 원귀·보스 하얗게 번쩍임, 데미지 숫자, 일반 원귀 살짝 밀림,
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
        [SerializeField] Color critNumberColor = new Color(1f, 0.8f, 0.25f, 1f);
        [Tooltip("맞은 자리에서 얼마나 위에 나오는지 (유닛)")]
        [SerializeField] float numberHeight = 0.9f;
        [Tooltip("떠오르는 거리 (유닛)")]
        [SerializeField] float numberRise = 0.6f;
        [SerializeField, Min(0.05f)] float numberSeconds = 0.6f;
        [SerializeField] int numberSortingOrder = 200;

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

        readonly Stack<TextMeshPro> _pool = new Stack<TextMeshPro>();
        float _lastStop = -10f;

        public float FlashSeconds => flashSeconds;
        public Material FlashMaterial => flashMaterial;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>플레이어 공격이 맞았을 때 (PlayerAttack.ApplyHit)</summary>
        public static void OnPlayerHit(Hittable h, Vector2 from, float damage, bool crit)
        {
            var f = Instance;
            if (f == null || h == null) return;
            f.ShowNumber(h.transform.position, damage, crit);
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

        void ShowNumber(Vector2 at, float damage, bool crit)
        {
            if (font == null) return;
            TextMeshPro t = null;
            while (_pool.Count > 0 && t == null) t = _pool.Pop();
            if (t == null)
            {
                var go = new GameObject("DamageNumber");
                go.transform.SetParent(transform, false);
                t = go.AddComponent<TextMeshPro>();
                t.font = font;
                t.alignment = TextAlignmentOptions.Center;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.rectTransform.sizeDelta = new Vector2(3f, 1f);
                t.sortingOrder = numberSortingOrder;
            }
            t.gameObject.SetActive(true);
            t.text = Mathf.Max(1, Mathf.RoundToInt(damage)).ToString();
            t.fontSize = crit ? critNumberSize : numberSize;
            t.color = crit ? critNumberColor : numberColor;
            Vector3 p = new Vector3(at.x + Random.Range(-0.15f, 0.15f), at.y + numberHeight, 0f);
            t.transform.position = p;
            StartCoroutine(NumberRoutine(t, p));
        }

        IEnumerator NumberRoutine(TextMeshPro t, Vector3 start)
        {
            Color c = t.color;
            for (float e = 0f; e < numberSeconds; e += Time.deltaTime)
            {
                float k = e / numberSeconds;
                t.transform.position = start + Vector3.up * (numberRise * (1f - (1f - k) * (1f - k)));
                c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                t.color = c;
                yield return null;
            }
            t.gameObject.SetActive(false);
            _pool.Push(t);
        }
    }
}
