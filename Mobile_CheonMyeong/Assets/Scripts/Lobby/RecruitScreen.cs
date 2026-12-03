using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 모집 (영웅 해금): 8명 중 하나를 골라 정보를 보고, 엽전으로 해금하거나 선택한다.
    /// 지금은 하영만 플레이할 수 있어서, 다른 캐릭터는 해금만 기록되고 선택 버튼은 "준비 중"이다.
    /// </summary>
    public class RecruitScreen : MonoBehaviour
    {
        [SerializeField] CharacterCatalog catalog;
        [SerializeField] Button[] characterButtons;
        [SerializeField] TMP_Text[] characterLabels;
        [SerializeField] FrameLoop preview;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text infoText;
        [SerializeField] Button actionButton;
        [SerializeField] TMP_Text actionLabel;
        [SerializeField] TMP_Text yeopjeonText;
        [SerializeField] Button backButton;

        int _index;

        void Awake()
        {
            for (int i = 0; i < characterButtons.Length; i++)
            {
                int k = i;
                characterButtons[i].onClick.AddListener(() => { _index = k; Refresh(); });
            }
            if (actionButton != null) actionButton.onClick.AddListener(DoAction);
            if (backButton != null) backButton.onClick.AddListener(() => gameObject.SetActive(false));
        }

        void OnEnable()
        {
            if (catalog != null)
                for (int i = 0; i < catalog.characters.Length; i++)
                    if (catalog.characters[i].characterId == SaveData.Current.selectedCharacter) _index = i;
            Refresh();
        }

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
                if (!has || i >= characterLabels.Length) continue;
                var c = catalog.characters[i];
                string state = catalog.IsOwned(c) ? (c.characterId == save.selectedCharacter ? "사용 중" : "보유") : $"엽전 {c.unlockPrice}";
                characterLabels[i].text = $"{c.displayName}\n<size=11>{state}</size>";
            }

            var cur = Current;
            if (cur == null) return;
            if (preview != null) preview.SetFrames(cur.lobbyIdleFrames, cur.lobbyIdleFps * 0.6f);
            if (nameText != null) nameText.text = cur.displayName;
            if (infoText != null)
            {
                string excl = "";
                for (int i = 0; i < cur.exclusiveNames.Length; i++)
                    excl += $"\n· {cur.exclusiveNames[i]}" + (i < cur.exclusiveDescriptions.Length ? $": {cur.exclusiveDescriptions[i]}" : "");
                infoText.text = $"{cur.weaponCaption}\n<size=11>{cur.roleTags}</size>\n\n<b>기본 공격</b>\n{cur.basicAttackDescription}" +
                                $"\n\n<b>{cur.passiveName}</b>\n{cur.passiveDescription}" +
                                (excl.Length > 0 ? $"\n\n<b>전용 신통력</b>{excl}" : "") +
                                (string.IsNullOrEmpty(cur.quote) ? "" : $"\n\n「{cur.quote}」");
            }
            if (yeopjeonText != null) yeopjeonText.text = $"엽전 {save.yeopjeon}";

            bool owned = catalog.IsOwned(cur);
            bool inUse = cur.characterId == save.selectedCharacter;
            string label;
            bool interactable;
            if (!owned) { label = $"해금 · 엽전 {cur.unlockPrice}"; interactable = save.yeopjeon >= cur.unlockPrice; }
            else if (inUse) { label = "사용 중"; interactable = false; }
            else if (cur.playable) { label = "선택하기"; interactable = true; }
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
