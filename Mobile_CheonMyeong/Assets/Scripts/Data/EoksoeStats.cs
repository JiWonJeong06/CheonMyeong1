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
        [Tooltip("체력 1칸 (PC 2,000의 절반 ×10 × 3칸 = 30,000)")]
        public float healthPerBar = 10000f;
        public int bars = 3;
        [Tooltip("원한 단계별 체력 배율")]
        public float[] healthByStage = { 1f, 1.5f, 2f, 4f };
        public float moveSpeed = 2.5f;

        [Header("기본 공격 · 방망이")]
        public float[] basicDamage = { 150f, 200f, 250f, 350f };
        public float[] basicCooldown = { 2f, 1.8f, 1.6f, 1.2f };
        public float basicRange = 2f;
        public float basicArcDegrees = 120f;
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
        public float goldScatterRadius = 6f;
        public float goldFirstCooldown = 18f;
        public float goldCooldown = 30f;

        [Header("배지기")]
        public float[] grabRotations = { 0.5f, 2f, 3f, 6f };
        public float[] grabSuppressSeconds = { 3f, 3f, 4f, 5f };
        public float[] grabSlamDamage = { 200f, 250f, 450f, 900f };
        public float grabRange = 2f;
        public float grabThrowMultiplier = 2f;
        public float grabSecondsPerTurn = 0.6f;
        public float grabHoldRadius = 0.9f;
        public float grabFirstCooldown = 14f;
        public float grabCooldown = 22f;
        public float grabWindupSeconds = 0.65f;

        [Header("정신병 (결계)")]
        [Tooltip("결계 안 억쇠 피해 증가 (+40% = 0.4)")]
        public float[] mentalDamageBonus = { 0.4f, 0.5f, 0.6f, 1f };
        public float mentalFirstCooldown = 10f;
        public float[] mentalCooldown = { 84f, 66f, 48f, 18f };
        public float mentalDuration = 8f;
        public float mentalRealmRadius = 4f;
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
        public float[] quakeDamage = { 300f, 350f, 450f, 600f };
        public int[] quakeRepeats = { 1, 1, 2, 3 };
        public float[] quakeCooldown = { 20f, 17f, 14f, 10f };
        public float quakeFirstCooldown = 25f;
        public float quakeOuterRadius = 4f;
        public float quakeInnerRadius = 1.5f;
        public int maxPits = 6;
    }
}
