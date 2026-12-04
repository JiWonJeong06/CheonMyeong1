using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 캐릭터 8명 목록 (이름·무기·해금 엽전·그림·설명·신내림 칸). PC 천명 CharacterCatalog 값을 그대로 옮겼다.
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Character Catalog", fileName = "CharacterCatalog")]
    public class CharacterCatalog : ScriptableObject
    {
        [Serializable]
        public class SinnaerimNode
        {
            public string nodeName;
            [Min(0)] public int cost;
            [Tooltip("효과 설명 (실제 값은 SinnaerimConfig · CharacterStats 「신내림」)")]
            [TextArea] public string selfEffect;
        }

        [Serializable]
        public class CharacterEntry
        {
            public string characterId;
            public string displayName;
            public string weaponCaption;
            [Tooltip("켜져 있으면 처음부터 보유")]
            public bool isUnlocked;
            [Tooltip("지금 게임에서 실제로 플레이할 수 있는지 (현재 하영만)")]
            public bool playable;
            public Sprite[] lobbyIdleFrames = Array.Empty<Sprite>();
            [Min(0.1f)] public float lobbyIdleFps = 8f;
            public Sprite[] lobbyWalkFrames = Array.Empty<Sprite>();
            [Min(0.1f)] public float lobbyWalkFps = 10f;
            public Sprite portrait;
            public string roleTags;
            [TextArea] public string basicAttackDescription;
            [Tooltip("고유 패시브 한 줄 요약")]
            [TextArea] public string passiveDescription;
            [Tooltip("고유 패시브 단계별 설명: 1단계(처음) · 2단계(영력 15) · 3단계(영력 30)")]
            [TextArea] public string[] passiveStageDescriptions = Array.Empty<string>();
            [Tooltip("날아가는 패시브 그림 (하영 칼바람, 원본 그림은 왼쪽을 향함)")]
            public Sprite passiveSprite;
            [Min(0)] public int unlockPrice;
            public string passiveName;
            public string[] exclusiveNames = Array.Empty<string>();
            [TextArea] public string[] exclusiveDescriptions = Array.Empty<string>();
            public string quote;
            public SinnaerimNode[] sinnaerim = Array.Empty<SinnaerimNode>();

            [Header("게임")]
            [Tooltip("이 캐릭터로 플레이할 때 쓰는 스탯")]
            public CharacterStats stats;
            [Tooltip("공격 동작 그림")]
            public Sprite[] atkFrames = Array.Empty<Sprite>();
            [Tooltip("쓰러짐 그림")]
            public Sprite[] dieFrames = Array.Empty<Sprite>();
            [Tooltip("근접 베기·찌르기 이펙트 (원본 그림은 왼쪽을 향함)")]
            public Sprite[] effectFrames = Array.Empty<Sprite>();
            [Tooltip("원거리 투사체 그림 (원본 그림은 왼쪽을 향함)")]
            public Sprite projectileSprite;
            [Tooltip("공격할 때 나는 소리 (음량 등은 SoundManager 목록에서)")]
            public AudioClip attackSound;
        }

        public CharacterEntry[] characters = Array.Empty<CharacterEntry>();

        [Tooltip("영력(캐릭터 레벨) 표")]
        public GrowthConfig growth;
        [Tooltip("신내림 공통 칸 값 · 각성 간격")]
        public SinnaerimConfig sinnaerimConfig;
        [Tooltip("장비 표")]
        public EquipmentConfig equipment;

        /// <summary>저장된 영력 레벨 (1부터)</summary>
        public int LevelOf(CharacterEntry c) =>
            c == null ? 1 : growth != null ? growth.ClampLevel(SaveData.Current.HeroLevel(c.characterId)) : 1;

        /// <summary>영력 레벨 + 장착한 장비를 반영한 스탯</summary>
        public HeroStatValues StatsOf(CharacterEntry c) =>
            HeroStatValues.Compute(c != null ? c.stats : null, growth, LevelOf(c), EquipOf(c));

        /// <summary>그 캐릭터가 낀 장비 스탯 합</summary>
        public EquipTotals EquipOf(CharacterEntry c) =>
            c != null ? EquipmentRules.TotalsOf(equipment, c.characterId) : default;

        /// <summary>지금 고른 캐릭터 (없으면 첫 캐릭터)</summary>
        public CharacterEntry Selected
        {
            get
            {
                var c = FindById(SaveData.Current.selectedCharacter);
                if (c == null || !IsOwned(c) || !c.playable)
                    c = characters.Length > 0 ? characters[0] : null;
                return c;
            }
        }

        public CharacterEntry FindById(string id)
        {
            foreach (var c in characters)
                if (c != null && c.characterId == id) return c;
            return null;
        }

        public bool IsOwned(CharacterEntry c) =>
            c != null && (c.isUnlocked || c.unlockPrice <= 0 || SaveData.Current.IsUnlocked(c.characterId));
    }

    /// <summary>
    /// 신내림 칸 규칙 (PC 천명 CharacterProgressStore와 같음).
    /// 칸 순서: 0 기본 · 1~2 선봉 · 3~4 수호 · 5~6 유격 (갈래 하나만) · 7 관문 · 8~9 택1 · 10 각성.
    /// </summary>
    public static class SinnaerimRules
    {
        public const int SlotCount = 11;
        public enum State { Open, Available, NeedsPrevious, BranchLocked }

        public static readonly string[] SlotNames =
            { "기본", "선봉 1", "선봉 2", "수호 1", "수호 2", "유격 1", "유격 2", "관문", "택1 A", "택1 B", "각성" };

        static bool Open(string id, int slot) => SaveData.Current.IsNodeOpen(id, slot);

        /// <summary>고른 갈래: 0 선봉 · 1 수호 · 2 유격 · -1 없음</summary>
        public static int BranchOf(string id)
        {
            if (Open(id, 1)) return 0;
            if (Open(id, 3)) return 1;
            if (Open(id, 5)) return 2;
            return -1;
        }

        static bool BranchComplete(string id)
        {
            int b = BranchOf(id);
            return b >= 0 && Open(id, 1 + b * 2) && Open(id, 2 + b * 2);
        }

        public static State StateOf(string id, int slot)
        {
            if (Open(id, slot)) return State.Open;
            switch (slot)
            {
                case 0: return State.Available;
                case 1: case 3: case 5:
                    if (BranchOf(id) >= 0) return State.BranchLocked;
                    return Open(id, 0) ? State.Available : State.NeedsPrevious;
                case 2: case 4: case 6:
                    if (BranchOf(id) >= 0 && !Open(id, slot - 1)) return State.BranchLocked;
                    return Open(id, slot - 1) ? State.Available : State.NeedsPrevious;
                case 7: return BranchComplete(id) ? State.Available : State.NeedsPrevious;
                case 8: case 9:
                    if (Open(id, slot == 8 ? 9 : 8)) return State.BranchLocked;
                    return Open(id, 7) ? State.Available : State.NeedsPrevious;
                case 10: return Open(id, 8) || Open(id, 9) ? State.Available : State.NeedsPrevious;
                default: return State.NeedsPrevious;
            }
        }
    }
}
