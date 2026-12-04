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

        /// <summary>전투력 = 초당 피해 × 가중치 + 실질 체력 (반올림). 패시브는 넣지 않는다.</summary>
        public int Power(GrowthConfig g) => Mathf.RoundToInt(Dps * (g != null ? g.powerDpsWeight : 20f) + EffectiveHealth);
    }
}
