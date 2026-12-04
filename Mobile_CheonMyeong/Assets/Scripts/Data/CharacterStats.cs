using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>고유 패시브 종류 (캐릭터마다 하나)</summary>
    public enum PassiveKind
    {
        None,
        Wind,             // 하영: 기본 공격 N번마다 칼바람 (amount = 피해 비율)
        Mark,             // 한주원: 같은 원귀 N번 → 받는 피해 +amount, seconds 동안
        LowHealthDefense, // 박규혁: 체력이 threshold 이하 → 방어력 +amount
        HighHealthBonus,  // 이아라: 원귀 체력이 threshold 이상 → 피해 +amount
        Pierce,           // 최환조: 기본 화살이 N마리 꿰뚫음
        KillHeal,         // 신지현: 원귀 N마리 처치마다 최대 체력의 amount 회복
        EliteBonus,       // 임훈: 보스·중형에게 피해 +amount
        SoulHeal,         // 심여레: 영혼 줍는 거리 +amount, 영혼을 주울 때 최대 체력의 amount2 회복
    }

    public enum AttackStyle
    {
        MeleeSlash,   // 부채꼴로 베기 (하영·신지현)
        MeleeThrust,  // 좁고 길게 찌르기 (박규혁·임훈)
        Projectile,   // 투사체 (한주원·이아라·최환조·심여레)
    }

    /// <summary>
    /// 캐릭터 기본 스탯. Assets/Data/Characters 의 에셋을 Inspector에서 고친다.
    /// 값은 PC 천명 Unity 데이터 그대로, 체력·공격력만 ×10 (성장 개편 2026-12-04). 거리·속도 단위는 맵 기준 유닛 (맵 타일 1칸 = 1유닛 = 64px).
    /// 영력 레벨에 따른 상승은 GrowthConfig, 고유 패시브는 아래 「고유 패시브」(PlayerPassive가 씀).
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Character Stats", fileName = "CharacterStats")]
    public class CharacterStats : ScriptableObject
    {
        [Header("기본")]
        public string displayName = "하영";
        [Min(1)] public float maxHealth = 1500f;
        [Tooltip("방어력: 받는 피해 × 100 / (100 + 방어력). 50 → 약 33% 감소, 100 → 50% 감소")]
        [Min(0)] public float defense;
        [Tooltip("이동 속도 (유닛/초, 1유닛 = 64px)")]
        [Min(0)] public float moveSpeed = 5f;

        [Header("공격")]
        public AttackStyle attackStyle = AttackStyle.MeleeSlash;
        [Min(0)] public float attackPower = 200f;
        [Tooltip("초당 공격 횟수")]
        [Min(0.01f)] public float attacksPerSecond = 0.8f;
        [Tooltip("근접: 베는 거리 / 원거리: 적을 찾는 거리이자 투사체가 날아가는 거리 (유닛)")]
        [Min(0)] public float attackRange = 2f;
        [Tooltip("근접 베기 부채꼴 각도")]
        [Range(1, 360)] public float attackArcDegrees = 90f;
        [Tooltip("찌르기: 판정 폭 (유닛)")]
        [Min(0.05f)] public float attackNearWidth = 0.8f;
        [Tooltip("찌르기: 켜면 노린 적 쪽 한 줄만 맞힌다")]
        public bool singleTarget;
        [Tooltip("찌르기: 첫 적 뒤로 더 꿰뚫는 수")]
        [Min(0)] public int meleePierce;
        [Range(0, 1)] public float critChance = 0.05f;
        [Min(1)] public float critMultiplier = 1.5f;
        [Tooltip("맞은 원귀를 밀어내는 거리 (유닛)")]
        [Min(0)] public float knockback;

        [Header("투사체")]
        [Tooltip("한 번에 날리는 투사체 수")]
        [Min(1)] public int projectileCount = 1;
        [Min(0.1f)] public float projectileSpeed = 8f;
        [Tooltip("투사체마다 다른 적을 노리는 수 (한주원 3). 0이면 모두 같은 적 쪽으로 퍼져 날아감")]
        [Min(0)] public int autoTargets;
        [Tooltip("유도: 초당 꺾이는 각도. 0 이하면 유도 없음")]
        public float homingDegreesPerSecond;
        [Tooltip("투사체 하나가 꿰뚫는 적 수 (0 = 첫 적에서 사라짐, -1 = 끝까지 모두 꿰뚫음)")]
        [Min(-1)] public int projectilePierce;
        [Tooltip("그림이 도는 속도 (도/초)")]
        public float projectileSpinDegreesPerSecond;
        [Min(0.05f)] public float projectileRadius = 0.3f;
        [Min(0.1f)] public float projectileScale = 1f;

        [Header("공격 애니메이션")]
        [Tooltip("공격 애니메이션 프레임 수")]
        [Min(1)] public int atkFrameCount = 9;
        [Tooltip("몇 번째 프레임에서 피해를 주는지 (1부터)")]
        [Min(1)] public int hitFrame = 7;

        [Header("줍기")]
        [Tooltip("영혼을 줍는 거리 (유닛)")]
        [Min(0)] public float pickupRadius = 0.55f;

        [Header("영력 (캐릭터 레벨)")]
        [Tooltip("레벨이 오를 때 스탯이 오르는 방식 (Data/Growth/Growth.asset 의 표)")]
        public GrowthType growthType = GrowthType.MeleeMulti;

        [Serializable]
        public struct PassiveStage
        {
            [Tooltip("N (하영 N타 · 한주원 N번 · 최환조 N마리 · 신지현 N마리)")]
            public int count;
            [Tooltip("효과량 (피해·회복은 비율 0.6 = 60%, 박규혁은 방어력 수치, 심여레는 줍는 거리 +비율)")]
            public float amount;
            [Tooltip("두 번째 효과량 (심여레: 영혼 하나에 회복하는 최대 체력 비율)")]
            public float amount2;
            [Tooltip("체력 조건 (0.5 = 50%. 박규혁은 이하, 이아라는 이상)")]
            public float threshold;
            [Tooltip("지속 시간 (초, 한주원)")]
            public float seconds;
        }

        [Header("고유 패시브")]
        public PassiveKind passiveKind;
        [Tooltip("1단계(처음) · 2단계(영력 15) · 3단계(영력 30)")]
        public PassiveStage[] passiveStages = new PassiveStage[3];
        [Tooltip("칼바람처럼 날아가는 패시브: 거리 (유닛)")]
        [Min(0)] public float passiveShotRange = 4f;
        [Tooltip("날아가는 속도 (유닛/초)")]
        [Min(0.1f)] public float passiveShotSpeed = 10f;
        [Tooltip("맞는 판정 반지름 (유닛)")]
        [Min(0.05f)] public float passiveShotRadius = 0.5f;
        [Tooltip("그림 크기 배율")]
        [Min(0.05f)] public float passiveShotScale = 0.7f;

        [Header("신내림 (캐릭터별 칸, 성장 개편 4단계)")]
        [Tooltip("기본 칸")] public SinnaerimEffect sinBasic = new SinnaerimEffect();
        [Tooltip("택1 A")] public SinnaerimEffect sinChoiceA = new SinnaerimEffect();
        [Tooltip("택1 B")] public SinnaerimEffect sinChoiceB = new SinnaerimEffect();
        [Tooltip("각성 (30초마다 자동)")] public SinnaerimEffect sinAwaken = new SinnaerimEffect();

        public bool IsRanged => attackStyle == AttackStyle.Projectile;
    }
}
