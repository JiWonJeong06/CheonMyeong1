using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 바닥의 엽전. 플레이어가 닿으면 줍는다 (자석 없음: PC처럼 직접 닿아야 함).
    /// 억쇠의 「금 나와라 뚝딱」 엽전은 주우면 현재 체력 %만큼 피해 + 보스전 동안 느려진다.
    /// </summary>
    public class Coin : MonoBehaviour
    {
        [SerializeField] SpriteRenderer spriteRenderer;
        [Tooltip("이 거리 안에 들어오면 줍는다 (유닛)")]
        [SerializeField, Min(0)] float pickupRadius = 0.6f;
        [Header("억쇠 「금 나와라 뚝딱」 엽전")]
        [Tooltip("보통 엽전 대비 크기")]
        [SerializeField, Min(0.1f)] float bossScale = 1.4f;
        [Tooltip("뒤 빛 색 (보라)")]
        [SerializeField] Color bossGlowColor = new Color(0.72f, 0.35f, 1f, 1f);

        DropGlow _glow;
        Color _normalGlow;
        Vector3 _baseScale;

        Vector2 _from;
        Vector2 _to;
        float _flight;
        float _flightTime;

        public int Value { get; private set; }
        /// <summary>주울 때 받는 피해 (현재 체력 비율)</summary>
        public float DamageRatio { get; private set; }
        /// <summary>주울 때 쌓이는 감속 비율</summary>
        public float Slow { get; private set; }

        public event Action<Coin> Collected;

        void Awake()
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
            _glow = GetComponentInChildren<DropGlow>(true);
            if (_glow != null) _normalGlow = _glow.Color;
        }

        /// <param name="from">날아오는 시작점 (바로 놓으려면 to와 같게)</param>
        /// <param name="boss">억쇠가 뿌린 엽전: 조금 크게 + 보라 빛</param>
        public void Spawn(Vector2 from, Vector2 to, float flightSeconds, int value, Sprite sprite, float damageRatio, float slow, bool boss = false)
        {
            if (_baseScale == Vector3.zero) Awake(); // 꺼진 채로 만들어져 Awake가 아직이면
            transform.localScale = boss ? _baseScale * bossScale : _baseScale;
            if (_glow != null) _glow.SetColor(boss ? bossGlowColor : _normalGlow);
            _from = from;
            _to = to;
            _flightTime = Mathf.Max(0f, flightSeconds);
            _flight = 0f;
            Value = value;
            DamageRatio = damageRatio;
            Slow = slow;
            if (sprite != null && spriteRenderer != null)
                spriteRenderer.sprite = sprite;
            transform.position = _flightTime > 0f ? from : to;
            gameObject.SetActive(true);
        }

        void Update()
        {
            if (_flight < _flightTime)
            {
                _flight += Time.deltaTime;
                float t = Mathf.Clamp01(_flight / _flightTime);
                Vector2 pos = Vector2.Lerp(_from, _to, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * 1.5f; // 포물선
                transform.position = pos;
                return;
            }

            Player p = Player.Instance;
            if (p == null || p.IsDead || p.HasConfine)
                return;
            float r = pickupRadius + p.Radius;
            if (((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude <= r * r)
                Collected?.Invoke(this);
        }
    }
}
