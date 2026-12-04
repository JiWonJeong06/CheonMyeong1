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
        public float maxHealth = 17500f;
        public float moveSpeed = 2.6666667f;

        [Header("기본 공격 · 빗자루 후려치기")]
        public float basicRange = 1.5f;
        public float basicArcDegrees = 120f;
        public float basicDamage = 120f;
        public float basicCooldown = 1.8f;
        public float basicKnockback = 1f;
        public float basicWindup = 0.55f;
        public float basicRecovery = 0.3f;

        [Header("배지기 (작게)")]
        public float grabWindupSeconds = 1f;
        public float grabRange = 1.5f;
        public float grabThrowMultiplier = 2f;
        public float grabRotations = 0.5f;
        public float grabSuppressSeconds = 2f;
        public float grabThrowDamage = 150f;
        public float grabCooldown = 20f;
        public float grabFirstCooldown = 10f;
        public float grabSecondsPerTurn = 0.6f;
        public float grabHoldRadius = 0.55f;

        [Header("빗자루 비행")]
        public float flySeconds = 4f;
        public int flyTurns = 3;
        public float flyWarnSeconds = 0.6f;
        public float flyArrowWidth = 1.5f;
        public float flyArrowLength = 6f;
        public float flyZigzagDegrees = 35f;
        public float flyContactDamage = 140f;
        public float flyKnockback = 2f;
        public float flyHitRadius = 0.6f;
        public float dustSeconds = 2f;
        public float dustSlow = 0.2f;
        public float dustRadius = 0.45f;
        public float flyRestSeconds = 1f;
        public float flyCooldown = 18f;
        public float flyFirstCooldown = 6f;

        [Header("빗자루 회오리")]
        public int tornadoCount = 3;
        public float tornadoSpreadDegrees = 25f;
        public float tornadoWarnSeconds = 1f;
        public float tornadoDistance = 6f;
        public float tornadoSpeed = 5f;
        public float tornadoHitRadius = 0.6f;
        public float tornadoDamage = 100f;
        public float tornadoKnockback = 2f;
        public float tornadoCooldown = 12f;
        public float tornadoFirstCooldown = 4f;

        [Header("결과")]
        [Tooltip("쫓아내면 주는 영혼")]
        public int defeatSoul = 125;
        [Tooltip("쫓아내면 주는 엽전")]
        public int defeatGold = 20;
        [Tooltip("못 쫓아내면 쌓이는 원한 (PC 250의 절반)")]
        public int failGrudge = 125;
    }
}
