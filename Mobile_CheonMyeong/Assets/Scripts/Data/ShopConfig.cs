using System;
using UnityEngine;

namespace CheonMyeong
{
    public enum RewardKind { Yeopjeon, Diamond, Ohsaekcheon, Equipment }

    /// <summary>보상 하나 (출석 등). 다이아는 무료 다이아로 들어간다. 장비는 칸 무작위 + 정한 등급.</summary>
    [Serializable]
    public class RewardItem
    {
        public RewardKind kind;
        [Min(1)] public int amount = 1;
        [Tooltip("장비일 때 등급 (0 일반 · 1 희귀 · 2 영웅 · 3 전설 · 4 초월)")]
        [Range(0, 4)] public int grade;
    }

    /// <summary>
    /// 상점 · 출석 값. Assets/Data/Growth/Shop.asset 에서 고친다.
    /// 뽑기 · 다이아 묶음(인앱 결제) · 광고 보기는 아직 없다 (수익 모델 · 대상 연령을 정한 뒤, 정지원 확인 뒤 연결).
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Shop Config", fileName = "Shop")]
    public class ShopConfig : ScriptableObject
    {
        [Header("오색천 (다이아로 사기)")]
        [Min(0)] public int ohsaekcheonPrice = 50;
        [Tooltip("하루에 살 수 있는 개수 (기기 날짜 기준, 자정에 다시 채워짐)")]
        [Min(0)] public int ohsaekcheonDailyLimit = 3;

        [Header("월간 출석 (매달 1일에 처음부터, 하루 한 칸)")]
        [Tooltip("1일째부터 차례로. 칸 수 = 한 달에 받을 수 있는 날 수")]
        public RewardItem[] attendance;

        public int AttendanceDays => attendance != null ? attendance.Length : 0;
    }
}
