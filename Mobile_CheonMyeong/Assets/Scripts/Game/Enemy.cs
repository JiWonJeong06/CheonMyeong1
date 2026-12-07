using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 원귀: 플레이어를 쫓아가고, 닿으면 피해를 준다. 죽으면 영혼(가끔 엽전)을 떨군다.
    /// GameManager가 풀(pool)에서 꺼내고 다시 넣는다. 중형 원귀는 EliteEnemy가 이 클래스를 넓힌다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Enemy : Hittable
    {
        /// <summary>살아 있는(켜져 있는) 원귀 목록. 보스는 들어가지 않는다.</summary>
        public static readonly System.Collections.Generic.List<Enemy> Active = new System.Collections.Generic.List<Enemy>();

        protected override void OnEnable() { base.OnEnable(); Active.Add(this); PassThroughPlayer(); }
        protected override void OnDisable() { base.OnDisable(); Active.Remove(this); }

        [SerializeField] protected EnemyStats stats;
        [SerializeField] protected Animator animator;
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [Tooltip("원본 그림이 왼쪽을 보고 있으면 켠다")]
        [SerializeField] protected bool artFacesLeft = true;
        [Tooltip("몸 닿기 피해가 나는 여유 거리 (두 몸이 닿는 거리 + 이 값). 2026-12-05 잘 못 때려서 0.05 → 0.35, 너무 잘 맞아서 0.2 (공격 자리 첫 줄보다 0.2 넓음)")]
        [SerializeField, Min(0f)] float contactReach = 0.2f;

        static readonly int DieHash = Animator.StringToHash("Die");

        protected Rigidbody2D rb;
        CircleCollider2D _col;
        float _health;
        float _maxHealth = 1f;
        float _stunUntil, _rootUntil, _slowUntil, _slowRatio;
        protected float damageMultiplier = 1f;
        float _contactTimer;
        float _deathTimer;
        float _flashTimer;
        Material _baseMaterial;
        Color _baseColor = Color.white;
        bool _dying;

        public EnemyStats Stats => stats;
        public override bool IsDying => _dying;
        /// <summary>중형(스킬 있음) 1, 일반 0</summary>
        public override int TargetPriority => stats != null && stats.skill != EliteSkill.None ? 1 : 0;
        public override float Radius => _col.radius * Mathf.Abs(transform.lossyScale.x);
        public Enemy SourcePrefab { get; set; }
        /// <summary>결계가 열린 동안 멈춰 있는지</summary>
        protected bool Frozen => RealmActive;

        /// <summary>죽는 연출이 끝났을 때 (영혼 떨구기·풀에 돌려넣기)</summary>
        public event Action<Enemy> Died;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<CircleCollider2D>();
            if (spriteRenderer != null)
            {
                _baseColor = spriteRenderer.color;
                _baseMaterial = spriteRenderer.sharedMaterial;
            }
            float s = stats != null ? stats.visualScale : 1f;
            transform.localScale = new Vector3(s, s, 1f);
            PassThroughPlayer();
        }

        /// <summary>
        /// 플레이어와 원귀는 서로 밀지 않고 통과한다 (원귀끼리는 부딪힘).
        /// 충돌체를 끄거나 오브젝트를 껐다 켜면(풀에 넣었다 꺼냄) 무시 설정이 풀리므로 나올 때마다 다시 건다.
        /// </summary>
        void PassThroughPlayer()
        {
            if (_col != null && Player.Instance != null)
                Player.Instance.IgnoreCollisionWith(_col);
            GhostPassable.PassThrough(_col); // 물 위도 지나감
        }

        public void Spawn(Vector2 position, float healthMultiplier, float damageMult)
        {
            transform.position = position;
            rb.position = position;
            _health = stats.maxHealth * healthMultiplier;
            _maxHealth = Mathf.Max(1f, _health);
            ResetPassiveMarks();
            _stunUntil = _rootUntil = _slowUntil = 0f;
            _slowRatio = 0f;
            damageMultiplier = damageMult;
            _contactTimer = 0f;
            _flashTimer = 0f;
            SetFlash(false);
            _knockLeft = 0f;
            _dying = false;
            _col.enabled = true;
            rb.simulated = true;
            PassThroughPlayer();
            if (spriteRenderer != null)
                spriteRenderer.color = _baseColor;
            gameObject.SetActive(true);
            if (animator != null)
            {
                animator.Rebind();
                animator.Update(0f);
            }
            OnSpawned();
        }

        protected virtual void OnSpawned() { }

        void Update()
        {
            if (_dying)
            {
                _deathTimer -= Time.deltaTime;
                TickDying();
                if (_deathTimer <= 0f)
                    Died?.Invoke(this);
                return;
            }

            UpdateFlash();
            if (Frozen)
                return;
            if (IsStunned)
                return; // 기절: 스킬·몸 닿기도 멈춤

            Player p = Player.Instance;
            if (p == null || p.IsDead)
                return;

            Vector2 to = (Vector2)p.transform.position - (Vector2)transform.position;
            Face(to.x);
            TickAlive(p, to);

            _contactTimer -= Time.deltaTime;
            float touch = Radius + p.Radius + contactReach;
            if (CanContact && _contactTimer <= 0f && to.sqrMagnitude <= touch * touch)
            {
                p.TakeDamage(stats.contactDamage * damageMultiplier);
                _contactTimer = stats.contactDamageInterval;
                OnContactHit(p);
            }
        }

        protected void Face(float dx)
        {
            if (spriteRenderer != null && Mathf.Abs(dx) > 0.01f)
                spriteRenderer.flipX = artFacesLeft ? dx > 0f : dx < 0f;
        }

        /// <summary>살아 있는 동안 매 프레임 (스킬·그림)</summary>
        protected virtual void TickAlive(Player p, Vector2 toPlayer) { }
        protected virtual void TickDying() { }
        protected virtual void OnContactHit(Player p) { }
        /// <summary>몸으로 부딪혀 피해를 줄 수 있는 상태인지</summary>
        protected virtual bool CanContact => true;

        void FixedUpdate()
        {
            if (_dying || Frozen)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }
            Player p = Player.Instance;
            if (p == null || p.IsDead)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }
            if (_knockLeft > 0f)
            {
                _knockLeft -= Time.fixedDeltaTime;
                rb.linearVelocity = _knockVelocity;
                return;
            }
            if (IsStunned || Time.time < _rootUntil)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }
            rb.linearVelocity = DesiredVelocity(p) * (1f - SlowNow);
            // 물·맵 테두리를 통과하므로 맵 밖으로는 범위로 막는다
            if (MapArea.Instance != null && !MapArea.Instance.Contains(rb.position))
                rb.position = MapArea.Instance.ClampInside(rb.position);
        }

        Vector2 _knockVelocity;
        float _knockLeft;
        const float KnockSpeed = 10f;

        /// <summary>from에서 멀어지는 쪽으로 distance만큼 밀려난다 (심여레 부채 바람 등)</summary>
        public void Knockback(Vector2 from, float distance)
        {
            if (IsDying || distance <= 0f) return;
            Vector2 d = (Vector2)transform.position - from;
            if (d.sqrMagnitude < 0.0001f) d = UnityEngine.Random.insideUnitCircle;
            _knockVelocity = d.normalized * KnockSpeed;
            _knockLeft = distance / KnockSpeed;
        }

        /// <summary>이번 물리 프레임에 움직일 속도. 기본은 플레이어 쪽으로 곧장.</summary>
        protected virtual Vector2 DesiredVelocity(Player p)
        {
            return Navigate(stats.moveSpeed, 0f);
        }

        /// <summary>공격 자리 쓰기 (자리를 받아 둘러싸기). 멀리서 던지는 역귀는 끈다.</summary>
        public virtual bool UsesSlots => true;

        /// <summary>길찾기로 움직일 속도. standOff > 0 이면 플레이어에게서 그 거리에서 멈춘다.</summary>
        protected Vector2 Navigate(float speed, float standOff)
        {
            var nav = EnemyNavigator.Instance;
            if (nav != null)
                return nav.Steer(this, rb.position, speed, standOff);
            Player p = Player.Instance;
            Vector2 dir = p != null ? ((Vector2)p.transform.position - rb.position).normalized : Vector2.zero;
            return dir * speed;
        }

        public override float HealthRatio => Mathf.Clamp01(_health / _maxHealth);
        public override float CurrentHealth => _health;

        protected bool IsStunned => Time.time < _stunUntil;
        float SlowNow => Time.time < _slowUntil ? _slowRatio : 0f;

        public override void Stun(float seconds)
        {
            if (!_dying && seconds > 0f) _stunUntil = Mathf.Max(_stunUntil, Time.time + seconds);
        }

        public override void Root(float seconds)
        {
            if (!_dying && seconds > 0f) _rootUntil = Mathf.Max(_rootUntil, Time.time + seconds);
        }

        public override void Slow(float ratio, float seconds)
        {
            if (_dying || ratio <= 0f || seconds <= 0f) return;
            if (Time.time >= _slowUntil || ratio >= _slowRatio) _slowRatio = Mathf.Clamp01(ratio);
            _slowUntil = Mathf.Max(_slowUntil, Time.time + seconds);
        }

        public override void SetTint(bool on, Color tint)
        {
            if (spriteRenderer != null && !_dying)
                spriteRenderer.color = on ? _baseColor * tint : _baseColor;
        }

        public override void TakeDamage(float amount)
        {
            if (_dying)
                return;
            _health -= amount;
            _flashTimer = HitFeedback.Instance != null ? HitFeedback.Instance.FlashSeconds : 0f;
            if (_flashTimer > 0f) SetFlash(true);
            if (_health <= 0f)
                BeginDeath();
        }

        /// <summary>웨이브가 끝났을 때·구덩이에 떨어졌을 때 영혼 없이 바로 없앤다.</summary>
        public void Absorb()
        {
            _dying = true;
            gameObject.SetActive(false);
        }

        void BeginDeath()
        {
            _dying = true;
            _deathTimer = stats.deathDuration;
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
            _col.enabled = false;
            if (spriteRenderer != null)
                spriteRenderer.color = _baseColor;
            _flashTimer = 0f;
            SetFlash(false);
            if (animator != null)
                animator.SetTrigger(DieHash);
            OnDeathBegin();
        }

        protected virtual void OnDeathBegin() { }

        /// <summary>맞은 순간 잠깐 하얗게 (번쩍임 재질로 바꿨다가 되돌림)</summary>
        void UpdateFlash()
        {
            if (_flashTimer <= 0f)
                return;
            _flashTimer -= Time.unscaledDeltaTime;
            if (_flashTimer <= 0f)
                SetFlash(false);
        }

        void SetFlash(bool on)
        {
            if (spriteRenderer == null) return;
            Material m = on && HitFeedback.Instance != null ? HitFeedback.Instance.FlashMaterial : null;
            spriteRenderer.sharedMaterial = m != null ? m : _baseMaterial;
        }
    }
}
