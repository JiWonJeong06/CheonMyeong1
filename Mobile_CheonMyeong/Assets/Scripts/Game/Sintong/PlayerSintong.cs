using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>레벨업 카드 한 장</summary>
    public struct SintongChoice
    {
        public SintongData data;
        /// <summary>지금 단계 (0 = 새로 얻음)</summary>
        public int fromLevel;
        public int toLevel;
        public bool IsNew => fromLevel == 0;
        public bool IsAwakening => data != null && data.kind == SintongKind.Attack && toLevel >= data.MaxLevel && toLevel > 5;
    }

    /// <summary>
    /// 판 안에서 고른 신통력 (공격 6칸 + 스탯 6칸). 레벨업 카드 후보를 만들고, 고른 것을 적용하고, 공격 신통력을 돌린다.
    /// Game 씬 Player 오브젝트에 붙는다. 목록·칸 수는 SintongCatalog.
    /// </summary>
    [RequireComponent(typeof(Player))]
    public class PlayerSintong : MonoBehaviour
    {
        [SerializeField] SintongCatalog catalog;

        public class Owned
        {
            public SintongData data;
            public int level;
            public SintongAbility ability;
        }

        Player _player;
        readonly List<Owned> _attacks = new List<Owned>();
        readonly List<Owned> _stats = new List<Owned>();
        readonly List<Owned> _order = new List<Owned>(); // 고른 순서 (레벨업 창 아래 칸)
        readonly List<SintongChoice> _pool = new List<SintongChoice>();
        readonly float[] _statSum = new float[System.Enum.GetValues(typeof(SintongStat)).Length];

        public SintongCatalog Catalog => catalog;
        public IReadOnlyList<Owned> Attacks => _attacks;
        public IReadOnlyList<Owned> Stats => _stats;
        /// <summary>고른 순서대로 모든 신통력</summary>
        public IReadOnlyList<Owned> Picked => _order;
        public int TotalSlots => catalog != null ? catalog.totalSlots : 0;
        bool SlotsFull => catalog == null || _order.Count >= catalog.totalSlots;
        public Player Player => _player;

        void Awake()
        {
            _player = GetComponent<Player>();
            if (catalog != null) Hittable.BossControlSlow = catalog.bossControlSlow;
        }

        void OnDestroy()
        {
            foreach (var o in _attacks) o.ability?.Dispose();
        }

        void Update()
        {
            if (_player == null || _player.IsDead) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float regen = Stat(SintongStat.Regen);
            if (regen > 0f) _player.Heal(_player.MaxHealth * regen * dt);
            for (int i = 0; i < _attacks.Count; i++)
                _attacks[i].ability?.Tick(dt);
        }

        // ───── 스탯 합 ─────

        public float Stat(SintongStat s) => _statSum[(int)s];
        public float CooldownMultiplier => Mathf.Max(0.1f, 1f - Stat(SintongStat.Cooldown));
        public float AreaMultiplier => 1f + Stat(SintongStat.Area);
        public float DurationMultiplier => 1f + Stat(SintongStat.Duration);
        public int ExtraProjectiles => Mathf.RoundToInt(Stat(SintongStat.ProjectileCount));

        void Recalculate()
        {
            for (int i = 0; i < _statSum.Length; i++) _statSum[i] = 0f;
            foreach (var o in _stats) _statSum[(int)o.data.stat] += o.data.perLevel * o.level;
        }

        // ───── 레벨업 카드 ─────

        bool Allowed(SintongData d)
        {
            if (d == null) return false;
            if (string.IsNullOrEmpty(d.ownerCharacterId)) return true;
            return _player.Character != null && _player.Character.characterId == d.ownerCharacterId;
        }

        Owned Find(SintongData d)
        {
            foreach (var o in _attacks) if (o.data == d) return o;
            foreach (var o in _stats) if (o.data == d) return o;
            return null;
        }

        /// <summary>고를 수 있는 카드 중 count장을 같은 확률로 뽑는다. 없으면 빈 목록.</summary>
        public void BuildChoices(int count, List<SintongChoice> result)
        {
            result.Clear();
            _pool.Clear();
            if (catalog == null) return;
            foreach (var d in catalog.all)
            {
                if (!Allowed(d) || d.MaxLevel <= 0) continue;
                var o = Find(d);
                if (o != null)
                {
                    if (o.level < d.MaxLevel) _pool.Add(new SintongChoice { data = d, fromLevel = o.level, toLevel = o.level + 1 });
                }
                else
                {
                    if (!SlotsFull) _pool.Add(new SintongChoice { data = d, fromLevel = 0, toLevel = 1 });
                }
            }
            for (int i = 0; i < count && _pool.Count > 0; i++)
            {
                int k = Random.Range(0, _pool.Count);
                result.Add(_pool[k]);
                _pool.RemoveAt(k);
            }
        }

        /// <summary>관문: 이 캐릭터의 전용 공격 신통력 중 아직 없는 것 count장 (순서대로)</summary>
        public void BuildGateChoices(int count, List<SintongChoice> result)
        {
            result.Clear();
            if (SlotsFull) return;
            foreach (var d in catalog.all)
            {
                if (result.Count >= count) break;
                if (d == null || d.kind != SintongKind.Attack || string.IsNullOrEmpty(d.ownerCharacterId) || !Allowed(d) || Find(d) != null) continue;
                result.Add(new SintongChoice { data = d, fromLevel = 0, toLevel = 1 });
            }
        }

        public void Apply(SintongChoice c)
        {
            if (c.data == null) return;
            var o = Find(c.data);
            if (o == null)
            {
                o = new Owned { data = c.data, level = 0 };
                _order.Add(o);
                if (c.data.kind == SintongKind.Attack)
                {
                    _attacks.Add(o);
                    o.ability = SintongAbility.Create(this, c.data);
                }
                else _stats.Add(o);
            }
            float oldMax = _player.MaxHealth;
            o.level = Mathf.Min(c.data.MaxLevel, Mathf.Max(o.level + 1, c.toLevel));
            if (o.ability != null) o.ability.SetLevel(o.level);
            if (c.data.kind == SintongKind.Stat)
            {
                Recalculate();
                // 최대 체력이 오르면 오른 만큼 지금 체력도 채운다
                float gain = _player.MaxHealth - oldMax;
                if (gain > 0f) _player.Heal(gain);
            }
        }

        /// <summary>개발자 키 등: 지금 칸 현황</summary>
        public string Summary => $"신통력 {_order.Count}/{TotalSlots}";
    }
}
