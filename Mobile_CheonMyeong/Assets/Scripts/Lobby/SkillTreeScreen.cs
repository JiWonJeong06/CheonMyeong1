using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 신내림 (스킬트리): 캐릭터별 11칸을 엽전으로 연다. 규칙은 SinnaerimRules (PC와 같음).
    /// 효과는 판 안에서 PlayerSinnaerim이 적용한다 (성장 개편 4단계).
    /// 영웅 화면에서 고른 영웅의 트리를 보여 준다 (캐릭터 탭·엽전 표시는 선택: 비워 두면 안 씀).
    /// 칸 그래프는 아래(기본)→위(각성)로, 위아래로 스크롤한다.
    /// </summary>
    public class SkillTreeScreen : MonoBehaviour
    {
        [SerializeField] CharacterCatalog catalog;
        [SerializeField] Button[] characterTabs;
        [SerializeField] TMP_Text[] characterTabLabels;
        [Tooltip("칸 11개 (0 기본 ~ 10 각성 순서)")]
        [SerializeField] Button[] nodeButtons;
        [SerializeField] Image[] nodeImages;
        [SerializeField] TMP_Text[] nodeLabels;
        [Tooltip("고른 칸 이름 (비우면 설명 글에 같이 씀)")]
        [SerializeField] TMP_Text nodeNameText;
        [SerializeField] TMP_Text detailText;
        [Tooltip("칸 그래프 스크롤 (열 때 맨 아래 = 기본 칸부터)")]
        [SerializeField] ScrollRect graphScroll;
        [SerializeField] Button openButton;
        [SerializeField] TMP_Text openLabel;
        [SerializeField] TMP_Text yeopjeonText;
        [SerializeField] TMP_Text noticeText;
        [SerializeField] Button backButton;

        [Header("칸 색")]
        [Tooltip("칸 그림에 곱하는 색: 열림")]
        [SerializeField] Color openColor = Color.white;
        [Tooltip("열 수 있음")]
        [SerializeField] Color availableColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        [Tooltip("아직 못 엶")]
        [SerializeField] Color lockedColor = new Color(0.3f, 0.3f, 0.32f, 1f);
        [Tooltip("고른 칸에 섞는 색")]
        [SerializeField] Color selectedOutline = new Color(1f, 0.85f, 0.4f, 1f);

        int _char;
        int _node;

        /// <summary>신내림 화면에서 보고 있는 캐릭터 (개발자 키 F8 초기화 대상). 닫혀 있으면 null.</summary>
        public static string FocusedCharacterId { get; private set; }

        void Awake()
        {
            for (int i = 0; characterTabs != null && i < characterTabs.Length; i++)
            {
                int k = i;
                characterTabs[i].onClick.AddListener(() => { _char = k; _node = 0; Refresh(); });
            }
            for (int i = 0; i < nodeButtons.Length; i++)
            {
                int k = i;
                nodeButtons[i].onClick.AddListener(() => { _node = k; Refresh(); });
            }
            if (openButton != null) openButton.onClick.AddListener(OpenNode);
            if (backButton != null) backButton.onClick.AddListener(() => gameObject.SetActive(false));
        }

        void OnEnable() { Refresh(); }

        /// <summary>영웅 화면에서 그 캐릭터의 신내림을 연다</summary>
        public void Open(int characterIndex)
        {
            _char = Mathf.Max(0, characterIndex);
            _node = 0;
            gameObject.SetActive(true);
            if (graphScroll != null) graphScroll.verticalNormalizedPosition = 0f;
            Refresh();
        }
        void OnDisable() { FocusedCharacterId = null; }

        CharacterCatalog.CharacterEntry Current =>
            catalog != null && _char < catalog.characters.Length ? catalog.characters[_char] : null;

        void Refresh()
        {
            if (catalog == null) return;
            var save = SaveData.Current;
            for (int i = 0; characterTabs != null && i < characterTabs.Length; i++)
            {
                bool has = i < catalog.characters.Length;
                characterTabs[i].gameObject.SetActive(has);
                if (has && characterTabLabels != null && i < characterTabLabels.Length)
                    characterTabLabels[i].text = (i == _char ? "<u>" : "") + catalog.characters[i].displayName + (i == _char ? "</u>" : "");
            }
            if (yeopjeonText != null) yeopjeonText.text = $"엽전 {save.yeopjeon}";
            if (noticeText != null) noticeText.text = "갈래(선봉·수호·유격)와 택1은 하나만 열 수 있습니다. 각성은 판 안에서 30초마다 저절로 나갑니다.";

            var c = Current;
            if (c == null) return;
            FocusedCharacterId = c.characterId;
            bool owned = catalog.IsOwned(c);
            for (int i = 0; i < nodeButtons.Length; i++)
            {
                var st = SinnaerimRules.StateOf(c.characterId, i);
                Color col = st == SinnaerimRules.State.Open ? openColor : st == SinnaerimRules.State.Available && owned ? availableColor : lockedColor;
                if (i < nodeImages.Length && nodeImages[i] != null) nodeImages[i].color = i == _node ? Color.Lerp(col, selectedOutline, 0.35f) : col;
                if (i < nodeLabels.Length && nodeLabels[i] != null)
                {
                    string n = i < c.sinnaerim.Length ? c.sinnaerim[i].nodeName : SinnaerimRules.SlotNames[i];
                    nodeLabels[i].text = n;
                }
            }

            var state = SinnaerimRules.StateOf(c.characterId, _node);
            var node = _node < c.sinnaerim.Length ? c.sinnaerim[_node] : null;
            string title = node != null ? node.nodeName : SinnaerimRules.SlotNames[_node];
            string effect = node != null ? node.selfEffect : "-";
            // 이름이 칸 종류 이름과 같으면 (아직 무당식 이름이 없는 칸) 괄호를 붙이지 않는다
            bool sameName = title == SinnaerimRules.SlotNames[_node];
            if (nodeNameText != null)
            {
                nodeNameText.text = sameName ? title : $"{title}  <size=10>({SinnaerimRules.SlotNames[_node]})</size>";
                if (detailText != null) detailText.text = effect;
            }
            else if (detailText != null)
            {
                detailText.text = (sameName ? $"<b>{title}</b>\n" : $"<b>{title}</b>  <size=11>({SinnaerimRules.SlotNames[_node]})</size>\n") + effect;
            }
            int cost = node != null ? node.cost : 0;
            string label;
            bool can = false;
            if (!owned) label = "영웅에서 먼저 해금";
            else if (state == SinnaerimRules.State.Open) label = "열림";
            else if (state == SinnaerimRules.State.BranchLocked) label = "다른 갈래를 골랐음";
            else if (state == SinnaerimRules.State.NeedsPrevious) label = "앞 칸을 먼저 열기";
            else { label = $"열기 · 엽전 {cost}"; can = save.yeopjeon >= cost; }
            if (openLabel != null) openLabel.text = label;
            if (openButton != null) openButton.interactable = can;
        }

        void OpenNode()
        {
            var c = Current;
            if (c == null || !catalog.IsOwned(c)) return;
            if (SinnaerimRules.StateOf(c.characterId, _node) != SinnaerimRules.State.Available) return;
            int cost = _node < c.sinnaerim.Length ? c.sinnaerim[_node].cost : 0;
            var save = SaveData.Current;
            if (save.TrySpend(cost))
            {
                save.OpenNode(c.characterId, _node);
                Sound.Play(Sfx.BellRise);
            }
            else Sound.Play(Sfx.UiClick, 0.7f); // 엽전 부족
            Refresh();
        }
    }
}
