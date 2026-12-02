using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 캐릭터 기본 스탯. Assets/Data/Characters 의 에셋을 Inspector에서 고친다.
    /// 값은 PC 천명 Unity 데이터 그대로. 거리·속도 단위는 맵 기준 유닛 (맵 타일 1칸 = 1유닛 = 64px).
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Character Stats", fileName = "CharacterStats")]
    public class CharacterStats : ScriptableObject
    {
        [Header("기본")]
        public string displayName = "하영";
        [Min(1)] public float maxHealth = 150f;
        [Tooltip("이동 속도 (유닛/초, 1유닛 = 64px)")]
        [Min(0)] public float moveSpeed = 5f;

        [Header("공격")]
        [Min(0)] public float attackPower = 20f;
        [Tooltip("초당 공격 횟수")]
        [Min(0.01f)] public float attacksPerSecond = 0.8f;
        [Tooltip("근접: 베는 거리 / 원거리: 적을 찾는 거리 (유닛)")]
        [Min(0)] public float attackRange = 2f;
        [Tooltip("근접 베기 부채꼴 각도")]
        [Range(1, 360)] public float attackArcDegrees = 90f;
        [Range(0, 1)] public float critChance = 0.05f;
        [Min(1)] public float critMultiplier = 1.5f;

        [Header("공격 애니메이션")]
        [Tooltip("공격 애니메이션 프레임 수")]
        [Min(1)] public int atkFrameCount = 9;
        [Tooltip("몇 번째 프레임에서 피해를 주는지 (1부터)")]
        [Min(1)] public int hitFrame = 7;

        [Header("줍기")]
        [Tooltip("영혼을 줍는 거리 (유닛)")]
        [Min(0)] public float pickupRadius = 0.55f;
    }
}
