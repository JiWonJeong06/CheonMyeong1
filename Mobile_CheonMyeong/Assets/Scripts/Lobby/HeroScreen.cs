using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 "영웅" 화면: 위에 고른 영웅(도트 미리보기 · 이름 · 공격 방식 · 기본 공격 설명), 영력 Lv 바 · 전투력,
    /// 스탯 4칸(체력 · 공격력 · 초당 공격 · 방어력), 고유 패시브 칸(단계), 버튼(출전/해금 · 레벨업 · 신내림),
    /// 아래에 영웅 격자(가로 3칸씩 채우고 위아래로 스크롤, HeroGrid).
    /// 레벨업은 엽전(15·30레벨은 오색천도 함께)으로 영력을 올린다. 가격·상승량은 CharacterCatalog.growth 표.
    /// </summary>
    public class HeroScreen : MonoBehaviour
    {
        [SerializeField] CharacterCatalog catalog;

        [Header("영웅 격자 (HeroGrid/Content 아래 칸, 순서 = 캐릭터 목록 순서)")]
        [SerializeField] Button[] dexButtons;
        [Tooltip("칸 바탕 (고름·보유·미보유 색)")]
        [SerializeField] Image[] dexBackgrounds;
        [SerializeField] Image[] dexHeroImages;
        [SerializeField] TMP_Text[] dexNames;
        [SerializeField] TMP_Text[] dexStates;
        [Tooltip("왼쪽 위 Lv 표시 (보유한 영웅만)")]
        [SerializeField] GameObject[] dexBadges;
        [Tooltip("Lv 표시 글자 (영력 레벨)")]
        [SerializeField] TMP_Text[] dexBadgeTexts;

        [Header("고른 영웅")]
        [SerializeField] FrameLoop preview;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text attackTypeText;
        [SerializeField] TMP_Text attackDescText;
        [Tooltip("체력 · 공격력 · 초당 공격 · 방어력")]
        [SerializeField] TMP_Text[] statValues;

        [Header("영력 · 전투력")]
        [SerializeField] TMP_Text levelText;
        [Tooltip("영력 바 채움 (오른쪽 끝 Anchor를 레벨만큼 옮긴다)")]
        [SerializeField] RectTransform levelFill;
        [SerializeField] TMP_Text powerText;

        [Header("고유 패시브")]
        [SerializeField] TMP_Text passiveNameText;
        [Tooltip("지금 단계 · 다음 단계 레벨")]
        [SerializeField] TMP_Text passiveStageText;
        [SerializeField] TMP_Text passiveDescText;

        [Header("버튼")]
        [Tooltip("출전 (미보유면 엽전 해금)")]
        [SerializeField] Button deployButton;
        [SerializeField] TMP_Text deployLabel;
        [Tooltip("영력 레벨업 (엽전, 15·30레벨은 오색천도)")]
        [SerializeField] Button levelUpButton;
        [SerializeField] TMP_Text levelUpLabel;
        [SerializeField] Button skillTreeButton;
        [SerializeField] SkillTreeScreen skillTreeScreen;

        [Header("색")]
        [SerializeField] Color selectedColor = new Color(0.45f, 0.13f, 0.18f, 1f);
        [SerializeField] Color normalColor = new Color(0.173f, 0.173f, 0.22f, 1f);
        [SerializeField] Color lockedColor = new Color(0.11f, 0.11f, 0.14f, 1f);
        [Tooltip("미보유 영웅 도트에 곱하는 색")]
        [SerializeField] Color lockedHeroTint = new Color(0.35f, 0.35f, 0.4f, 1f);

        int _index;

        void Awake()
        {
            for (int i = 0; dexButtons != null && i < dexButtons.Length; i++)
            {
                int k = i;
                if (dexButtons[i] != null) dexButtons[i].onClick.AddListener(() => Select(k));
            }
            if (deployButton != null) deployButton.onClick.AddListener(DoAction);
            if (levelUpButton != null) levelUpButton.onClick.AddListener(LevelUp);
            if (skillTreeButton != null) skillTreeButton.onClick.AddListener(() => { if (skillTreeScreen != null) skillTreeScreen.Open(_index); });
        }

        void OnEnable()
        {
            if (catalog != null)
                for (int i = 0; i < catalog.characters.Length; i++)
                    if (catalog.characters[i].characterId == SaveData.Current.selectedCharacter) _index = i;
            SaveData.Changed += Refresh;
            Refresh();
        }

        void OnDisable() { SaveData.Changed -= Refresh; }

        void Select(int i)
        {
            _index = i;
            Refresh();
        }

        CharacterCatalog.CharacterEntry Current =>
            catalog != null && _index < catalog.characters.Length ? catalog.characters[_index] : null;

        static Sprite FirstIdle(CharacterCatalog.CharacterEntry c) =>
            c.lobbyIdleFrames != null && c.lobbyIdleFrames.Length > 0 ? c.lobbyIdleFrames[0] : c.portrait;

        static T At<T>(T[] a, int i) where T : class => a != null && i < a.Length ? a[i] : null;

        void Refresh()
        {
            if (catalog == null) return;
            var save = SaveData.Current;

            // 도감
            for (int i = 0; dexButtons != null && i < dexButtons.Length; i++)
            {
                bool has = i < catalog.characters.Length;
                if (dexButtons[i] != null) dexButtons[i].gameObject.SetActive(has);
                if (!has) continue;
                var c = catalog.characters[i];
                bool owned = catalog.IsOwned(c);
                bool inUse = c.characterId == save.selectedCharacter;
                var bg = At(dexBackgrounds, i);
                if (bg != null) bg.color = i == _index ? selectedColor : owned ? normalColor : lockedColor;
                var img = At(dexHeroImages, i);
                if (img != null) { img.sprite = FirstIdle(c); img.color = owned ? Color.white : lockedHeroTint; }
                var nm = At(dexNames, i);
                if (nm != null) nm.text = c.displayName;
                var stt = At(dexStates, i);
                if (stt != null) stt.text = owned ? (inUse ? "출전 중" : "보유") : $"엽전 {c.unlockPrice}";
                var badge = At(dexBadges, i);
                if (badge != null) badge.SetActive(owned);
                var badgeText = At(dexBadgeTexts, i);
                if (badgeText != null) badgeText.text = $"Lv.{catalog.LevelOf(c)}";
            }

            // 고른 영웅
            var cur = Current;
            if (cur == null) return;
            if (preview != null) preview.SetFrames(cur.lobbyIdleFrames, cur.lobbyIdleFps * 0.6f);
            if (nameText != null) nameText.text = cur.displayName;
            if (attackTypeText != null) attackTypeText.text = cur.weaponCaption;
            if (attackDescText != null) attackDescText.text = cur.basicAttackDescription;
            var g = catalog.growth;
            var v = catalog.StatsOf(cur);
            int maxLevel = g != null ? g.maxLevel : 1;
            string[] vals = cur.stats != null
                ? new[] { $"{v.maxHealth:N0}", $"{v.attackPower:N0}", $"{v.attacksPerSecond:0.##}/초", $"{v.defense:0.#}" }
                : new[] { "-", "-", "-", "-" };
            for (int i = 0; statValues != null && i < statValues.Length; i++)
                if (statValues[i] != null) statValues[i].text = i < vals.Length ? vals[i] : "-";
            if (levelText != null) levelText.text = $"영력 Lv.{v.level}";
            if (levelFill != null) levelFill.anchorMax = new Vector2(maxLevel > 1 ? (v.level - 1f) / (maxLevel - 1f) : 1f, 1f);
            if (powerText != null) powerText.text = cur.stats != null ? $"전투력 {v.Power(g):N0}" : "";

            // 고유 패시브
            int stage = g != null ? g.PassiveStage(v.level) : 1;
            if (passiveNameText != null) passiveNameText.text = cur.passiveName;
            if (passiveStageText != null)
            {
                string next = g != null && g.passiveStageLevels != null && stage - 1 < g.passiveStageLevels.Length
                    ? $" · 다음 단계 영력 {g.passiveStageLevels[stage - 1]}" : " · 최고 단계";
                passiveStageText.text = $"{stage}단계{next}";
            }
            if (passiveDescText != null)
            {
                var d = cur.passiveStageDescriptions;
                passiveDescText.text = d != null && d.Length > 0 ? d[Mathf.Clamp(stage - 1, 0, d.Length - 1)] : cur.passiveDescription;
            }

            bool owned2 = catalog.IsOwned(cur);
            bool inUse2 = cur.characterId == save.selectedCharacter;
            string label;
            bool interactable;
            if (!owned2) { label = $"해금 · 엽전 {cur.unlockPrice}"; interactable = save.yeopjeon >= cur.unlockPrice; }
            else if (inUse2) { label = "출전 중"; interactable = false; }
            else if (cur.playable) { label = "출전"; interactable = true; }
            else { label = "준비 중"; interactable = false; }
            if (deployLabel != null) deployLabel.text = label;
            if (deployButton != null) deployButton.interactable = interactable;

            // 레벨업
            string upLabel;
            bool canUp = false;
            if (!owned2) upLabel = "레벨업";
            else if (g == null || !g.TryGetCost(v.level, out var cost)) upLabel = "최대 레벨";
            else
            {
                upLabel = cost.ohsaekcheon > 0
                    ? $"레벨업\n엽전 {cost.yeopjeon:N0} · 오색천 {cost.ohsaekcheon}"
                    : $"레벨업\n엽전 {cost.yeopjeon:N0}";
                canUp = save.yeopjeon >= cost.yeopjeon && save.ohsaekcheon >= cost.ohsaekcheon;
            }
            if (levelUpLabel != null) levelUpLabel.text = upLabel;
            if (levelUpButton != null) levelUpButton.interactable = canUp;
        }

        void LevelUp()
        {
            var cur = Current;
            var g = catalog != null ? catalog.growth : null;
            if (cur == null || g == null || !catalog.IsOwned(cur)) return;
            int level = catalog.LevelOf(cur);
            if (!g.TryGetCost(level, out var cost)) return;
            if (SaveData.Current.TryLevelUpHero(cur.characterId, cost.yeopjeon, cost.ohsaekcheon))
            {
                Sound.Play(Sfx.Coin);
                Sound.Play(Sfx.BellRise);
            }
            else Sound.Play(Sfx.UiClick, 0.7f); // 모자람
            Refresh();
        }

        void DoAction()
        {
            var cur = Current;
            if (cur == null) return;
            var save = SaveData.Current;
            if (!catalog.IsOwned(cur))
            {
                if (save.TrySpend(cur.unlockPrice))
                {
                    save.Unlock(cur.characterId);
                    Sound.Play(Sfx.Coin);
                    Sound.Play(Sfx.BellRise);
                }
                else Sound.Play(Sfx.UiClick, 0.7f); // 엽전 부족
            }
            else if (cur.playable)
            {
                save.SelectCharacter(cur.characterId);
                Sound.Play(Sfx.PaperFlip);
            }
            Refresh();
        }
    }
}
