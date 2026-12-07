using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 원귀가 떨군 영혼(경험치). 플레이어가 줍는 거리 안에 들어오면 끌려와 먹힌다.
    /// </summary>
    public class Soul : MonoBehaviour
    {
        [Tooltip("끌려오는 속도 (유닛/초)")]
        [SerializeField, Min(0)] float pullSpeed = 8f;
        [Tooltip("이 거리까지 오면 먹힌다 (유닛)")]
        [SerializeField, Min(0)] float collectDistance = 0.25f;

        [Header("중형 원귀 영혼 (2026-12-05: 빨간 그림 + 빨간 빛)")]
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Sprite eliteSprite;
        [SerializeField] Color eliteGlowColor = new Color(1f, 0.3f, 0.3f, 1f);

        bool _pulled;
        bool _forced;
        Sprite _normalSprite;
        Color _normalGlow;
        DropGlow _glow;
        bool _init;

        void Init()
        {
            if (_init) return;
            _init = true;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null) _normalSprite = spriteRenderer.sprite;
            _glow = GetComponentInChildren<DropGlow>(true);
            if (_glow != null) _normalGlow = _glow.Color;
        }

        public int Exp { get; private set; }

        /// <summary>먹혔을 때 (경험치 더하기·풀에 돌려넣기)</summary>
        public event Action<Soul> Collected;

        public void Spawn(Vector2 position, int exp, bool elite = false)
        {
            Init();
            if (spriteRenderer != null) spriteRenderer.sprite = elite && eliteSprite != null ? eliteSprite : _normalSprite;
            if (_glow != null) _glow.SetColor(elite ? eliteGlowColor : _normalGlow);
            transform.position = position;
            Exp = exp;
            _pulled = false;
            _forced = false;
            gameObject.SetActive(true);
        }

        /// <summary>웨이브 끝 (징): 거리와 상관없이 끌어온다.</summary>
        public void ForcePull()
        {
            _forced = true;
        }

        void Update()
        {
            Player p = Player.Instance;
            if (p == null || p.IsDead)
                return;

            Vector2 pos = transform.position;
            Vector2 target = p.transform.position;
            float dist = Vector2.Distance(pos, target);

            if (!_pulled && (_forced || dist <= p.PickupRadius))
                _pulled = true;

            if (!_pulled)
                return;

            float speed = _forced ? pullSpeed * 2f : pullSpeed;
            transform.position = Vector2.MoveTowards(pos, target, speed * Time.deltaTime);
            if (Vector2.Distance(transform.position, target) <= collectDistance)
                Collected?.Invoke(this);
        }
    }
}
