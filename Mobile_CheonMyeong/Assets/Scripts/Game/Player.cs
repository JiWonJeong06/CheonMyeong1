using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 플레이어 이동·체력·레벨업 보너스. 공격은 PlayerAttack이 한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Player : MonoBehaviour
    {
        public static Player Instance { get; private set; }

        [SerializeField] CharacterStats stats;
        [SerializeField] FloatingJoystick joystick;
        [SerializeField] Animator animator;
        [SerializeField] SpriteRenderer spriteRenderer;
        [Tooltip("원본 그림이 왼쪽을 보고 있으면 켠다 (천명 그림은 모두 왼쪽)")]
        [SerializeField] bool artFacesLeft = true;
        [Tooltip("켜면 시작할 때 MapArea의 시작 위치로 옮긴다")]
        [SerializeField] bool useMapStartPoint = true;

        static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        static readonly int IsDeadHash = Animator.StringToHash("IsDead");

        Rigidbody2D _rb;
        CircleCollider2D _col;
        Vector2 _moveInput;

        public CharacterStats Stats => stats;
        public float Radius => _col != null ? _col.radius * Mathf.Abs(transform.lossyScale.x) : 0.5f;
        public float MaxHealth => stats.maxHealth;
        public float Health { get; private set; }
        public bool IsDead { get; private set; }

        // 레벨업으로 붙는 보너스 (0.1 = +10%)
        public float AttackPowerBonus { get; private set; }
        public float AttackSpeedBonus { get; private set; }
        public float MoveSpeedBonus { get; private set; }

        public float AttackPower => stats.attackPower * (1f + AttackPowerBonus);
        public float AttacksPerSecond => stats.attacksPerSecond * (1f + AttackSpeedBonus);
        public float MoveSpeed => stats.moveSpeed * (1f + MoveSpeedBonus);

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
            Health = stats.maxHealth;
        }

        void Start()
        {
            if (useMapStartPoint && MapArea.Instance != null)
            {
                transform.position = MapArea.Instance.StartPoint;
                _rb.position = MapArea.Instance.StartPoint;
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            _moveInput = IsDead || joystick == null ? Vector2.zero : joystick.Direction;
            if (animator != null)
                animator.SetBool(IsMovingHash, _moveInput.sqrMagnitude > 0.0001f);
            UpdateFacing();
        }

        void FixedUpdate()
        {
            if (IsDead)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }
            // 건물·나무 충돌에 막히도록 속도로 움직인다 (Rigidbody2D는 Dynamic)
            _rb.linearVelocity = _moveInput * MoveSpeed;
            if (MapArea.Instance != null && !MapArea.Instance.Contains(_rb.position))
                _rb.position = MapArea.Instance.ClampInside(_rb.position);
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

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f)
                return;
            Health = Mathf.Max(0f, Health - amount);
            HealthChanged?.Invoke();
            if (Health <= 0f)
            {
                IsDead = true;
                if (animator != null)
                    animator.SetBool(IsDeadHash, true);
                Died?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f)
                return;
            Health = Mathf.Min(MaxHealth, Health + amount);
            HealthChanged?.Invoke();
        }

        public void ApplyLevelUp(LevelUpOption option)
        {
            switch (option.stat)
            {
                case LevelUpStat.AttackPower: AttackPowerBonus += option.amount; break;
                case LevelUpStat.AttackSpeed: AttackSpeedBonus += option.amount; break;
                case LevelUpStat.MoveSpeed: MoveSpeedBonus += option.amount; break;
            }
        }
    }
}
