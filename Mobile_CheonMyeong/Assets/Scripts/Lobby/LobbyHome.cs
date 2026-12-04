using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 위쪽 바: 출전 영웅 초상화·이름·영력 레벨, 다이아·엽전·오색천, 설정 버튼. 저장이 바뀌면 다시 그린다.
    /// 프로필을 누르면 영웅 화면으로 간다. 다이아 = 무료 + 유료(아직 없음).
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
        [Tooltip("다이아 (무료 + 유료)")]
        [SerializeField] TMP_Text diamondText;
        [SerializeField] Button profileButton;
        [SerializeField] LobbyPager pager;
        [Tooltip("프로필을 누르면 갈 화면 번호 (1 = 영웅)")]
        [SerializeField, Min(0)] int heroPage = 1;
        [SerializeField] Button settingsButton;
        [SerializeField] SettingsPanel settingsPanel;

        void Awake()
        {
            if (profileButton != null) profileButton.onClick.AddListener(() => { if (pager != null) pager.GoTo(heroPage); });
            if (settingsButton != null) settingsButton.onClick.AddListener(() => { if (settingsPanel != null) settingsPanel.Open(); });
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
            if (yeopjeonText != null) yeopjeonText.text = $"{save.yeopjeon}";
            if (diamondText != null) diamondText.text = $"{save.Diamonds:N0}";
            if (ohsaekcheonText != null) ohsaekcheonText.text = $"{save.ohsaekcheon}";
            var c = catalog != null ? catalog.Selected : null;
            if (heroLevelText != null) heroLevelText.text = $"Lv.{(catalog != null ? catalog.LevelOf(c) : 1)}";
            if (characterText != null) characterText.text = c != null ? c.displayName : save.selectedCharacter;
            if (portraitImage != null && c != null && c.portrait != null) portraitImage.sprite = c.portrait;
        }
    }
}
