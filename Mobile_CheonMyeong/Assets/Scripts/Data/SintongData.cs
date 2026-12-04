using System;
using UnityEngine;

namespace CheonMyeong
{
    public enum SintongKind
    {
        Attack, // 공격 신통력: 1~5단계 + 6번째로 고르면 각성
        Stat,   // 스탯 신통력: 1~5단계, 각성 없음
    }

    /// <summary>공격 신통력 동작 (코드가 하나씩 있음)</summary>
    public enum SintongBehavior
    {
        None,
        FireCharm,  // 도깨비불 부적
        Bells,      // 오방 방울
        Bird,       // 솟대 새
        Millstone,  // 맷돌
        Fan,        // 돌아오는 부채
        Lightning,  // 벽력
        Rope,       // 금줄 결계
        Jegi,       // 제기
        Rocket,     // 신기전
        // 캐릭터 전용
        SwordDance,   // 하영 검무
        SevenSwords,  // 하영 칠성 검비
        BindCharm,    // 한주원 결박부
        WardCharm,    // 한주원 벽사부
        IronCharge,   // 박규혁 철기 돌격
        GroundSlam,   // 박규혁 땅 찍기
        KnifeBounce,  // 이아라 신칼 튕기기
        KnifePlant,   // 이아라 신칼 꽂기
        WhistleArrow, // 최환조 효시
        ArrowRain,    // 최환조 화살비
        FullMoon,     // 신지현 만월 베기
        Whirl,        // 신지현 휘몰이
        HuntGeneral,  // 임훈 적장 사냥
        SpearSweep,   // 임훈 창 휘두르기
        PetalDance,   // 심여레 꽃잎 춤
        WindWall,     // 심여레 바람벽
    }

    /// <summary>스탯 신통력이 올리는 것</summary>
    public enum SintongStat
    {
        AttackPower,     // 공격력 +비율 (공격 신통력 피해도 같이)
        AttackSpeed,     // 공격 속도 +비율 (기본 공격에만)
        MoveSpeed,       // 이동 속도 +비율
        MaxHealth,       // 최대 체력 +비율
        Defense,         // 방어력 +수치
        Regen,           // 초당 최대 체력의 비율만큼 회복
        CritChance,      // 치명타 확률 +
        CritDamage,      // 치명타 피해 배율 +
        PickupRange,     // 줍는 거리 +비율
        SoulGain,        // 영혼 획득량 +비율
        Cooldown,        // 재사용 대기 -비율
        Area,            // 효과 범위 +비율
        Duration,        // 지속 시간 +비율
        ProjectileCount, // 던지는 공격 신통력 수 +
    }

    /// <summary>
    /// 공격 신통력 한 단계 값. 칸마다 뜻은 신통력에 따라 조금 다르다 (각 신통력 에셋의 설명 참고).
    /// 피해 = 캐릭터 공격력의 비율 (0.3 = 30%), 거리 = 칸(유닛), 시간 = 초.
    /// </summary>
    [Serializable]
    public struct SintongLevel
    {
        [Tooltip("재사용 대기 (초)")] public float cooldown;
        [Tooltip("피해 (공격력의 비율)")] public float damage;
        [Tooltip("개수 (던지는 수 · 방울 수 · 새 수 · 벼락 수)")] public int count;
        [Tooltip("범위 반지름 (칸)")] public float radius;
        [Tooltip("지속 시간 (초)")] public float duration;
        [Tooltip("피해 간격 · 쏘는 간격 (초)")] public float interval;
        [Tooltip("두 번째 개수 (튕기는 수 · 연쇄 수 · 갈래 수 · 배수)")] public int subCount;
        [Tooltip("각성 · 추가 피해 (공격력의 비율)")] public float bonusDamage;
        [Tooltip("각성 · 추가 범위 반지름 (칸)")] public float bonusRadius;
        [Tooltip("기절 · 묶기 시간 (초)")] public float control;
        [Tooltip("느려짐 (0.2 = 이동 속도 -20%)")] public float slow;
        [Tooltip("밀어내는 거리 (칸)")] public float push;
        [Tooltip("피해 최소 (연쇄로 줄어드는 피해의 하한, 공격력의 비율)")] public float minDamage;
    }

    /// <summary>
    /// 신통력 하나 (인게임 레벨업 카드). Assets/Data/Sintong 의 에셋을 Inspector에서 고친다.
    /// 수치는 성장 개편 문서(docs/천명_성장개편_v1.md) 「신통력」 임시값. 문서에 없는 세부값(거리·속도 등)은 Claude가 정한 값.
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Sintong", fileName = "Sintong")]
    public class SintongData : ScriptableObject
    {
        public string displayName = "신통력";
        public Sprite icon;
        [Tooltip("단계별 카드 설명. 공격: 1~5단계 + 각성(6), 스탯: 1~5단계")]
        [TextArea] public string[] levelDescriptions = Array.Empty<string>();
        public SintongKind kind = SintongKind.Attack;
        [Tooltip("이 캐릭터만 얻는 전용 신통력이면 캐릭터 id (비우면 공통)")]
        public string ownerCharacterId = "";

        [Header("스탯 신통력")]
        public SintongStat stat;
        [Tooltip("한 단계마다 오르는 양 (비율 0.08 = 8%, 방어력은 수치, 투사체 수는 개수)")]
        public float perLevel = 0.08f;
        [Min(1)] public int statMaxLevel = 5;

        [Header("공격 신통력")]
        public SintongBehavior behavior;
        [Tooltip("「투사체 수」 스탯 신통력의 영향을 받는지")]
        public bool usesProjectileCount;
        [Tooltip("1~5단계 + 각성(6번째) 값")]
        public SintongLevel[] levels = Array.Empty<SintongLevel>();

        [Header("동작 세부 (Claude가 정한 값)")]
        [Tooltip("노리는 거리 · 던지는 거리 (칸)")] public float range = 5f;
        [Tooltip("날아가는 속도 (칸/초) · 방울 도는 속도 (도/초)")] public float speed = 8f;
        [Tooltip("물건이 원귀에 닿는 판정 반지름 (칸)")] public float hitRadius = 0.35f;
        [Tooltip("흩어지는 반지름 · 연쇄 거리 · 도는 반지름 · 부채꼴 각도 (신통력마다 설명)")] public float spread = 1.5f;
        [Tooltip("보스에게 주는 피해 배율 (적장 사냥 0.6)")] public float bossDamageMultiplier = 1f;
        [Tooltip("그림 크기 배율")] public float spriteScale = 1f;
        [Tooltip("보이는 그림 (부적 · 방울 · 새 · 맷돌 · 부채 · 제기 · 신기전 · 금줄 고리)")] public Sprite sprite;
        [Tooltip("두 번째 그림 (장판 · 깃털 · 예고 그림자 · 벼락)")] public Sprite sprite2;
        [Tooltip("터지는 그림")] public Sprite burstSprite;

        public int MaxLevel => kind == SintongKind.Attack ? levels.Length : statMaxLevel;

        public SintongLevel Level(int level) =>
            levels.Length == 0 ? default : levels[Mathf.Clamp(level - 1, 0, levels.Length - 1)];

        public string Description(int level) =>
            levelDescriptions != null && levelDescriptions.Length > 0
                ? levelDescriptions[Mathf.Clamp(level - 1, 0, levelDescriptions.Length - 1)] : "";
    }
}
