using UnityEngine;

namespace CheonMyeong
{
    public enum LevelUpStat
    {
        AttackPower,
        AttackSpeed,
        MoveSpeed,
    }

    /// <summary>
    /// 레벨업 선택지 하나 (임시). 신통력 개편 전까지 쓰는 단순 스탯 증가.
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Level Up Option", fileName = "LevelUpOption")]
    public class LevelUpOption : ScriptableObject
    {
        public string label = "공격력 +10%";
        [Tooltip("카드 아래 설명")]
        [TextArea] public string description = "";
        public LevelUpStat stat = LevelUpStat.AttackPower;
        [Tooltip("올리는 비율 (0.1 = +10%)")]
        public float amount = 0.1f;
    }
}
