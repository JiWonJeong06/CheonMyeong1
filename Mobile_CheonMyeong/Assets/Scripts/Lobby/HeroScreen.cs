using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 "영웅" 화면: 위에 고른 영웅(도트 미리보기 · 이름 · 공격 방식 · 기본 공격 설명 · 스탯 5칸 · 버튼),
    /// 아래에 영웅 격자(가로 3칸씩 채우고 위아래로 스크롤, HeroGrid). 엽전으로 해금하거나 출전 영웅으로 정한다.
    /// 레벨업은 자리만 있고(준비 중), 신내림(스킬트리)은 버튼으로 연다.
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

        [Header("고른 영웅")]
        [SerializeField] FrameLoop preview;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text attackTypeText;
        [SerializeField] TMP_Text attackDescText;
        [Tooltip("체력 · 공격력 · 공격 속도 · 이동 속도 · 사거리")]
        [SerializeField] TMP_Text[] statValues;

        [Header("버튼")]
        [Tooltip("출전 (미보유면 엽전 해금)")]
        [SerializeField] Button deployButton;
        [SerializeField] TMP_Text deployLabel;
        [Tooltip("레벨업 (개편 뒤 연결, 지금은 준비 중)")]
        [SerializeField] Button levelUpButton;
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
            if (levelUpButton != null) levelUpButton.interactable = false;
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
            }

            // 고른 영웅
            var cur = Current;
            if (cur == null) return;
            if (preview != null) preview.SetFrames(cur.lobbyIdleFrames, cur.lobbyIdleFps * 0.6f);
            if (nameText != null) nameText.text = cur.displayName;
            if (attackTypeText != null) attackTypeText.text = cur.weaponCaption;
            if (attackDescText != null) attackDescText.text = cur.basicAttackDescription;
            var s = cur.stats;
            string[] vals = s != null
                ? new[] { $"{s.maxHealth:N0}", $"{s.attackPower:N0}", $"{s.attacksPerSecond:0.##}/초", $"{s.moveSpeed:0.##}", $"{s.attackRange:0.##}" }
                : new[] { "-", "-", "-", "-", "-" };
            for (int i = 0; statValues != null && i < statValues.Length; i++)
                if (statValues[i] != null) statValues[i].text = i < vals.Length ? vals[i] : "-";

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
