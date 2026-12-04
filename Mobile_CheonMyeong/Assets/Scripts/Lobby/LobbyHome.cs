using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 위쪽 바: 출전 영웅 초상화·이름·레벨, 다이아·엽전, 설정 버튼. 저장이 바뀌면 다시 그린다.
    /// 프로필을 누르면 영웅 화면으로 간다. 다이아는 표시만 한다 (얻는 법·쓰는 곳 미정).
    /// </summary>
    public class LobbyHome : MonoBehaviour
    {
        [SerializeField] CharacterCatalog catalog;
        [SerializeField] Image portraitImage;
        [SerializeField] TMP_Text characterText;
        [Tooltip("영웅 레벨 (레벨 기능은 개편 뒤, 지금은 모두 Lv.1)")]
        [SerializeField] TMP_Text heroLevelText;
        [SerializeField] TMP_Text yeopjeonText;
        [Tooltip("다이아 (표시만, 지금은 늘 0)")]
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
            if (diamondText != null) diamondText.text = "0";
            if (heroLevelText != null) heroLevelText.text = "Lv.1";
            var c = catalog != null ? catalog.Selected : null;
            if (characterText != null) characterText.text = c != null ? c.displayName : save.selectedCharacter;
            if (portraitImage != null && c != null && c.portrait != null) portraitImage.sprite = c.portrait;
        }
    }
}
