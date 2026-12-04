using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>영력이 오를 때 스탯이 오르는 방식 (근접은 체력·방어, 원거리는 공격·공속 위주)</summary>
    public enum GrowthType
    {
        MeleeSingle,   // 근접 단일: 박규혁 · 임훈
        MeleeMulti,    // 근접 다수: 하영 · 신지현
        RangedSingle,  // 원거리 단일: 이아라 · 최환조
        RangedMulti,   // 원거리 다수: 한주원 · 심여레
    }

    /// <summary>
    /// 영력(캐릭터 레벨) 표: 유형별 레벨당 상승 · 레벨업 가격(엽전 · 오색천) · 고유 패시브 단계 레벨 · 전투력 가중치.
    /// 성장 개편 문서(docs/천명_성장개편_v1.md) 「영력」 · 「전투력」의 임시값. Assets/Data/Growth/Growth.asset 에서 고친다.
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Growth Config", fileName = "Growth")]
    public class GrowthConfig : ScriptableObject
    {
        [Serializable]
        public class TypeGrowth
        {
            public string label = "근접 단일";
            [Tooltip("레벨당 체력 상승 (1레벨 기본값의 비율, 0.04 = +4%)")]
            public float healthPerLevel = 0.04f;
            [Tooltip("레벨당 공격력 상승 (1레벨 기본값의 비율)")]
            public float attackPerLevel = 0.02f;
            [Tooltip("레벨당 초당 공격 수 상승 (1레벨 기본값의 비율)")]
            public float attackSpeedPerLevel = 0.004f;
            [Tooltip("레벨당 방어력 상승 (수치)")]
            public float defensePerLevel = 1.4f;
        }

        [Serializable]
        public struct Cost
        {
            [Min(0)] public int yeopjeon;
            [Tooltip("오색천 (15·30레벨로 올릴 때)")]
            [Min(0)] public int ohsaekcheon;
        }

        [Min(1)] public int maxLevel = 30;

        [Tooltip("순서 = GrowthType (근접 단일 · 근접 다수 · 원거리 단일 · 원거리 다수)")]
        public TypeGrowth[] types = Array.Empty<TypeGrowth>();

        [Tooltip("레벨업 가격. 0번 = 1→2, 1번 = 2→3 … 마지막 = 29→30")]
        public Cost[] levelUpCosts = Array.Empty<Cost>();

        [Tooltip("고유 패시브 2단계 · 3단계가 되는 영력 레벨")]
        public int[] passiveStageLevels = { 15, 30 };

        [Tooltip("전투력 = 초당 피해 × 이 값 + 실질 체력")]
        public float powerDpsWeight = 20f;

        [Tooltip("1레벨(장비 없음) 전투력. 보이는 전투력 = 지금 값 ÷ 그 영웅의 1레벨 값 × 이 값 → 영웅마다 스탯이 달라도 1레벨은 모두 이 값")]
        [Min(1)] public int powerAtLevel1 = 1500;

        public TypeGrowth TypeOf(GrowthType t)
        {
            int i = (int)t;
            return types != null && i >= 0 && i < types.Length ? types[i] : null;
        }

        public int ClampLevel(int level) => Mathf.Clamp(level, 1, Mathf.Max(1, maxLevel));

        /// <summary>level에서 다음 레벨로 올리는 가격. 최대 레벨이거나 표에 없으면 false.</summary>
        public bool TryGetCost(int level, out Cost cost)
        {
            cost = default;
            if (level < 1 || level >= maxLevel || levelUpCosts == null || level - 1 >= levelUpCosts.Length)
                return false;
            cost = levelUpCosts[level - 1];
            return true;
        }

        /// <summary>고유 패시브 단계 (1부터)</summary>
        public int PassiveStage(int level)
        {
            int stage = 1;
            if (passiveStageLevels != null)
                foreach (int l in passiveStageLevels)
                    if (level >= l) stage++;
            return stage;
        }
    }

    /// <summary>영력 레벨에 따른 캐릭터 스탯 (판 안 신통력 보너스는 빼고)</summary>
    public struct HeroStatValues
    {
        public int level;
        public float maxHealth;
        public float attackPower;
        public float attacksPerSecond;
        public float defense;

        /// <summary>초당 피해 = 공격력 × 초당 공격 수</summary>
        public float Dps => attackPower * attacksPerSecond;
        /// <summary>실질 체력 = 체력 × (100 + 방어력) ÷ 100</summary>
        public float EffectiveHealth => maxHealth * (100f + defense) / 100f;

        public static HeroStatValues Compute(CharacterStats s, GrowthConfig g, int level)
        {
            var v = new HeroStatValues { level = 1 };
            if (s == null) return v;
            v.level = g != null ? g.ClampLevel(level) : 1;
            int n = v.level - 1;
            var t = g != null ? g.TypeOf(s.growthType) : null;
            v.maxHealth = s.maxHealth * (1f + (t != null ? t.healthPerLevel * n : 0f));
            v.attackPower = s.attackPower * (1f + (t != null ? t.attackPerLevel * n : 0f));
            v.attacksPerSecond = s.attacksPerSecond * (1f + (t != null ? t.attackSpeedPerLevel * n : 0f));
            v.defense = s.defense + (t != null ? t.defensePerLevel * n : 0f);
            return v;
        }

        /// <summary>영력 레벨 + 장착한 장비 (체력 · 공격력 · 방어력은 더하고, 공격 속도는 %로 곱한다)</summary>
        public static HeroStatValues Compute(CharacterStats s, GrowthConfig g, int level, EquipTotals eq)
        {
            var v = Compute(s, g, level);
            if (s == null) return v;
            v.maxHealth += eq.health;
            v.attackPower += eq.attack;
            v.defense += eq.defense;
            v.attacksPerSecond *= 1f + eq.attackSpeed;
            return v;
        }

        /// <summary>전투력 = 초당 피해 × 가중치 + 실질 체력 (반올림). 패시브는 넣지 않는다.</summary>
        public float RawPower(GrowthConfig g) => Dps * (g != null ? g.powerDpsWeight : 20f) + EffectiveHealth;

        /// <summary>
        /// 보이는 전투력 = 지금 값 ÷ 그 영웅의 1레벨(장비 없음) 값 × powerAtLevel1 (반올림).
        /// 영웅마다 1레벨이 같은 값에서 시작하고, 영력 · 장비로 오른 비율만큼 오른다. 패시브는 넣지 않는다.
        /// </summary>
        public int Power(CharacterStats s, GrowthConfig g)
        {
            float raw = RawPower(g);
            if (s == null || g == null) return Mathf.RoundToInt(raw);
            float baseRaw = Compute(s, g, 1).RawPower(g);
            return baseRaw > 0f ? Mathf.RoundToInt(raw / baseRaw * g.powerAtLevel1) : Mathf.RoundToInt(raw);
        }
    }
}
