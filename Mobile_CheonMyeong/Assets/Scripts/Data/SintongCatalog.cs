using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 신통력 목록과 칸 규칙 (공격 6칸 + 스탯 6칸, 카드 3장, 리롤 없음).
    /// Assets/Data/Sintong/SintongCatalog.asset 을 Game 씬 Player의 PlayerSintong에 연결한다.
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Sintong Catalog", fileName = "SintongCatalog")]
    public class SintongCatalog : ScriptableObject
    {
        [Tooltip("모든 신통력 (공통 + 캐릭터 전용). 전용은 그 캐릭터일 때만 카드에 나온다")]
        public SintongData[] all = Array.Empty<SintongData>();
        [Min(0)] public int attackSlots = 6;
        [Min(0)] public int statSlots = 6;
        [Tooltip("칸이 다 차고 고를 카드가 없을 때 레벨업하면 회복하는 최대 체력 비율")]
        [Range(0, 1)] public float fullHealRatio = 0.1f;
        [Tooltip("보스는 기절·묶기·멈춤 대신 같은 시간 동안 이만큼 느려진다 (0.3 = -30%)")]
        [Range(0, 1)] public float bossControlSlow = 0.3f;
    }
}
