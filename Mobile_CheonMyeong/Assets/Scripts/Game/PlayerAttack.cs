using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 자동 공격: 사거리 안에서 강한 적을 먼저 노린다 (보스 > 중형 > 일반, 같은 등급이면 가장 가까운 적).
    /// 공격 방식은 캐릭터 스탯(attackStyle)에 따라: 베기(부채꼴) · 찌르기(좁고 길게) · 투사체.
    /// 베는 순간(애니메이션 타격 프레임)에 대상을 다시 확인해 그쪽으로 친다.
    /// 원거리는 웅덩이에 잠긴 물귀신을 노리지 못한다 (기획서 8-5).
    /// </summary>
    [RequireComponent(typeof(Player))]
    public class PlayerAttack : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [Tooltip("공격 애니메이션 클립 (Animator를 쓸 때만). 공격 간격에 맞춰 재생 속도를 바꾼다")]
        [SerializeField] AnimationClip attackClip;
        [Tooltip("판정·발사 중심을 캐릭터 발밑에서 얼마나 올릴지 (유닛)")]
        [SerializeField] float centerHeight = 0f;
        [Tooltip("투사체가 나가는 높이 (발밑 기준, 유닛)")]
        [SerializeField] float projectileHeight = 0.5f;
        [Tooltip("투사체 여러 개를 같은 적에게 쏠 때 사이 각도")]
        [SerializeField] float spreadDegrees = 12f;

        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");

        Player _player;
        float _cooldown;
        float _hitTimer = -1f;
        Vector2 _attackDir = Vector2.left;
        readonly List<Hittable> _candidates = new List<Hittable>();

        /// <summary>지금 노리는 대상 (없으면 null)</summary>
        public Hittable CurrentTarget { get; private set; }
        public float Range => _player != null ? _player.AttackRange : 0f;
        public Vector2 AimDirection { get; private set; } = Vector2.left;
        public bool HasAim => CurrentTarget != null || _hitTimer >= 0f;
        bool Ranged => _player.Stats.IsRanged;

        /// <summary>근접 판정이 일어날 때 (방향, 사거리). 이펙트가 쓴다.</summary>
        public event System.Action<Vector2, float> Slashed;
        /// <summary>기본 공격을 한 번 할 때마다 (방향). 고유 패시브(하영 칼바람)가 쓴다.</summary>
        public event System.Action<Vector2> BasicAttacked;

        /// <summary>투사체가 나가는 자리</summary>
        public Vector2 ShotOrigin => (Vector2)transform.position + Vector2.up * projectileHeight;

        void Awake()
        {
            _player = GetComponent<Player>();
        }

        void Update()
        {
            if (_player.IsDead || _player.IsSuppressed)
            {
                _player.HasFacingTarget = false;
                CurrentTarget = null;
                _hitTimer = -1f;
                return;
            }

            var s = _player.Stats;
            float interval = 1f / Mathf.Max(0.01f, _player.AttacksPerSecond);
            if (animator != null && animator.enabled)
                animator.SetFloat(AttackSpeedHash, attackClip != null ? attackClip.length / interval : 1f);

            Hittable target = Hittable.FindBest(Center, _player.AttackRange, Ranged);
            CurrentTarget = target;
            if (_hitTimer >= 0f)
            {
                if (target != null) _attackDir = DirTo(target);
                AimDirection = _attackDir;
                _hitTimer -= Time.deltaTime;
                if (_hitTimer < 0f) Resolve();
            }
            else if (target != null)
            {
                AimDirection = DirTo(target);
            }
            _player.HasFacingTarget = target != null || _hitTimer >= 0f;
            _player.FacingTarget = Center + AimDirection;

            _cooldown -= Time.deltaTime;
            if (_cooldown > 0f || target == null || _hitTimer >= 0f)
                return;

            _cooldown = interval;
            _attackDir = DirTo(target);
            AimDirection = _attackDir;
            float swing = interval;
            if (_player.Frames != null && _player.Character != null)
                _player.Frames.PlayAttack(swing);
            else if (animator != null && animator.enabled)
                animator.SetTrigger(AttackHash);
            _hitTimer = swing * Mathf.Clamp01((float)s.hitFrame / Mathf.Max(1, s.atkFrameCount));
        }

        Vector2 Center => (Vector2)transform.position + Vector2.up * centerHeight;

        Vector2 DirTo(Hittable t)
        {
            Vector2 d = (Vector2)t.transform.position - Center;
            return d.sqrMagnitude > 0.0001f ? d.normalized : AimDirection;
        }

        void Resolve()
        {
            var s = _player.Stats;
            Hittable now = Hittable.FindBest(Center, _player.AttackRange, Ranged);
            if (now != null) _attackDir = DirTo(now);
            AimDirection = _attackDir;
            if (_player.Character != null) SoundManager.PlayClip(_player.Character.attackSound);
            switch (s.attackStyle)
            {
                case AttackStyle.MeleeSlash: Slash(); break;
                case AttackStyle.MeleeThrust: Thrust(now); break;
                case AttackStyle.Projectile: Fire(now); break;
            }
            BasicAttacked?.Invoke(_attackDir);
        }

        // ───── 베기: 부채꼴 안 모두 ─────
        void Slash()
        {
            var s = _player.Stats;
            Vector2 center = Center;
            float halfArc = s.attackArcDegrees * 0.5f;
            Slashed?.Invoke(_attackDir, _player.AttackRange);
            var list = Hittable.All;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (i >= list.Count) continue;
                Hittable e = list[i];
                if (e == null || !e.CanBeHit) continue;
                Vector2 to = (Vector2)e.transform.position - center;
                float dist = to.magnitude;
                if (dist > _player.AttackRange + e.Radius) continue;
                if (s.attackArcDegrees < 360f && dist > 0.001f && Vector2.Angle(_attackDir, to) > halfArc) continue;
                ApplyHit(_player, e, center);
            }
        }

        // ───── 찌르기: 노린 방향 좁은 줄, 가까운 순으로 (한 줄 + 꿰뚫기 수) ─────
        void Thrust(Hittable aim)
        {
            var s = _player.Stats;
            Vector2 center = Center;
            Slashed?.Invoke(_attackDir, _player.AttackRange);
            _candidates.Clear();
            foreach (var e in Hittable.All)
            {
                if (e == null || !e.CanBeHit) continue;
                Vector2 to = (Vector2)e.transform.position - center;
                float along = Vector2.Dot(to, _attackDir);
                if (along < -e.Radius || along > _player.AttackRange + e.Radius) continue;
                float side = Mathf.Abs(to.x * _attackDir.y - to.y * _attackDir.x);
                if (side > s.attackNearWidth * 0.5f + e.Radius) continue;
                _candidates.Add(e);
            }
            _candidates.Sort((a, b) => Vector2.Dot((Vector2)a.transform.position - center, _attackDir)
                                       .CompareTo(Vector2.Dot((Vector2)b.transform.position - center, _attackDir)));
            int max = s.singleTarget ? 1 + s.meleePierce : int.MaxValue;
            for (int i = 0; i < _candidates.Count && i < max; i++)
                ApplyHit(_player, _candidates[i], center);
        }

        // ───── 투사체 ─────
        void Fire(Hittable aim)
        {
            var s = _player.Stats;
            Sprite sprite = _player.Character != null ? _player.Character.projectileSprite : null;
            Vector2 from = (Vector2)transform.position + Vector2.up * projectileHeight;
            int count = Mathf.Max(1, s.projectileCount);

            if (s.autoTargets > 0)
            {
                // 투사체마다 다른 적을 노린다 (강한 적부터)
                CollectTargets(s.autoTargets, _player.AttackRange);
                for (int i = 0; i < count; i++)
                {
                    Hittable t = _candidates.Count > 0 ? _candidates[i % _candidates.Count] : aim;
                    Vector2 dir = t != null ? ((Vector2)t.transform.position - from).normalized : _attackDir;
                    PlayerProjectile.Launch(_player, sprite, from, dir, t);
                }
                return;
            }
            for (int i = 0; i < count; i++)
            {
                float a = (i - (count - 1) * 0.5f) * spreadDegrees;
                Vector2 dir = Quaternion.Euler(0f, 0f, a) * _attackDir;
                PlayerProjectile.Launch(_player, sprite, from, dir, aim);
            }
        }

        void CollectTargets(int n, float range)
        {
            _candidates.Clear();
            Vector2 c = Center;
            foreach (var h in Hittable.All)
            {
                if (h == null || !h.CanBeHit || h.HiddenFromRanged) continue;
                float reach = range + h.Radius;
                if (((Vector2)h.transform.position - c).sqrMagnitude <= reach * reach) _candidates.Add(h);
            }
            _candidates.Sort((a, b) =>
            {
                int p = b.TargetPriority.CompareTo(a.TargetPriority);
                if (p != 0) return p;
                return ((Vector2)a.transform.position - c).sqrMagnitude.CompareTo(((Vector2)b.transform.position - c).sqrMagnitude);
            });
            if (_candidates.Count > n) _candidates.RemoveRange(n, _candidates.Count - n);
        }

        /// <summary>
        /// 한 대상에게 피해 (치명타·밀어내기·고유 패시브 포함). 투사체도 이걸 쓴다.
        /// ratio = 공격력의 몇 배 (기본 공격 1). 기본 공격이 아니면(ratio != 1이거나 basic = false) 밀어내지 않는다.
        /// </summary>
        public static void ApplyHit(Player owner, Hittable h, Vector2 from, float ratio = 1f, bool basic = true)
        {
            var s = owner.Stats;
            float dmg = owner.AttackPower * ratio;
            bool crit = Random.value < owner.CritChance;
            if (crit) dmg *= owner.CritMultiplier;
            var passive = owner.Passive;
            if (passive != null) dmg *= passive.DamageMultiplier(h);
            dmg *= h.DamageTakenMultiplier;
            h.TakeDamage(dmg);
            if (basic && s.knockback > 0f && h is Enemy e)
                e.Knockback(from, s.knockback);
            HitFeedback.OnPlayerHit(h, from, dmg, crit);
            if (passive != null) passive.AfterHit(h);
            if (owner.Sinnaerim != null) owner.Sinnaerim.OnHit(h);
        }

        void OnDrawGizmosSelected()
        {
            if (_player == null) _player = GetComponent<Player>();
            if (_player == null || _player.Stats == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(Center, _player.AttackRange);
        }
    }
}
