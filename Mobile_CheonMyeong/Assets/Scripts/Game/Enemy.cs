using System;
using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 원귀: 플레이어를 쫓아가고, 닿으면 피해를 준다. 죽으면 영혼을 떨군다.
    /// WaveManager가 풀(pool)에서 꺼내고 다시 넣는다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> Active = new List<Enemy>();

        [SerializeField] EnemyStats stats;
        [SerializeField] Animator animator;
        [SerializeField] SpriteRenderer spriteRenderer;
        [Tooltip("원본 그림이 왼쪽을 보고 있으면 켠다")]
        [SerializeField] bool artFacesLeft = true;
        [Header("맞았을 때 깜빡임")]
        [SerializeField] Color hitFlashColor = new Color(1f, 0.45f, 0.45f, 1f);
        [SerializeField, Min(0)] int hitFlashBlinkCount = 2;
        [SerializeField, Min(0.01f)] float hitFlashBlinkInterval = 0.08f;

        static readonly int DieHash = Animator.StringToHash("Die");

        Rigidbody2D _rb;
        CircleCollider2D _col;
        float _health;
        float _damageMultiplier = 1f;
        float _contactTimer;
        float _deathTimer;
        float _flashTimer;
        Color _baseColor = Color.white;

        public EnemyStats Stats => stats;
        public bool IsDying { get; private set; }
        public float Radius => _col.radius * Mathf.Abs(transform.lossyScale.x);
        public Enemy SourcePrefab { get; set; }

        /// <summary>죽는 연출이 끝났을 때 (영혼 떨구기·풀에 돌려넣기)</summary>
        public event Action<Enemy> Died;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<CircleCollider2D>();
            if (spriteRenderer != null)
                _baseColor = spriteRenderer.color;
        }

        void OnEnable()
        {
            Active.Add(this);
        }

        void OnDisable()
        {
            Active.Remove(this);
        }

        public void Spawn(Vector2 position, float healthMultiplier, float damageMultiplier)
        {
            transform.position = position;
            _rb.position = position;
            _health = stats.maxHealth * healthMultiplier;
            _damageMultiplier = damageMultiplier;
            _contactTimer = 0f;
            _flashTimer = 0f;
            IsDying = false;
            _col.enabled = true;
            _rb.simulated = true;
            if (spriteRenderer != null)
                spriteRenderer.color = _baseColor;
            gameObject.SetActive(true);
            if (animator != null)
            {
                animator.Rebind();
                animator.Update(0f);
            }
        }

        void Update()
        {
            if (IsDying)
            {
                _deathTimer -= Time.deltaTime;
                if (_deathTimer <= 0f)
                    Died?.Invoke(this);
                return;
            }

            UpdateFlash();

            Player p = Player.Instance;
            if (p == null || p.IsDead)
                return;

            Vector2 to = (Vector2)p.transform.position - (Vector2)transform.position;
            if (spriteRenderer != null && Mathf.Abs(to.x) > 0.01f)
                spriteRenderer.flipX = artFacesLeft ? to.x > 0f : to.x < 0f;

            _contactTimer -= Time.deltaTime;
            float touch = Radius + p.Radius + 0.05f;
            if (_contactTimer <= 0f && to.sqrMagnitude <= touch * touch)
            {
                p.TakeDamage(stats.contactDamage * _damageMultiplier);
                _contactTimer = stats.contactDamageInterval;
            }
        }

        void FixedUpdate()
        {
            if (IsDying)
                return;
            Player p = Player.Instance;
            if (p == null || p.IsDead)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }
            Vector2 dir = ((Vector2)p.transform.position - _rb.position).normalized;
            _rb.linearVelocity = dir * stats.moveSpeed;
        }

        public void TakeDamage(float amount)
        {
            if (IsDying)
                return;
            _health -= amount;
            _flashTimer = hitFlashBlinkCount * hitFlashBlinkInterval * 2f;
            if (_health <= 0f)
                BeginDeath();
        }

        /// <summary>웨이브가 끝났을 때 영혼 없이 바로 없앤다.</summary>
        public void Absorb()
        {
            IsDying = true;
            gameObject.SetActive(false);
        }

        void BeginDeath()
        {
            IsDying = true;
            _deathTimer = stats.deathDuration;
            _rb.linearVelocity = Vector2.zero;
            _rb.simulated = false;
            _col.enabled = false;
            if (spriteRenderer != null)
                spriteRenderer.color = _baseColor;
            if (animator != null)
                animator.SetTrigger(DieHash);
        }

        void UpdateFlash()
        {
            if (spriteRenderer == null)
                return;
            if (_flashTimer <= 0f)
                return;
            _flashTimer -= Time.deltaTime;
            bool on = _flashTimer > 0f && Mathf.FloorToInt(_flashTimer / hitFlashBlinkInterval) % 2 == 1;
            spriteRenderer.color = on ? hitFlashColor : _baseColor;
        }

        /// <summary>center에서 maxDistance 안의 가장 가까운 살아 있는 원귀. 없으면 null.</summary>
        public static Enemy FindNearest(Vector2 center, float maxDistance)
        {
            Enemy best = null;
            float bestSq = maxDistance * maxDistance;
            for (int i = 0; i < Active.Count; i++)
            {
                Enemy e = Active[i];
                if (e.IsDying)
                    continue;
                float sq = ((Vector2)e.transform.position - center).sqrMagnitude;
                if (sq <= bestSq)
                {
                    bestSq = sq;
                    best = e;
                }
            }
            return best;
        }
    }
}
