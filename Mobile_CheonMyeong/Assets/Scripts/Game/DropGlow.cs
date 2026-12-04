using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 떨어진 영혼·엽전 뒤의 은은한 빛 (Art/FX/DropGlow). 숨 쉬듯 밝아졌다 어두워지며 커졌다 작아진다.
    /// 진짜 2D 조명(Light2D)은 수가 많으면 폰이 무거워져서 빛 그림으로 대신한다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class DropGlow : MonoBehaviour
    {
        [Tooltip("빛 색 (알파는 아래 밝기로 덮어씀)")]
        [SerializeField] Color color = Color.white;
        [Tooltip("한 번 숨 쉬는 시간 (초)")]
        [SerializeField, Min(0.1f)] float pulseSeconds = 1.2f;
        [Tooltip("밝기 (가장 어두울 때 · 가장 밝을 때)")]
        [SerializeField] Vector2 alpha = new Vector2(0.35f, 0.7f);
        [Tooltip("크기 배율 (가장 작을 때 · 가장 클 때)")]
        [SerializeField] Vector2 scale = new Vector2(0.9f, 1.1f);

        SpriteRenderer _sr;
        float _phase;

        void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        void OnEnable()
        {
            // 여러 개가 한꺼번에 깜빡이지 않게 시작 위치를 섞는다
            _phase = Random.value;
            Apply();
        }

        void Update()
        {
            Apply();
        }

        public Color Color => color;

        /// <summary>빛 색을 바꾼다 (장비 등급 색)</summary>
        public void SetColor(Color c)
        {
            color = c;
            if (_sr != null) Apply();
        }

        void Apply()
        {
            float t = 0.5f - 0.5f * Mathf.Cos((Time.time / pulseSeconds + _phase) * Mathf.PI * 2f);
            Color c = color;
            c.a = Mathf.Lerp(alpha.x, alpha.y, t);
            _sr.color = c;
            float s = Mathf.Lerp(scale.x, scale.y, t);
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
