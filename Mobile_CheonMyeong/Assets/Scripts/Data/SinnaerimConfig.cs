using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 신내림 공통 칸 값 (8명 같음) + 각성 간격. Assets/Data/Growth/Sinnaerim.asset, CharacterCatalog에 연결.
    /// 칸 순서: 0 기본 · 1~2 선봉 · 3~4 수호 · 5~6 유격 · 7 관문 · 8~9 택1 · 10 각성 (SinnaerimRules).
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Sinnaerim Config", fileName = "Sinnaerim")]
    public class SinnaerimConfig : ScriptableObject
    {
        [Header("선봉")]
        [Tooltip("선봉 1: 최대 체력 +비율")] public float vanguardMaxHealth = 0.10f;
        [Tooltip("선봉 2: 방어력 +")] public float vanguardDefense = 10f;
        [Header("수호")]
        [Tooltip("수호 1: 초당 최대 체력의 비율만큼 재생")] public float guardRegen = 0.002f;
        [Tooltip("수호 2: 보호막 = 최대 체력 × 비율")] public float guardShieldRatio = 0.10f;
        [Tooltip("수호 2: 보호막을 다시 채우는 간격 (초)")] public float guardShieldInterval = 25f;
        [Header("유격")]
        [Tooltip("유격 1: 이동 속도 +비율")] public float scoutMoveSpeed = 0.08f;
        [Tooltip("유격 2: 공격 속도 +비율")] public float scoutAttackSpeed = 0.08f;
        [Header("관문 · 각성")]
        [Tooltip("관문: 판을 시작할 때 보여 주는 전용 신통력 카드 수")] [Min(1)] public int gateCardCount = 2;
        [Tooltip("각성이 자동으로 나가는 간격 (초)")] public float awakenInterval = 30f;
        [Tooltip("판을 시작하고 첫 각성까지 (초)")] public float awakenFirstDelay = 30f;
        [Tooltip("각성이 나갈 때 머리 위 글자 색")] public Color awakenTextColor = new Color(1f, 0.85f, 0.4f, 1f);
    }
}
