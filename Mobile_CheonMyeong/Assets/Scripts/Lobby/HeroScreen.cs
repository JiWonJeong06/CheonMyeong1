using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 "영웅" 화면 (성장 개편 문서 「영웅 화면」 배치):
    /// 위 = 도감 버튼 · 이름/무기, 가운데 영웅 도트 + ◀ ▶(보유 영웅 넘기기), 왼쪽 머리·무복·부적 / 오른쪽 무구(고정)·신발·노리개,
    /// 영력 Lv 바 · 전투력, 스탯 4칸(체력 · 공격력 · 초당 공격 · 방어력, 장비 포함), 고유 패시브 칸, 버튼(출전/해금 · 레벨업 · 신내림),
    /// 아래 = 공유 장비 가방(위아래 스크롤) + 합성 버튼. 영웅 격자는 「도감」 창으로 옮겼다.
    /// 장착 칸을 누르면: 끼운 장비가 있으면 상세 창, 비어 있으면 가방을 그 칸 장비만 보이게 거른다 (한 번 더 누르면 모두).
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

        [Header("도감 창 (영웅 격자)")]
        [SerializeField] GameObject dexPanel;
        [SerializeField] Button dexOpenButton;
        [Tooltip("닫기 (X · 바깥)")]
        [SerializeField] Button[] dexCloseButtons;

        [Header("고른 영웅")]
        [Tooltip("이전 · 다음 보유 영웅")]
        [SerializeField] Button prevButton;
        [SerializeField] Button nextButton;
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
        [Tooltip("「상세」 버튼: 누르면 고른 영웅의 상세 수치 말풍선")]
        [SerializeField] Button detailButton;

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

        [Header("장비")]
        [Tooltip("장착 칸 5개 (순서 = 머리 · 무복 · 부적 · 신발 · 노리개)")]
        [SerializeField] EquipCellView[] equipSlotCells;
        [Tooltip("무구 칸 (캐릭터 고유 무기, 표시만)")]
        [SerializeField] EquipCellView weaponCell;
        [Tooltip("가방 칸 하나 (꺼 둠, 장비 수만큼 복제)")]
        [SerializeField] EquipCellView bagTemplate;
        [SerializeField] TMP_Text bagCountText;
        [SerializeField] TMP_Text bagEmptyText;
        [SerializeField] Button synthButton;
        [SerializeField] EquipDetailPanel detailPanel;
        [SerializeField] EquipSynthPanel synthPanel;

        [Header("색")]
        [SerializeField] Color selectedColor = new Color(0.45f, 0.13f, 0.18f, 1f);
        [SerializeField] Color normalColor = new Color(0.173f, 0.173f, 0.22f, 1f);
        [SerializeField] Color lockedColor = new Color(0.11f, 0.11f, 0.14f, 1f);
        [Tooltip("미보유 영웅 도트에 곱하는 색")]
        [SerializeField] Color lockedHeroTint = new Color(0.35f, 0.35f, 0.4f, 1f);

        int _index;
        int _filterSlot = -1;
        readonly List<EquipItem> _bag = new List<EquipItem>();
        readonly List<EquipCellView> _bagCells = new List<EquipCellView>();

        void Awake()
        {
            for (int i = 0; dexButtons != null && i < dexButtons.Length; i++)
            {
                int k = i;
                if (dexButtons[i] != null) dexButtons[i].onClick.AddListener(() => { Select(k); if (dexPanel != null) dexPanel.SetActive(false); });
            }
            if (dexOpenButton != null) dexOpenButton.onClick.AddListener(() => { if (dexPanel != null) dexPanel.SetActive(true); Refresh(); });
            for (int i = 0; dexCloseButtons != null && i < dexCloseButtons.Length; i++)
                if (dexCloseButtons[i] != null) dexCloseButtons[i].onClick.AddListener(() => { if (dexPanel != null) dexPanel.SetActive(false); });
            if (prevButton != null) prevButton.onClick.AddListener(() => Step(-1));
            if (nextButton != null) nextButton.onClick.AddListener(() => Step(1));
            for (int i = 0; equipSlotCells != null && i < equipSlotCells.Length; i++)
            {
                int k = i;
                if (equipSlotCells[i] != null) equipSlotCells[i].Clicked += v => SlotClicked(k, v);
            }
            if (weaponCell != null) weaponCell.Clicked += _ => { if (detailPanel != null && Current != null) detailPanel.OpenWeapon(Current); };
            if (synthButton != null) synthButton.onClick.AddListener(() => { if (synthPanel != null) synthPanel.Open(); });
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

        /// <summary>◀ ▶: 보유한 영웅만 차례로 넘긴다</summary>
        void Step(int dir)
        {
            if (catalog == null || catalog.characters.Length == 0) return;
            int n = catalog.characters.Length;
            for (int k = 1; k <= n; k++)
            {
                int i = ((_index + dir * k) % n + n) % n;
                if (catalog.IsOwned(catalog.characters[i])) { Select(i); Sound.Play(Sfx.PaperFlip); return; }
            }
        }

        void SlotClicked(int slot, EquipCellView v)
        {
            if (v.Item != null)
            {
                OpenDetail(v.Item);
                return;
            }
            _filterSlot = _filterSlot == slot ? -1 : slot;
            Refresh();
        }

        void OpenDetail(EquipItem item)
        {
            var cur = Current;
            if (detailPanel != null && cur != null)
                detailPanel.Open(item, cur.characterId, catalog.IsOwned(cur));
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
            if (powerText != null)
            {
                int power = cur.stats != null ? v.Power(cur.stats, g) : 0;
                powerText.text = cur.stats != null ? $"전투력 {NumFormat.Short(power)}" : "";
                InfoTip.Bind(powerText.gameObject, () => cur.stats != null ? HeroDetail.PowerTip(power) : null);
            }
            if (detailButton != null)
                InfoTip.Bind(detailButton.gameObject, () => HeroDetail.Tip(catalog, cur));

            RefreshEquipment(cur);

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

        void RefreshEquipment(CharacterCatalog.CharacterEntry cur)
        {
            var cfg = catalog.equipment;
            if (cfg == null) return;
            var save = SaveData.Current;

            // 장착 칸 · 무구
            for (int i = 0; equipSlotCells != null && i < equipSlotCells.Length; i++)
            {
                var cell = equipSlotCells[i];
                if (cell == null) continue;
                var item = EquipmentRules.Equipped(cur.characterId, i);
                var sd = cfg.SlotOf(i);
                if (item != null) cell.Set(cfg, item, _filterSlot == i);
                else cell.SetEmpty(sd != null ? sd.slotName : "", _filterSlot == i);
            }
            if (weaponCell != null) weaponCell.SetEmpty(cur.weaponCaption);

            // 가방
            _bag.Clear();
            foreach (var it in save.equipment)
                if (_filterSlot < 0 || it.slot == _filterSlot) _bag.Add(it);
            _bag.Sort(EquipmentRules.Compare);
            EquipCellView.Ensure(bagTemplate, _bagCells, _bag.Count, v => { if (v.Item != null) OpenDetail(v.Item); });
            for (int i = 0; i < _bag.Count; i++)
            {
                var it = _bag[i];
                string mark = it.IsEquipped ? (it.owner == cur.characterId ? "착용" : "장착") : "";
                if (it.locked) mark = mark.Length > 0 ? mark + "·잠금" : "잠금";
                _bagCells[i].Set(cfg, it, false, true, mark);
            }
            if (bagCountText != null)
            {
                var sd = cfg.SlotOf(_filterSlot);
                bagCountText.text = $"장비 가방 {save.equipment.Count}/{cfg.bagSize}" + (sd != null ? $" · {sd.slotName}만" : "");
            }
            if (bagEmptyText != null)
            {
                bagEmptyText.gameObject.SetActive(_bag.Count == 0);
                bagEmptyText.text = _filterSlot >= 0 ? "이 칸의 장비가 없습니다" : "장비가 없습니다. 원귀를 물리치면 가끔 떨어집니다.";
            }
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
