using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 자동 공격 (탕탕특공대 방식): 사거리 안에서 가장 가까운 원귀를 노려 공격한다.
    /// 지금은 근접 베기(부채꼴)만 있다. 원거리 캐릭터를 넣을 때 투사체를 추가한다.
    /// </summary>
    [RequireComponent(typeof(Player))]
    public class PlayerAttack : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [Tooltip("공격 애니메이션 클립. 공격 간격에 맞춰 재생 속도를 바꾼다")]
        [SerializeField] AnimationClip attackClip;
        [Tooltip("베기 판정 중심을 캐릭터 발밑에서 얼마나 올릴지 (유닛)")]
        [SerializeField] float centerHeight = 0f;

        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");

        Player _player;
        float _cooldown;
        float _hitTimer = -1f;
        Vector2 _attackDir;

        /// <summary>지금 노리는 원귀 (없으면 null)</summary>
        public Enemy CurrentTarget { get; private set; }
        public float Range => _player != null && _player.Stats != null ? _player.Stats.attackRange : 0f;

        /// <summary>베기 판정이 일어날 때 (방향, 사거리). 이펙트가 쓴다.</summary>
        public event System.Action<Vector2, float> Slashed;

        void Awake()
        {
            _player = GetComponent<Player>();
        }

        void Update()
        {
            if (_player.IsDead)
            {
                _player.HasFacingTarget = false;
                CurrentTarget = null;
                return;
            }

            float interval = 1f / Mathf.Max(0.01f, _player.AttacksPerSecond);
            if (animator != null)
                animator.SetFloat(AttackSpeedHash, attackClip != null ? attackClip.length / interval : 1f);

            Enemy target = Enemy.FindNearest(Center, _player.Stats.attackRange);
            CurrentTarget = target;
            _player.HasFacingTarget = target != null;
            if (target != null)
                _player.FacingTarget = target.transform.position;

            if (_hitTimer >= 0f)
            {
                _hitTimer -= Time.deltaTime;
                if (_hitTimer < 0f)
                    DealDamage();
            }

            _cooldown -= Time.deltaTime;
            if (_cooldown > 0f || target == null || _hitTimer >= 0f)
                return;

            _cooldown = interval;
            _attackDir = ((Vector2)target.transform.position - Center).normalized;
            if (_attackDir.sqrMagnitude < 0.0001f)
                _attackDir = Vector2.right;
            if (animator != null)
                animator.SetTrigger(AttackHash);

            var s = _player.Stats;
            _hitTimer = interval * Mathf.Clamp01((float)s.hitFrame / Mathf.Max(1, s.atkFrameCount));
        }

        Vector2 Center => (Vector2)transform.position + Vector2.up * centerHeight;

        void DealDamage()
        {
            var s = _player.Stats;
            float range = s.attackRange;
            float halfArc = s.attackArcDegrees * 0.5f;
            Vector2 center = Center;
            Slashed?.Invoke(_attackDir, range);

            var list = Enemy.Active;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                Enemy e = list[i];
                if (e == null || e.IsDying)
                    continue;
                Vector2 to = (Vector2)e.transform.position - center;
                float dist = to.magnitude;
                if (dist > range + e.Radius)
                    continue;
                if (s.attackArcDegrees < 360f && dist > 0.001f && Vector2.Angle(_attackDir, to) > halfArc)
                    continue;

                float dmg = _player.AttackPower;
                if (Random.value < s.critChance)
                    dmg *= s.critMultiplier;
                e.TakeDamage(dmg);
            }
        }

        void OnDrawGizmosSelected()
        {
            if (_player == null)
                _player = GetComponent<Player>();
            if (_player == null || _player.Stats == null)
                return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(Center, _player.Stats.attackRange);
        }
    }
}
