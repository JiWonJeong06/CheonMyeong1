using UnityEngine;

namespace CheonMyeong
{
    public enum EliteSkill
    {
        None,
        Charge,     // 아귀: 돌진
        Submerge,   // 물귀신: 은신
        Throw,      // 역귀: 독 호리병
    }

    /// <summary>
    /// 원귀 기본 스탯. Assets/Data/Enemies 의 에셋을 Inspector에서 고친다.
    /// 값은 PC 천명 Unity 데이터 그대로 (맵 기준 유닛), 체력·피해만 ×10 (성장 개편 2026-12-04).
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Enemy Stats", fileName = "EnemyStats")]
    public class EnemyStats : ScriptableObject
    {
        public string displayName = "몽달귀";
        [Tooltip("크기 배율 (그림·충돌이 같이 커짐). 중형 원귀는 1.8")]
        [Min(0.25f)] public float visualScale = 1f;
        [Min(1)] public float maxHealth = 180f;
        [Tooltip("이동 속도 (유닛/초)")]
        [Min(0)] public float moveSpeed = 2.5f;
        [Tooltip("플레이어에 닿았을 때 주는 피해")]
        [Min(0)] public float contactDamage = 50f;
        [Tooltip("닿은 상태에서 피해를 주는 간격 (초)")]
        [Min(0.05f)] public float contactDamageInterval = 1f;
        [Tooltip("죽는 애니메이션 시간 (초). 끝나면 영혼을 떨군다")]
        [Min(0)] public float deathDuration = 0.83f;
        [Tooltip("떨구는 영혼 (경험치)")]
        [Min(0)] public int expReward = 1;
        [Tooltip("웨이브가 끝날 때 남아 있으면 쌓이는 원한")]
        [Min(0)] public int grudgeWeight = 1;

        [Header("엽전")]
        [Tooltip("엽전이 떨어질 때 개수")]
        [Min(0)] public int goldReward = 1;
        [Tooltip("엽전이 떨어질 확률 (0~1)")]
        [Range(0, 1)] public float goldDropChance = 0.02f;

        [Header("중형 원귀 스킬")]
        public EliteSkill skill = EliteSkill.None;
        [Tooltip("이 종류가 동시에 살아 있을 수 있는 최대 수 (0 = 제한 없음)")]
        [Min(0)] public int maxAlive;

        [Header("아귀: 돌진")]
        public float chargeDetectRange = 3f;
        public float chargeDistance = 3f;
        public float chargeWindup = 0.8f;
        public float chargeSeconds = 0.3f;
        public float chargeDamage = 180f;
        public float chargeKnockback = 1f;
        public float chargeWallStun = 1f;
        public float chargeCooldown = 30f;
        public float chargeFirstCooldown = 0f;

        [Header("물귀신: 은신")]
        [Tooltip("플레이어가 이 안에 오면 솟아오른다")]
        public float surfaceRange = 2.5f;
        [Tooltip("플레이어가 이 밖으로 나가면 다시 잠긴다")]
        public float submergeRange = 4f;

        [Header("역귀: 호리병")]
        public float throwRange = 6f;
        public float throwCooldown = 5f;
        public float throwWindup = 0.8f;
        public float throwSpeed = 6f;
        public float poisonDamage = 10f;
        public int poisonTicks = 5;
    }
}
