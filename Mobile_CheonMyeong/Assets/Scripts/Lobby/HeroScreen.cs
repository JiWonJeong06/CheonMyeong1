using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 "영웅" 화면: 8명 중 하나를 골라 보고, 엽전으로 해금하거나 출전 캐릭터로 고른다.
    /// 레벨업은 자리만 있고(준비 중), 신내림(스킬트리)은 버튼으로 연다.
    /// </summary>
    public class HeroScreen : MonoBehaviour
    {
        [SerializeField] CharacterCatalog catalog;
        [SerializeField] Button[] characterButtons;
        [SerializeField] Image[] characterImages;
        [SerializeField] TMP_Text[] characterLabels;
        [SerializeField] FrameLoop preview;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text infoText;
        [SerializeField] Button actionButton;
        [SerializeField] TMP_Text actionLabel;
        [Tooltip("레벨업 (개편 뒤 연결, 지금은 준비 중)")]
        [SerializeField] Button levelUpButton;
        [SerializeField] Button skillTreeButton;
        [SerializeField] SkillTreeScreen skillTreeScreen;
        [SerializeField] Color selectedColor = new Color(1f, 0.85f, 0.55f, 1f);
        [SerializeField] Color normalColor = Color.white;
        [SerializeField] Color lockedColor = new Color(0.55f, 0.55f, 0.55f, 1f);

        int _index;

        void Awake()
        {
            for (int i = 0; i < characterButtons.Length; i++)
            {
                int k = i;
                characterButtons[i].onClick.AddListener(() => { _index = k; Refresh(); });
            }
            if (actionButton != null) actionButton.onClick.AddListener(DoAction);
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

        CharacterCatalog.CharacterEntry Current =>
            catalog != null && _index < catalog.characters.Length ? catalog.characters[_index] : null;

        void Refresh()
        {
            if (catalog == null) return;
            var save = SaveData.Current;
            for (int i = 0; i < characterButtons.Length; i++)
            {
                bool has = i < catalog.characters.Length;
                characterButtons[i].gameObject.SetActive(has);
                if (!has) continue;
                var c = catalog.characters[i];
                bool owned = catalog.IsOwned(c);
                if (i < characterLabels.Length && characterLabels[i] != null)
                    characterLabels[i].text = $"{c.displayName}\n<size=9>{(owned ? (c.characterId == save.selectedCharacter ? "출전" : "보유") : $"엽전 {c.unlockPrice}")}</size>";
                if (i < characterImages.Length && characterImages[i] != null)
                    characterImages[i].color = i == _index ? selectedColor : owned ? normalColor : lockedColor;
            }

            var cur = Current;
            if (cur == null) return;
            if (preview != null) preview.SetFrames(cur.lobbyIdleFrames, cur.lobbyIdleFps * 0.6f);
            if (nameText != null) nameText.text = cur.displayName;
            if (infoText != null)
            {
                var s = cur.stats;
                string stats = s != null
                    ? $"체력 {s.maxHealth:0} · 공격력 {s.attackPower:0} · 초당 {s.attacksPerSecond:0.##}회\n이동 {s.moveSpeed:0.##} · 사거리 {s.attackRange:0.##}"
                    : "";
                infoText.text = $"{cur.weaponCaption}  <size=10>{cur.roleTags}</size>\n\n<b>기본 공격</b>\n{cur.basicAttackDescription}\n\n{stats}";
            }

            bool owned2 = catalog.IsOwned(cur);
            bool inUse = cur.characterId == save.selectedCharacter;
            string label;
            bool interactable;
            if (!owned2) { label = $"해금\n<size=11>엽전 {cur.unlockPrice}</size>"; interactable = save.yeopjeon >= cur.unlockPrice; }
            else if (inUse) { label = "출전 중"; interactable = false; }
            else if (cur.playable) { label = "출전하기"; interactable = true; }
            else { label = "준비 중"; interactable = false; }
            if (actionLabel != null) actionLabel.text = label;
            if (actionButton != null) actionButton.interactable = interactable;
        }

        void DoAction()
        {
            var cur = Current;
            if (cur == null) return;
            var save = SaveData.Current;
            if (!catalog.IsOwned(cur))
            {
                if (save.TrySpend(cur.unlockPrice)) save.Unlock(cur.characterId);
            }
            else if (cur.playable)
            {
                save.SelectCharacter(cur.characterId);
            }
            Refresh();
        }
    }
}
