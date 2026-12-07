using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 억쇠 (최종전) 수치. PC 천명 BossStats 그대로, 체력만 절반 (싱글). 체력·피해는 ×10 (성장 개편 2026-12-04). 배열은 원한 단계 [맑음, 짙음, 한, 폭주].
    /// PC 데이터에 없는 땅 꺼짐·원귀 부르기 수치는 기획서 9장 값 (원귀 수는 절반).
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Eoksoe Stats", fileName = "EoksoeStats")]
    public class EoksoeStats : ScriptableObject
    {
        public string displayName = "억쇠";
        [Tooltip("체력 1칸 (PC 2,000의 절반 ×10 = 10,000 → 2026-12-05 ×2 = 20,000, 3칸 = 60,000)")]
        public float healthPerBar = 10000f;
        public int bars = 3;
        [Tooltip("원한 단계별 체력 배율")]
        public float[] healthByStage = { 1f, 1.5f, 2f, 4f };
        public float moveSpeed = 2.5f;

        [Header("기본 공격 · 방망이")]
        public float[] basicDamage = { 112.5f, 150f, 187.5f, 262.5f }; // 2026-12-05 ×1.5, 숫자 ×0.5
        public float[] basicCooldown = { 2f, 1.8f, 1.6f, 1.2f };
        public float basicRange = 6f;  // 2026-12-05 범위 키움 (사용자) 2 → 6
        public float basicArcDegrees = 150f;  // 2026-12-05 범위 키움 (사용자) 120 → 150
        public float basicWindup = 0.41f;
        public float basicRecovery = 0.35f;

        [Header("금 나와라 뚝딱 (엽전: 동·은·금)")]
        public int[] goldCoinCount = { 5, 10, 15, 50 };
        public int[] goldTypeWeights = { 6, 3, 1 };
        public int[] goldCoinValue = { 1, 20, 30 };
        public float[] goldCoinDamageRatio = { 0.01f, 0.02f, 0.05f };
        public float[] goldCoinSlow = { 0.02f, 0.03f, 0.05f };
        public float goldSlowCap = 0.5f;
        public float goldFlightSeconds = 0.6f;
        [Tooltip("엽전이 떨어지는 범위 (보스 둘레 반지름, 유닛)")]
        public float goldScatterRadius = 8f;  // 2026-12-05 범위 키움 (사용자) 6 → 8
        public float goldFirstCooldown = 18f;
        public float goldCooldown = 30f;

        [Header("배지기")]
        public float[] grabRotations = { 0.5f, 2f, 3f, 6f };
        public float[] grabSuppressSeconds = { 3f, 3f, 4f, 5f };
        public float[] grabSlamDamage = { 150f, 187.5f, 337.5f, 675f }; // 2026-12-05 ×1.5, 숫자 ×0.5
        public float grabRange = 5f;  // 2026-12-05 범위 키움 (사용자) 2 → 5
        public float grabThrowMultiplier = 2f;
        public float grabSecondsPerTurn = 0.6f;
        public float grabHoldRadius = 1.6f; // 몸(반지름 1.05) 바로 밖
        public float grabFirstCooldown = 14f;
        public float grabCooldown = 22f;
        public float grabWindupSeconds = 0.65f;

        [Header("정신병 (결계)")]
        [Tooltip("결계 안 억쇠 피해 증가 (+40% = 0.4)")]
        public float[] mentalDamageBonus = { 0.4f, 0.5f, 0.6f, 1f };
        public float mentalFirstCooldown = 10f;
        public float[] mentalCooldown = { 84f, 66f, 48f, 18f };
        public float mentalDuration = 8f;
        public float mentalRealmRadius = 6f;  // 2026-12-05 범위 키움 (사용자) 4 → 6
        public float mentalWindupSeconds = 0.88f;

        [Header("원귀 부르기")]
        [Tooltip("불러내는 원귀 수 (기획서 20·30·45·80의 절반)")]
        public int[] summonCount = { 10, 15, 23, 40 };
        [Tooltip("중형(아귀·역귀) 섞임 비율")]
        public float[] summonEliteRatio = { 0f, 0f, 0.2f, 0.3f };
        public float[] summonCooldown = { 30f, 26f, 22f, 15f };
        public float summonFirstCooldown = 20f;
        public float summonRadius = 6f;
        public float summonPoseSeconds = 1.2f;

        [Header("땅 꺼짐")]
        public float[] quakeWarnSeconds = { 1.5f, 1.4f, 1.3f, 1f };
        public float[] quakeDamage = { 225f, 262.5f, 337.5f, 450f }; // 2026-12-05 ×1.5, 숫자 ×0.5
        public int[] quakeRepeats = { 1, 1, 2, 3 };
        public float[] quakeCooldown = { 20f, 17f, 14f, 10f };
        public float quakeFirstCooldown = 25f;
        public float quakeOuterRadius = 6f;  // 2026-12-05 범위 키움 (사용자) 4 → 6
        public float quakeInnerRadius = 2f;  // 2026-12-05 범위 키움 (사용자) 1.5 → 2
        public int maxPits = 6;

        [Header("높이 뛰기 (멀어지면 뛰어와 내려찍기, 2026-12-05)")]
        [Tooltip("플레이어가 이보다 멀면 뛴다 (유닛)")]
        public float leapTriggerDistance = 8f;
        public float leapFirstCooldown = 6f;
        public float leapCooldown = 9f;
        [Tooltip("뛰기 전 웅크리는 시간")]
        public float leapCrouchSeconds = 0.45f;
        [Tooltip("공중에 있는 시간 = 착지 예고 시간")]
        public float leapAirSeconds = 1.1f;
        public float leapHeight = 4f;
        [Tooltip("착지 피해 반지름")]
        public float leapRadius = 4f;
        public float[] leapDamage = { 225f, 262.5f, 337.5f, 450f };
        public float leapKnockback = 3f;
        public float leapShake = 0.35f;
        public float leapRecovery = 0.6f;

        [Header("판단 (스킬을 쓰기 좋은 때)")]
        [Tooltip("원귀 부르기: 플레이어 둘레(반지름 8)의 원귀가 이보다 적을 때만")]
        public int summonWhenEnemiesBelow = 12;
        [Tooltip("정신병: 플레이어가 이보다 멀거나, 체력이 아래 비율보다 낮을 때 (끌고 들어가 끝장내기)")]
        public float mentalWhenFartherThan = 6f;
        [Range(0, 1)] public float mentalWhenPlayerHealthBelow = 0.5f;
        [Tooltip("좋은 때가 안 와도 쿨이 이만큼 지나면 그냥 쓴다 (초)")]
        public float skillOverdueSeconds = 12f;
    }
}
