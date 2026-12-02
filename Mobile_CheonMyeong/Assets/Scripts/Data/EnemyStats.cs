using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 원귀 기본 스탯. Assets/Data/Enemies 의 에셋을 Inspector에서 고친다.
    /// 값은 PC 천명 Unity 데이터 그대로 (맵 기준 유닛).
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Enemy Stats", fileName = "EnemyStats")]
    public class EnemyStats : ScriptableObject
    {
        public string displayName = "몽달귀";
        [Min(1)] public float maxHealth = 18f;
        [Tooltip("이동 속도 (유닛/초)")]
        [Min(0)] public float moveSpeed = 2.5f;
        [Tooltip("플레이어에 닿았을 때 주는 피해")]
        [Min(0)] public float contactDamage = 5f;
        [Tooltip("닿은 상태에서 피해를 주는 간격 (초)")]
        [Min(0.05f)] public float contactDamageInterval = 1f;
        [Tooltip("죽는 애니메이션 시간 (초). 끝나면 영혼을 떨군다")]
        [Min(0)] public float deathDuration = 0.83f;
        [Tooltip("떨구는 영혼 (경험치)")]
        [Min(0)] public int expReward = 1;
        [Tooltip("웨이브가 끝날 때 남아 있으면 쌓이는 원한")]
        [Min(0)] public int grudgeWeight = 1;
    }
}
