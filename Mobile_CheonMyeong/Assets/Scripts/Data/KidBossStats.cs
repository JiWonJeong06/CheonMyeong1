using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 어린 억쇠 (5웨이브 중간 보스) 수치. PC 천명 KidBossStats 그대로, 체력만 절반 (싱글). 체력·피해는 ×10 (성장 개편 2026-12-04).
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Kid Boss Stats", fileName = "KidBossStats")]
    public class KidBossStats : ScriptableObject
    {
        public string displayName = "어린 억쇠";
        public float maxHealth = 17500f; // 2026-12-05 ×2, 숫자 ×0.5
        public float moveSpeed = 4f; // 2026-12-05 2.67 → 4 (작고 빠르게)

        [Header("기본 공격 · 빗자루 후려치기")]
        public float basicRange = 2.5f; // 2026-12-05 1.5 → 2.5
        public float basicArcDegrees = 120f;
        public float basicDamage = 90f; // 2026-12-05 ×1.5, 숫자 ×0.5
        public float basicCooldown = 0.9f; // 2026-12-05 1.8 → 0.9
        public float basicKnockback = 1f;
        public float basicWindup = 0.4f; // 0.55 → 0.4
        public float basicRecovery = 0.2f; // 0.3 → 0.2

        [Header("배지기 (작게)")]
        public float grabWindupSeconds = 0.7f; // 1 → 0.7
        public float grabRange = 2.5f; // 1.5 → 2.5
        public float grabThrowMultiplier = 2f;
        public float grabRotations = 0.5f;
        public float grabSuppressSeconds = 2f;
        public float grabThrowDamage = 112.5f; // ×1.5, 숫자 ×0.5
        public float grabCooldown = 14f; // 20 → 14
        public float grabFirstCooldown = 10f;
        public float grabSecondsPerTurn = 0.6f;
        public float grabHoldRadius = 1f;

        [Header("빗자루 비행")]
        public float flySeconds = 4f;
        public int flyTurns = 3;
        public float flyWarnSeconds = 0.6f;
        public float flyArrowWidth = 1.5f;
        public float flyArrowLength = 8f; // 6 → 8
        public float flyZigzagDegrees = 35f;
        public float flyContactDamage = 105f; // ×1.5, 숫자 ×0.5
        public float flyKnockback = 2f;
        public float flyHitRadius = 0.6f;
        public float dustSeconds = 2f;
        public float dustSlow = 0.2f;
        public float dustRadius = 0.45f;
        public float flyRestSeconds = 1f;
        public float flyCooldown = 12f; // 18 → 12
        public float flyFirstCooldown = 6f;

        [Header("빗자루 회오리")]
        public int tornadoCount = 3;
        public float tornadoSpreadDegrees = 25f;
        public float tornadoWarnSeconds = 1f;
        public float tornadoDistance = 8f; // 6 → 8
        public float tornadoSpeed = 7f; // 5 → 7
        public float tornadoHitRadius = 0.6f;
        public float tornadoDamage = 75f; // ×1.5, 숫자 ×0.5
        public float tornadoKnockback = 2f;
        public float tornadoCooldown = 8f; // 12 → 8
        public float tornadoFirstCooldown = 4f;

        [Header("높이 뛰기 (멀어지면 뛰어와 내려찍기, 2026-12-05)")]
        public float leapTriggerDistance = 7f;
        public float leapFirstCooldown = 3f;
        public float leapCooldown = 6f;
        public float leapCrouchSeconds = 0.3f;
        public float leapAirSeconds = 0.8f;
        public float leapHeight = 2.5f;
        public float leapRadius = 2.5f;
        public float leapDamage = 135f;
        public float leapKnockback = 2f;
        public float leapShake = 0.2f;
        public float leapRecovery = 0.35f;

        [Header("판단")]
        [Tooltip("회오리 · 비행은 플레이어가 이보다 멀 때 (가까우면 후려치기 · 배지기)")]
        public float rangedSkillMinDistance = 3f;
        [Tooltip("좋은 때가 안 와도 쿨이 이만큼 지나면 그냥 쓴다 (초)")]
        public float skillOverdueSeconds = 8f;

        [Header("결과")]
        [Tooltip("쫓아내면 주는 영혼")]
        public int defeatSoul = 125;
        [Tooltip("쫓아내면 주는 엽전")]
        public int defeatGold = 20;
        [Tooltip("못 쫓아내면 쌓이는 원한 (PC 250의 절반)")]
        public int failGrudge = 125;
    }
}
