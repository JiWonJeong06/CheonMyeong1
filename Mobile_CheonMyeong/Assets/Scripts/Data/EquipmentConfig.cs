using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>장비 칸 5종 (순서 = 저장 번호)</summary>
    public enum EquipSlot { Head, Robe, Charm, Shoes, Norigae }

    /// <summary>장비 스탯 8종</summary>
    public enum EquipStat { Health, Attack, Defense, AttackSpeed, MoveSpeed, CritChance, CritDamage, Regen }

    /// <summary>
    /// 장비 표: 칸 · 등급 · 주/부 스탯 값 · 강화 · 합성 · 분해 · 드랍.
    /// 성장 개편 문서(docs/천명_성장개편_v1.md) 「장비」의 임시값. Assets/Data/Growth/Equipment.asset 에서 고친다.
    /// 비율 스탯(공격 속도 · 이동 속도 · 치명타 확률 · 치명타 피해)은 0.03 = 3%로 적는다.
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Equipment Config", fileName = "Equipment")]
    public class EquipmentConfig : ScriptableObject
    {
        [Serializable]
        public class SlotDef
        {
            [Tooltip("칸 이름 (머리 · 무복 …)")]
            public string slotName;
            [Tooltip("장비 이름 (등급 이름 뒤에 붙음: 희귀 갓)")]
            public string itemName;
            public Sprite icon;
            [Tooltip("이 칸의 주 스탯")]
            public EquipStat mainStat;
            [Tooltip("등급별 주 스탯 값 (일반 · 희귀 · 영웅 · 전설 · 초월)")]
            public float[] mainValues = new float[5];
            [Tooltip("등급별 강화 1번에 오르는 양")]
            public float[] mainSteps = new float[5];
        }

        [Serializable]
        public class GradeDef
        {
            public string gradeName;
            public Color color = Color.gray;
            [Tooltip("부 스탯 줄 수")]
            [Min(0)] public int subCount;
            [Tooltip("이 등급 3개 → 한 등급 위 합성 성공률 (0~1). 마지막 등급은 안 씀")]
            [Range(0, 1)] public float synthRate;
            [Tooltip("합성 비용 (엽전)")]
            [Min(0)] public int synthCost;
            [Tooltip("분해 기본 엽전")]
            [Min(0)] public int dismantleYeopjeon;
        }

        [Serializable]
        public class SubDef
        {
            public EquipStat stat;
            [Tooltip("등급별 부 스탯 값 (일반 · 희귀 · 영웅 · 전설 · 초월). 2026-12-05: 등급마다 다르게 (주 스탯과 같은 비율)")]
            public float[] values = new float[5];
            [Tooltip("등급별 강화 1번에 오르는 양")]
            public float[] steps = new float[5];
        }

        [Serializable]
        public class StatName
        {
            public EquipStat stat;
            public string label;
            [Tooltip("켜면 % (×100 해서 보여 줌), 끄면 +n")]
            public bool percent;
            [Tooltip("장비 점수 = 스탯 값 × 이 값의 합 ÷ 10 (비율 스탯은 0.03 = 3% 기준). 2026-12-05 Claude가 정함: 희귀 주 스탯이 칸마다 약 12점이 되게")]
            public float powerWeight;
        }

        [Header("칸 · 등급")]
        [Tooltip("순서 = EquipSlot (머리 · 무복 · 부적 · 신발 · 노리개)")]
        public SlotDef[] slots = Array.Empty<SlotDef>();
        [Tooltip("순서 = 일반 · 희귀 · 영웅 · 전설 · 초월")]
        public GradeDef[] grades = Array.Empty<GradeDef>();

        [Header("스탯")]
        [Tooltip("부 스탯 후보 (같은 확률, 한 장비 안에서 겹치지 않음)")]
        public SubDef[] subStats = Array.Empty<SubDef>();
        public StatName[] statNames = Array.Empty<StatName>();

        [Header("가방")]
        [Min(1)] public int bagSize = 200;

        [Header("강화")]
        [Min(0)] public int maxEnhance = 10;
        [Tooltip("n강으로 올릴 때 엽전 = 이 값 × n")]
        [Min(0)] public int enhanceCostPerLevel = 50;

        [Header("합성")]
        [Min(2)] public int synthCount = 3;
        [Tooltip("재료가 모두 이 강화 이상")]
        [Min(0)] public int synthMinEnhance = 5;
        [Tooltip("실패할 때마다 그 합성의 성공률 +")]
        [Range(0, 1)] public float synthFailBonus = 0.05f;

        [Header("분해")]
        [Tooltip("강화에 쓴 엽전 중 돌려주는 비율")]
        [Range(0, 1)] public float dismantleRefund = 0.5f;

        [Header("플레이 중 드랍")]
        [Tooltip("원귀 처치 때 장비가 떨어질 확률 (0.001 = 0.1%)")]
        [Range(0, 1)] public float dropChance = 0.001f;
        [Min(0)] public int dropMaxPerRun = 2;
        [Tooltip("떨어지는 장비 등급 비중 (일반 · 희귀 · 영웅 · 전설 · 초월)")]
        public float[] dropGradeWeights = { 85, 15, 0, 0, 0 };

        public int GradeCount => grades != null ? grades.Length : 0;

        public SlotDef SlotOf(int slot) => slots != null && slot >= 0 && slot < slots.Length ? slots[slot] : null;
        public GradeDef GradeOf(int grade) => grades != null && grade >= 0 && grade < grades.Length ? grades[grade] : null;

        public SubDef SubOf(EquipStat s)
        {
            if (subStats != null)
                foreach (var d in subStats)
                    if (d != null && d.stat == s) return d;
            return null;
        }

        public string ItemName(EquipItem item)
        {
            var g = GradeOf(item.grade);
            var s = SlotOf(item.slot);
            return $"{(g != null ? g.gradeName : "")} {(s != null ? s.itemName : "장비")}".Trim();
        }

        public Color GradeColor(int grade)
        {
            var g = GradeOf(grade);
            return g != null ? g.color : Color.gray;
        }

        /// <summary>n강으로 올리는 엽전</summary>
        public int EnhanceCost(int toLevel) => enhanceCostPerLevel * Mathf.Max(1, toLevel);

        /// <summary>비중 표에서 등급 하나를 뽑는다</summary>
        public static int RollWeighted(float[] weights)
        {
            if (weights == null || weights.Length == 0) return 0;
            float sum = 0f;
            foreach (float w in weights) sum += Mathf.Max(0f, w);
            if (sum <= 0f) return 0;
            float r = UnityEngine.Random.value * sum;
            for (int i = 0; i < weights.Length; i++)
            {
                r -= Mathf.Max(0f, weights[i]);
                if (r < 0f) return i;
            }
            return weights.Length - 1;
        }

        public string Label(EquipStat s)
        {
            if (statNames != null)
                foreach (var n in statNames)
                    if (n != null && n.stat == s) return n.label;
            return s.ToString();
        }

        public float PowerWeight(EquipStat s)
        {
            if (statNames != null)
                foreach (var n in statNames)
                    if (n != null && n.stat == s) return n.powerWeight;
            return 0f;
        }

        bool IsPercent(EquipStat s)
        {
            if (statNames != null)
                foreach (var n in statNames)
                    if (n != null && n.stat == s) return n.percent;
            return false;
        }

        /// <summary>스탯 값 글: +75 · +3% · +0.6%</summary>
        public string Format(EquipStat s, float v)
        {
            if (IsPercent(s)) return $"+{v * 100f:0.#}%";
            return s == EquipStat.Regen ? $"+{v:0.#}/초" : $"+{v:0.#}";
        }
    }
}
