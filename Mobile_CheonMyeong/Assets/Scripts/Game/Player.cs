using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 플레이어 이동·체력·레벨업 보너스·상태이상(밀려남·제압·중독·감속). 공격은 PlayerAttack이 한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Player : MonoBehaviour
    {
        public static Player Instance { get; private set; }

        [Tooltip("캐릭터 목록. 있으면 로비에서 고른 캐릭터의 스탯·그림으로 시작한다")]
        [SerializeField] CharacterCatalog catalog;
        [Tooltip("목록이 없거나 고른 캐릭터에 스탯이 없을 때 쓰는 스탯")]
        [SerializeField] CharacterStats stats;
        [Tooltip("그림을 프레임으로 넘기는 부품. 있으면 Animator 대신 이것을 쓴다")]
        [SerializeField] CharacterFrames frames;
        [SerializeField] FloatingJoystick joystick;
        [SerializeField] Animator animator;
        [SerializeField] SpriteRenderer spriteRenderer;
        [Tooltip("원본 그림이 왼쪽을 보고 있으면 켠다 (천명 그림은 모두 왼쪽)")]
        [SerializeField] bool artFacesLeft = true;
        [Tooltip("켜면 시작할 때 MapArea의 시작 위치로 옮긴다")]
        [SerializeField] bool useMapStartPoint = true;
        [Tooltip("밀려나는 속도 (유닛/초)")]
        [SerializeField, Min(1f)] float knockbackSpeed = 10f;
        [Tooltip("맞은 뒤 다시 맞지 않는 시간 (초). 0이면 없음")]
        [SerializeField, Min(0f)] float hurtInvulnerableSeconds = 0f;

        static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        static readonly int IsDeadHash = Animator.StringToHash("IsDead");

        Rigidbody2D _rb;
        CircleCollider2D _col;
        Vector2 _moveInput;
        Vector2 _knockTarget;
        float _knockLeft;
        float _suppressLeft;
        float _poisonLeft;
        float _poisonTick;
        float _poisonDamage;
        float _invulnerableLeft;
        float _dustSlowLeft;
        float _dustSlow;
        Vector2 _dashTarget;
        float _dashSpeed, _dashLeft;

        public CharacterStats Stats => stats;
        /// <summary>지금 플레이하는 캐릭터 (목록이 없으면 null)</summary>
        public CharacterCatalog.CharacterEntry Character { get; private set; }
        public CharacterFrames Frames => frames;
        /// <summary>영력 레벨을 반영한 기본 스탯 (판 안 레벨업 보너스는 따로)</summary>
        public HeroStatValues Base { get; private set; }
        /// <summary>장착한 장비 스탯 합 (체력 · 공격력 · 방어력 · 공격 속도는 Base에 이미 들어 있음)</summary>
        public EquipTotals Equip { get; private set; }
        /// <summary>고유 패시브 (없으면 null)</summary>
        public PlayerPassive Passive { get; private set; }
        /// <summary>판 안에서 고른 신통력 (없으면 null)</summary>
        public PlayerSintong Sintong { get; private set; }
        /// <summary>로비에서 연 신내림 (없으면 null)</summary>
        public PlayerSinnaerim Sinnaerim { get; private set; }
        public CharacterCatalog Catalog => catalog;
        public float Radius => _col != null ? _col.radius * Mathf.Abs(transform.lossyScale.x) : 0.5f;
        public float MaxHealth => Base.maxHealth * (1f + S(SintongStat.MaxHealth) + (Sinnaerim != null ? Sinnaerim.MaxHealthBonus : 0f));
        public float Health { get; private set; }
        public bool IsDead { get; private set; }
        /// <summary>신통력 돌진 중 (조이스틱 이동 멈춤)</summary>
        public bool IsDashing => _dashLeft > 0f;
        /// <summary>마지막으로 움직인 방향</summary>
        public Vector2 LastMoveDir { get; private set; } = Vector2.left;
        /// <summary>지금 조이스틱 이동 방향 (멈춰 있으면 0)</summary>
        public Vector2 MoveInput => _moveInput;

        /// <summary>스탯 신통력 합 (없으면 0)</summary>
        float S(SintongStat s) => Sintong != null ? Sintong.Stat(s) : 0f;

        /// <summary>보스전 동안 주운 엽전 때문에 느려진 비율 (0~1). 보스가 정한다.</summary>
        public float CoinSlow { get; set; }

        public float AttackPower => Base.attackPower * (1f + S(SintongStat.AttackPower) + (Sinnaerim != null ? Sinnaerim.AttackPowerBonus : 0f))
                                    * (Sinnaerim != null ? Sinnaerim.AttackPowerStackMultiplier : 1f);
        /// <summary>초당 기본 공격 수 (공격 속도 신통력은 기본 공격에만)</summary>
        public float AttacksPerSecond => Base.attacksPerSecond * (1f + S(SintongStat.AttackSpeed) + (Sinnaerim != null ? Sinnaerim.AttackSpeedBonus : 0f));
        /// <summary>기본 공격 사거리 (신내림 포함)</summary>
        public float AttackRange => stats == null ? 0f
            : (stats.attackRange + (Sinnaerim != null ? Sinnaerim.AttackRangeFlat : 0f)) * (1f + (Sinnaerim != null ? Sinnaerim.AttackRangePercent : 0f));
        /// <summary>영혼을 줍는 거리 (심여레 패시브 · 줍는 거리 신통력 포함)</summary>
        public float PickupRadius => stats.pickupRadius * (Passive != null ? Passive.PickupMultiplier : 1f) * (1f + S(SintongStat.PickupRange));
        public float CritChance => Mathf.Clamp01(stats.critChance + S(SintongStat.CritChance) + (Sinnaerim != null ? Sinnaerim.CritChanceBonus : 0f) + Equip.critChance);
        public float CritMultiplier => stats.critMultiplier + S(SintongStat.CritDamage) + (Sinnaerim != null ? Sinnaerim.CritDamageBonus : 0f) + Equip.critDamage;
        /// <summary>영혼 획득량 배율</summary>
        public float SoulGainMultiplier => 1f + S(SintongStat.SoulGain) + (Sinnaerim != null ? Sinnaerim.SoulGainBonus : 0f);
        public float MoveSpeed => stats.moveSpeed * (1f + S(SintongStat.MoveSpeed) + (Sinnaerim != null ? Sinnaerim.MoveSpeedBonus : 0f) + Equip.moveSpeed) * (1f - Mathf.Clamp01(CoinSlow)) * (1f - _dustSlow);

        /// <summary>제압 중 (이동·공격 불가)</summary>
        public bool IsSuppressed => _suppressLeft > 0f || HeldBy != null;
        public bool IsPoisoned => _poisonLeft > 0f;
        /// <summary>보스가 잡고 있으면 그 위치를 따라간다</summary>
        public Transform HeldBy { get; private set; }
        public Vector2 HeldOffset { get; set; }

        /// <summary>정신병 결계: 이 원 안에서만 움직인다</summary>
        public bool HasConfine { get; private set; }
        Vector2 _confineCenter;
        float _confineRadius;

        public event Action Died;
        public event Action HealthChanged;

        /// <summary>공격이 바라보는 방향. 공격 중에는 PlayerAttack이 정한다.</summary>
        public Vector2 FacingTarget { get; set; }
        public bool HasFacingTarget { get; set; }

        void Awake()
        {
            Instance = this;
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<CircleCollider2D>();
            if (catalog != null)
            {
                Character = catalog.Selected;
                if (Character != null && Character.stats != null)
                    stats = Character.stats;
            }
            if (frames != null && Character != null)
            {
                frames.SetCharacter(Character);
                if (animator != null) animator.enabled = false; // 프레임 방식으로 그린다
            }
            int level = catalog != null && Character != null ? catalog.LevelOf(Character) : 1;
            Equip = catalog != null ? catalog.EquipOf(Character) : default;
            Base = HeroStatValues.Compute(stats, catalog != null ? catalog.growth : null, level, Equip);
            Passive = GetComponent<PlayerPassive>();
            Sintong = GetComponent<PlayerSintong>();
            Sinnaerim = GetComponent<PlayerSinnaerim>();
            if (Sinnaerim != null)
                Sinnaerim.Setup(this, catalog != null ? catalog.sinnaerimConfig : null);
            if (Passive != null)
                Passive.Setup(this, catalog != null && catalog.growth != null ? catalog.growth.PassiveStage(level) : 1);
            Health = MaxHealth;
        }

        void Start()
        {
            if (useMapStartPoint && MapArea.Instance != null)
                Teleport(MapArea.Instance.StartPoint);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            bool canMove = !IsDead && !IsSuppressed && _knockLeft <= 0f && _dashLeft <= 0f;
            _moveInput = canMove && joystick != null ? joystick.Direction : Vector2.zero;
            bool moving = _moveInput.sqrMagnitude > 0.0001f;
            if (moving) LastMoveDir = _moveInput.normalized;
            if (UsesFrames) frames.SetMoving(moving);
            else if (animator != null) animator.SetBool(IsMovingHash, moving);
            UpdateFacing();

            float dt = Time.deltaTime;
            if (Equip.regen > 0f && !IsDead && Health < MaxHealth) Heal(Equip.regen * dt); // 장비 체력 재생 (초당 +n)
            if (_suppressLeft > 0f) _suppressLeft -= dt;
            if (_invulnerableLeft > 0f) _invulnerableLeft -= dt;
            UpdateHurtFlash();
            if (_dustSlowLeft > 0f)
            {
                _dustSlowLeft -= dt;
                if (_dustSlowLeft <= 0f) _dustSlow = 0f;
            }
            if (_poisonLeft > 0f && !IsDead)
            {
                _poisonLeft -= dt;
                _poisonTick -= dt;
                if (_poisonTick <= 0f)
                {
                    _poisonTick += 1f;
                    TakeDamage(_poisonDamage, true);
                }
            }
        }

        void FixedUpdate()
        {
            if (IsDead)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }
            if (HeldBy != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.position = (Vector2)HeldBy.position + HeldOffset;
                return;
            }
            if (_dashLeft > 0f && (IsSuppressed || _knockLeft > 0f))
                _dashLeft = 0f; // 잡히거나 밀리면 돌진 끝
            if (_dashLeft > 0f)
            {
                _dashLeft -= Time.fixedDeltaTime;
                Vector2 step = Vector2.MoveTowards(_rb.position, _dashTarget, _dashSpeed * Time.fixedDeltaTime) - _rb.position;
                _rb.linearVelocity = step / Time.fixedDeltaTime;
                if (step.sqrMagnitude < 0.00001f) _dashLeft = 0f;
            }
            else if (_knockLeft > 0f)
            {
                _knockLeft -= Time.fixedDeltaTime;
                Vector2 step = Vector2.MoveTowards(_rb.position, _knockTarget, knockbackSpeed * Time.fixedDeltaTime) - _rb.position;
                _rb.linearVelocity = step / Time.fixedDeltaTime;
                if (step.sqrMagnitude < 0.00001f) _knockLeft = 0f;
            }
            else
            {
                // 건물·나무 충돌에 막히도록 속도로 움직인다 (Rigidbody2D는 Dynamic)
                _rb.linearVelocity = _moveInput * MoveSpeed;
            }
            KeepInside();
        }

        void KeepInside()
        {
            Vector2 p = _rb.position;
            if (MapArea.Instance != null && !MapArea.Instance.Contains(p))
                p = MapArea.Instance.ClampInside(p);
            if (HasConfine)
            {
                Vector2 d = p - _confineCenter;
                float max = Mathf.Max(0f, _confineRadius - Radius);
                if (d.magnitude > max)
                    p = _confineCenter + d.normalized * max;
            }
            if (p != _rb.position)
                _rb.position = p;
        }

        void UpdateFacing()
        {
            if (spriteRenderer == null)
                return;
            float dx = HasFacingTarget ? FacingTarget.x - transform.position.x : _moveInput.x;
            if (Mathf.Abs(dx) < 0.001f)
                return;
            bool faceRight = dx > 0f;
            spriteRenderer.flipX = artFacesLeft ? faceRight : !faceRight;
        }

        public bool IsInvulnerable => _invulnerableLeft > 0f;

        /// <summary>신통력 돌진: target까지 speed로 움직인다 (건물에 막히면 거기서 멈춤). 너무 오래 걸리면 끝낸다.</summary>
        public void Dash(Vector2 target, float speed)
        {
            if (IsDead || IsSuppressed || speed <= 0f) return;
            if (MapArea.Instance != null) target = MapArea.Instance.ClampInside(target);
            _dashTarget = target;
            _dashSpeed = speed;
            _dashLeft = Vector2.Distance(_rb.position, target) / speed + 0.15f;
        }

        /// <summary>seconds 동안 피해를 받지 않음 (이미 더 길면 그대로)</summary>
        public void GrantInvulnerable(float seconds)
        {
            if (seconds > _invulnerableLeft) _invulnerableLeft = seconds;
        }
        bool UsesFrames => frames != null && Character != null;

        /// <summary>방어력 (받는 피해 × 100 / (100 + 방어력))</summary>
        public float Defense => Mathf.Max(0f, Base.defense + S(SintongStat.Defense) + (Passive != null ? Passive.DefenseBonus : 0f)
                                             + (Sinnaerim != null ? Sinnaerim.DefenseBonus : 0f));
        /// <summary>신내림 수호 2 보호막 (없으면 0)</summary>
        public float Shield => Sinnaerim != null ? Sinnaerim.Shield : 0f;

        /// <param name="ignoreInvulnerable">독처럼 무적 시간을 무시하는 피해</param>
        /// <param name="ignoreDefense">지금 체력의 % 피해처럼 방어력을 무시하는 피해 (억쇠 엽전)</param>
        /// <summary>원귀 · 보스에게 받는 피해 배수 (난이도, GameManager가 판 시작 때 정함)</summary>
        public static float IncomingDamageScale = 1f;

        public void TakeDamage(float amount, bool ignoreInvulnerable = false, bool ignoreDefense = false)
        {
            if (IsDead || amount <= 0f || DevCheats.GodMode)
                return;
            if (!ignoreInvulnerable && _invulnerableLeft > 0f)
                return;
            if (!ignoreDefense)
                amount = amount * IncomingDamageScale * 100f / (100f + Defense); // 하드 모드 피해 배수 (지금 체력 % 피해는 제외)
            if (Sinnaerim != null)
            {
                amount = Sinnaerim.AbsorbShield(amount);
                if (!ignoreInvulnerable) Sinnaerim.OnDamaged(); // 독은 제외
            }
            if (amount <= 0f) { HealthChanged?.Invoke(); return; }
            Health = Mathf.Max(0f, Health - amount);
            if (!ignoreInvulnerable && hurtInvulnerableSeconds > 0f)
                _invulnerableLeft = hurtInvulnerableSeconds;
            if (Health > 0f) Sound.Play(Sfx.PlayerHit, 1f, ignoreInvulnerable ? 0.5f : 1f); // 독은 작게
            HurtFlash();
            HitFeedback.OnPlayerHurt(transform.position, ignoreInvulnerable);
            HealthChanged?.Invoke();
            if (Health <= 0f)
                Die();
        }

        /// <summary>즉사 (땅 꺼짐 가운데). 무적 중이면 막힌다.</summary>
        public void Kill()
        {
            if (IsDead || _invulnerableLeft > 0f || DevCheats.GodMode)
                return;
            Health = 0f;
            HealthChanged?.Invoke();
            Die();
        }

        // ───── 맞았을 때 하얗게 번쩍 (원귀와 같은 HitFlash 재질, 2026-12-05) ─────
        float _hurtFlashLeft;
        Material _baseMaterial;

        void HurtFlash()
        {
            var f = HitFeedback.Instance;
            if (spriteRenderer == null || f == null || f.FlashMaterial == null) return;
            if (_hurtFlashLeft <= 0f) _baseMaterial = spriteRenderer.sharedMaterial;
            spriteRenderer.sharedMaterial = f.FlashMaterial;
            _hurtFlashLeft = f.PlayerFlashSeconds;
        }

        void UpdateHurtFlash()
        {
            if (_hurtFlashLeft <= 0f) return;
            _hurtFlashLeft -= Time.unscaledDeltaTime;
            if (_hurtFlashLeft <= 0f && spriteRenderer != null) spriteRenderer.sharedMaterial = _baseMaterial;
        }

        void Die()
        {
            IsDead = true;
            if (_hurtFlashLeft > 0f && spriteRenderer != null) { _hurtFlashLeft = 0f; spriteRenderer.sharedMaterial = _baseMaterial; }
            Sound.Play(Sfx.PlayerDown);
            Release();
            if (UsesFrames) frames.SetDead();
            else if (animator != null) animator.SetBool(IsDeadHash, true);
            Died?.Invoke();
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f)
                return;
            Health = Mathf.Min(MaxHealth, Health + amount);
            HealthChanged?.Invoke();
        }

        /// <summary>from에서 멀어지는 방향으로 distance만큼 밀려난다</summary>
        public void Knockback(Vector2 from, float distance)
        {
            if (IsDead || HeldBy != null || distance <= 0f)
                return;
            Vector2 dir = _rb.position - from;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            _knockTarget = _rb.position + dir.normalized * distance;
            _knockLeft = distance / knockbackSpeed + 0.1f;
        }

        public void Suppress(float seconds)
        {
            _suppressLeft = Mathf.Max(_suppressLeft, seconds);
        }

        /// <summary>중독: 1초마다 damagePerTick, ticks번. 쌓이지 않고 남은 시간만 다시 채운다.</summary>
        public void Poison(float damagePerTick, int ticks)
        {
            if (IsDead) return;
            if (_poisonLeft <= 0f) _poisonTick = 1f;
            _poisonDamage = damagePerTick;
            _poisonLeft = ticks;
        }

        public void ApplyDustSlow(float ratio, float seconds)
        {
            _dustSlow = Mathf.Max(_dustSlow, Mathf.Clamp01(ratio));
            _dustSlowLeft = Mathf.Max(_dustSlowLeft, seconds);
        }

        public void Hold(Transform holder, Vector2 offset)
        {
            HeldBy = holder;
            HeldOffset = offset;
            _knockLeft = 0f;
        }

        public void Release()
        {
            HeldBy = null;
        }

        /// <summary>내던지기: to 위치로 날아간다</summary>
        public void ThrowTo(Vector2 to)
        {
            Release();
            _knockTarget = to;
            _knockLeft = Vector2.Distance(_rb.position, to) / knockbackSpeed + 0.1f;
        }

        public void Teleport(Vector2 to)
        {
            transform.position = to;
            _rb.position = to;
            _rb.linearVelocity = Vector2.zero;
        }

        /// <summary>이 충돌체와는 부딪히지 않는다 (원귀·보스가 플레이어를 막지 않게)</summary>
        public void IgnoreCollisionWith(Collider2D other)
        {
            if (_col != null && other != null)
                Physics2D.IgnoreCollision(_col, other, true);
        }

        public void SetConfine(Vector2 center, float radius)
        {
            HasConfine = true;
            _confineCenter = center;
            _confineRadius = radius;
        }

        public void ClearConfine()
        {
            HasConfine = false;
        }

    }
}
