using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 위쪽 바: 출전 영웅 초상화·이름·영력 레벨, 영옥·엽전·오색천, 설정 버튼. 저장이 바뀌면 다시 그린다.
    /// 프로필을 누르면 영웅 화면으로 간다. 영옥 = 무료 + 유료(아직 없음).
    /// </summary>
    public class LobbyHome : MonoBehaviour
    {
        [SerializeField] CharacterCatalog catalog;
        [SerializeField] Image portraitImage;
        [SerializeField] TMP_Text characterText;
        [Tooltip("출전 영웅의 영력 레벨")]
        [SerializeField] TMP_Text heroLevelText;
        [SerializeField] TMP_Text yeopjeonText;
        [Tooltip("오색천 개수")]
        [SerializeField] TMP_Text ohsaekcheonText;
        [Tooltip("영옥 (무료 + 유료)")]
        [SerializeField] TMP_Text diamondText;
        [SerializeField] Button profileButton;
        [SerializeField] LobbyPager pager;
        [Tooltip("프로필을 누르면 갈 화면 번호 (1 = 영웅)")]
        [SerializeField, Min(0)] int heroPage = 1;
        [SerializeField] Button settingsButton;
        [SerializeField] SettingsPanel settingsPanel;

        void Awake()
        {
            if (catalog != null) EquipmentRules.FixSubCounts(catalog.equipment); // 초월 4줄 (예전 저장 고침)
            if (profileButton != null) profileButton.onClick.AddListener(() => { if (pager != null) pager.GoTo(heroPage); });
            if (settingsButton != null) settingsButton.onClick.AddListener(() => { if (settingsPanel != null) settingsPanel.Open(); });
            // 줄여 쓴 재화(1.5K)를 누르면 정확한 개수 말풍선 (글 상자 = 글의 부모)
            BindExact(yeopjeonText, RewardKind.Yeopjeon, () => SaveData.Current.yeopjeon);
            BindExact(diamondText, RewardKind.Diamond, () => SaveData.Current.Diamonds);
            BindExact(ohsaekcheonText, RewardKind.Ohsaekcheon, () => SaveData.Current.ohsaekcheon);
        }

        static void BindExact(TMP_Text text, RewardKind kind, System.Func<long> amount)
        {
            if (text == null) return;
            var box = text.transform.parent != null ? text.transform.parent.gameObject : text.gameObject;
            InfoTip.Bind(box, () =>
            {
                var c = Rewards.Tip(kind, 0);
                c.title = $"{Rewards.NameOf(kind)} {NumFormat.Full(amount())}";
                return c;
            });
        }

        void OnEnable() { SaveData.Changed += Refresh; }
        void OnDisable() { SaveData.Changed -= Refresh; }

        void Start()
        {
            Time.timeScale = 1f;
            Refresh();
        }

        void Refresh()
        {
            var save = SaveData.Current;
            if (yeopjeonText != null) yeopjeonText.text = NumFormat.Short(save.yeopjeon);
            if (diamondText != null) diamondText.text = NumFormat.Short(save.Diamonds);
            if (ohsaekcheonText != null) ohsaekcheonText.text = NumFormat.Short(save.ohsaekcheon);
            var c = catalog != null ? catalog.Selected : null;
            if (heroLevelText != null) heroLevelText.text = $"Lv.{(catalog != null ? catalog.LevelOf(c) : 1)}";
            if (characterText != null) characterText.text = c != null ? c.displayName : save.selectedCharacter;
            if (portraitImage != null && c != null && c.portrait != null) portraitImage.sprite = c.portrait;
        }
    }
}
