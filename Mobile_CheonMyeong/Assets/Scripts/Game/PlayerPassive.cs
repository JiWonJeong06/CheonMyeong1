using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 캐릭터 고유 패시브 (성장 개편 2026-12-04). 종류와 단계별 수치는 캐릭터 스탯 에셋(CharacterStats) 「고유 패시브」에 있고,
    /// 단계는 영력 레벨로 정해진다 (판 중에는 바뀌지 않음). 피해 % 는 캐릭터 공격력 기준.
    /// 하영 칼바람 · 한주원 낙인 · 박규혁 낮은 체력 방어 · 이아라 체력 많은 원귀 · 최환조 꿰뚫기 · 신지현 처치 회복 · 임훈 보스·중형 · 심여레 영혼.
    /// </summary>
    [RequireComponent(typeof(Player))]
    public class PlayerPassive : MonoBehaviour
    {
        [Tooltip("한주원 낙인이 걸린 원귀에 곱하는 색")]
        [SerializeField] Color markTint = new Color(1f, 0.55f, 0.55f, 1f);

        Player _player;
        PlayerAttack _attack;
        GameManager _gm;
        int _attackCount;
        int _killCount;
        readonly List<Hittable> _marked = new List<Hittable>();

        public PassiveKind Kind { get; private set; }
        /// <summary>1 · 2 · 3단계</summary>
        public int Stage { get; private set; } = 1;
        CharacterStats.PassiveStage Values { get; set; }

        public void Setup(Player player, int stage)
        {
            _player = player;
            var s = player.Stats;
            Kind = s != null ? s.passiveKind : PassiveKind.None;
            Stage = Mathf.Max(1, stage);
            if (s != null && s.passiveStages != null && s.passiveStages.Length > 0)
                Values = s.passiveStages[Mathf.Clamp(Stage - 1, 0, s.passiveStages.Length - 1)];
        }

        void Awake()
        {
            _attack = GetComponent<PlayerAttack>();
        }

        void OnEnable()
        {
            if (_attack != null) _attack.BasicAttacked += OnBasicAttack;
        }

        void Start()
        {
            _gm = GameManager.Instance;
            if (_gm != null)
            {
                _gm.EnemyKilled += OnEnemyKilled;
                _gm.SoulCollected += OnSoulCollected;
            }
        }

        void OnDisable()
        {
            if (_attack != null) _attack.BasicAttacked -= OnBasicAttack;
        }

        void OnDestroy()
        {
            if (_gm != null)
            {
                _gm.EnemyKilled -= OnEnemyKilled;
                _gm.SoulCollected -= OnSoulCollected;
            }
        }

        void Update()
        {
            // 한주원 낙인: 시간이 지나거나 원귀가 사라지면 색을 되돌린다
            for (int i = _marked.Count - 1; i >= 0; i--)
            {
                Hittable h = _marked[i];
                if (h == null || !h.isActiveAndEnabled || h.IsDying || Time.time >= h.passiveMarkUntil)
                {
                    if (h != null && h.isActiveAndEnabled && !h.IsDying) h.SetTint(false, markTint);
                    _marked.RemoveAt(i);
                }
            }
        }

        // ───── 스탯에 더해지는 것 ─────

        /// <summary>박규혁: 체력이 낮을 때 방어력 +</summary>
        public float DefenseBonus
        {
            get
            {
                if (Kind != PassiveKind.LowHealthDefense || _player == null) return 0f;
                float th = Values.threshold + (Sin != null ? Sin.PassiveThresholdBonus : 0f); // 박규혁 신내림
                return _player.Health <= _player.MaxHealth * th ? Values.amount : 0f;
            }
        }

        /// <summary>최환조: 기본 공격 화살이 더 꿰뚫는 수</summary>
        public int ExtraPierce => Kind == PassiveKind.Pierce ? Mathf.Max(0, Values.count) : 0;

        /// <summary>심여레: 영혼 줍는 거리 배율</summary>
        public float PickupMultiplier => Kind == PassiveKind.SoulHeal ? 1f + Values.amount : 1f;

        /// <summary>때린 피해에 곱하는 값 (이아라 · 임훈 · 한주원 낙인)</summary>
        public float DamageMultiplier(Hittable h)
        {
            if (h == null) return 1f;
            switch (Kind)
            {
                case PassiveKind.HighHealthBonus:
                    return h.HealthRatio >= Values.threshold ? 1f + Values.amount + (Sin != null ? Sin.PassiveDamageBonus : 0f) : 1f;
                case PassiveKind.EliteBonus:
                    return h.TargetPriority > 0 ? 1f + Values.amount : 1f;
                case PassiveKind.Mark:
                    return Time.time < h.passiveMarkUntil ? 1f + Values.amount : 1f;
            }
            return 1f;
        }

        /// <summary>때린 뒤 (한주원: 같은 원귀 N번 → 낙인)</summary>
        public void AfterHit(Hittable h)
        {
            if (Kind != PassiveKind.Mark || h == null || h.IsDying) return;
            h.passiveHits++;
            if (h.passiveHits < Mathf.Max(1, Values.count)) return;
            h.passiveHits = 0;
            ForceMark(h);
        }

        PlayerSinnaerim Sin => _player != null ? _player.Sinnaerim : null;

        /// <summary>한주원: 바로 낙인을 건다 (신내림 각성). 신내림 택1 B면 시간이 길어진다.</summary>
        public void ForceMark(Hittable h)
        {
            if (Kind != PassiveKind.Mark || h == null || h.IsDying) return;
            var ext = Sin != null ? Sin.MarkExtend : null;
            h.passiveMarkUntil = Time.time + Values.seconds + (ext != null ? ext.seconds : 0f);
            h.SetTint(true, markTint);
            if (!_marked.Contains(h)) _marked.Add(h);
        }

        // ───── 일어난 일에 반응 ─────

        /// <summary>하영: 기본 공격 N번마다 칼바람이 앞으로 날아간다</summary>
        void OnBasicAttack(Vector2 dir)
        {
            if (Kind != PassiveKind.Wind || _player == null) return;
            _attackCount++;
            if (_attackCount < Mathf.Max(1, Values.count)) return;
            _attackCount = 0;
            var s = _player.Stats;
            Sprite sprite = _player.Character != null ? _player.Character.passiveSprite : null;
            Vector2 from = _attack != null ? _attack.ShotOrigin : (Vector2)transform.position;
            // 하영 신내림 택1 B: 칼바람 피해 +, 쏠 때 치명타가 뜨면 하나 더
            var boost = Sin != null ? Sin.KalbaramBoost : null;
            float ratio = Values.amount * (1f + (boost != null ? boost.amount : 0f));
            PlayerProjectile.LaunchShot(_player, sprite, from, dir, s.passiveShotSpeed, s.passiveShotRange,
                                        s.passiveShotRadius, s.passiveShotScale, -1, ratio);
            if (boost != null && Random.value < _player.CritChance)
            {
                Vector2 d2 = Quaternion.Euler(0f, 0f, boost.range) * dir;
                PlayerProjectile.LaunchShot(_player, sprite, from, d2, s.passiveShotSpeed, s.passiveShotRange,
                                            s.passiveShotRadius, s.passiveShotScale, -1, ratio);
            }
        }

        /// <summary>신지현: 원귀 N마리 처치마다 최대 체력의 %만큼 회복</summary>
        void OnEnemyKilled(Enemy e)
        {
            if (Sin != null) Sin.OnEnemyKilled(e);
            if (Kind != PassiveKind.KillHeal || _player == null) return;
            _killCount++;
            if (_killCount < Mathf.Max(1, Values.count)) return;
            _killCount = 0;
            _player.Heal(_player.MaxHealth * Values.amount);
            if (Sin != null) Sin.OnPassiveHeal(); // 신지현 신내림
        }

        /// <summary>심여레: 영혼을 주울 때 최대 체력의 %만큼 회복</summary>
        void OnSoulCollected()
        {
            if (Sin != null) Sin.OnSoulCollected();
            if (Kind != PassiveKind.SoulHeal || _player == null) return;
            _player.Heal(_player.MaxHealth * Values.amount2);
        }
    }
}
