using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>신내림 캐릭터별 칸(기본 · 택1 A · 택1 B · 각성)의 효과 종류</summary>
    public enum SinnaerimEffectKind
    {
        None,
        // ───── 스탯 (amount) ─────
        AttackPower,        // 공격력 +비율
        MaxHealth,          // 최대 체력 +비율
        MoveSpeed,          // 이동 속도 +비율
        AttackSpeed,        // 공격 속도 +비율
        CritChance,         // 치명타 확률 +
        CritDamage,         // 치명타 피해 배율 +
        SoulGain,           // 영혼 획득량 +비율
        AttackRangeFlat,    // 사거리 +칸
        AttackRangePercent, // 공격 범위(사거리) +비율
        // ───── 고유 패시브 · 특수 ─────
        PassiveThreshold,   // 박규혁: 패시브 발동 체력 기준 +amount (0.15 = 50% → 65%)
        PassiveDamage,      // 이아라: 패시브 피해 +amount
        KalbaramBoost,      // 하영: 칼바람 피해 +amount, 쏠 때 치명타가 뜨면 하나 더 (각도 차 = range°)
        MarkExtend,         // 한주원: 낙인 시간 +seconds, 낙인 걸린 원귀가 죽으면 둘레(radius) 폭발 amount
        HitShockwave,       // 박규혁: 맞을 때 chance 확률로 둘레(radius) 충격파 amount
        BasicBounce,        // 이아라: 기본 공격이 range 칸 안 다른 원귀로 count번 튕김
        PierceRamp,         // 최환조: 기본 공격 화살이 꿰뚫을 때마다 피해 +amount
        HealHaste,          // 신지현: 패시브로 회복될 때 seconds 동안 공격 속도 +amount
        EliteStack,         // 임훈: 보스·중형을 때릴 때마다 공격력 +amount (최대 count번, seconds 안 때리면 사라짐)
        SoulPetalBurst,     // 심여레: 영혼을 주울 때 chance 확률로 둘레(radius) 꽃잎 폭발 amount
        // ───── 각성 (interval마다 자동, 박규혁은 조건) ─────
        AwakenSlash,        // 하영: 앞쪽 range칸 일섬 amount (폭 radius), 맞은 원귀 seconds 동안 slow만큼 느려짐 (보스 포함)
        AwakenCharms,       // 한주원: range 안 원귀 최대 count마리에 부적 amount + 낙인 바로
        AwakenLastStand,    // 박규혁: 체력이 amount2 아래로 떨어지면 seconds 무적 + 둘레(radius) 충격 amount + 밀어냄 range (cooldown에 한 번)
        AwakenKnifeOrbit,   // 이아라: 신칼 count자루가 seconds 동안 둘레(radius)를 돌며 interval마다 amount
        AwakenGiantArrow,   // 최환조: range칸 날아가는 큰 화살 amount (폭 radius, 속도 = interval 칸/초), 꿰뚫는 수 제한 없음
        AwakenFrenzy,       // 신지현: seconds 동안 공격 속도 +amount, 둘레(radius) 칼바람 interval마다 amount2
        AwakenThrust,       // 임훈: 앞쪽 range칸 꿰뚫는 찌르기 amount (폭 radius)
        AwakenPetalStorm,   // 심여레: 화면 안 모든 원귀 amount + seconds 동안 slow만큼 느려짐
    }

    /// <summary>신내림 칸 하나의 효과. 칸마다 쓰는 값이 다르다 (SinnaerimEffectKind 설명 참고). 피해 = 공격력의 비율.</summary>
    [Serializable]
    public class SinnaerimEffect
    {
        public SinnaerimEffectKind kind;
        public float amount;
        public float amount2;
        [Range(0, 1)] public float chance;
        [Tooltip("반지름 · 폭 (칸)")] public float radius;
        [Tooltip("거리 (칸) · 각도")] public float range;
        [Tooltip("시간 (초)")] public float seconds;
        [Tooltip("간격 (초)")] public float interval;
        public int count;
        [Tooltip("느려짐 (0.5 = 이동 속도 -50%)")] public float slow;
        [Tooltip("다시 쓰기까지 (초)")] public float cooldown;
        [Tooltip("그림 (각성 등)")] public Sprite sprite;
        [Tooltip("그림 크기 배율")] public float spriteScale = 1f;
    }
}
