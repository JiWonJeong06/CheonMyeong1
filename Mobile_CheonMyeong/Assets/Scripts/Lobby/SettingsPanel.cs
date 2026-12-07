using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 설정 창: 위에 탭 [소리 | 게임 | 정보].
    /// 소리 = 배경음·효과음 켜기/끄기 + 음량 슬라이더(VolumeSlider), 게임 = 진동, 정보 = 개인정보처리방침·이용약관(누르면 웹 페이지를 브라우저로 엶)·버전.
    /// 모두 save.json에 저장. X나 창 바깥(어두운 바탕)을 누르면 닫힌다.
    /// 진동은 설정 값만 저장한다 (진동 코드·VIBRATE 권한 없음).
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] Button closeButton;
        [Tooltip("창 바깥 어두운 바탕 (누르면 닫힘)")]
        [SerializeField] Button outsideButton;

        [Header("탭 (소리 · 게임 · 정보)")]
        [SerializeField] Button[] tabs;
        [SerializeField] Image[] tabImages;
        [SerializeField] TMP_Text[] tabLabels;
        [Tooltip("탭마다 보여 줄 칸")]
        [SerializeField] GameObject[] tabPages;
        [SerializeField] Color tabColorNormal = new Color(0.19f, 0.19f, 0.24f, 1f);
        [SerializeField] Color tabColorSelected = new Color(0.71f, 0.17f, 0.23f, 1f);
        [SerializeField] Color tabLabelNormal = new Color(0.62f, 0.62f, 0.68f, 1f);
        [SerializeField] Color tabLabelSelected = new Color(0.96f, 0.94f, 0.9f, 1f);

        [Header("항목")]
        [SerializeField] OnOffSwitch bgmSwitch;
        [SerializeField] OnOffSwitch sfxSwitch;
        [SerializeField] OnOffSwitch vibrationSwitch;
        [Tooltip("누르면 privacyUrl을 브라우저로 엶")]
        [SerializeField] Button privacyButton;
        [Tooltip("누르면 termsUrl을 브라우저로 엶")]
        [SerializeField] Button termsButton;
        [Tooltip("개인정보처리방침 공개 주소 (노션, https만)")]
        [SerializeField] string privacyUrl = "https://lofty-walrus-c07.notion.site/42f0bdf63b058076a2e6e471cf12fb54";
        [Tooltip("이용약관 공개 주소 (노션, https만)")]
        [SerializeField] string termsUrl = "https://lofty-walrus-c07.notion.site/42f0bdf63b0580aea3a0cf317a26d2ec";
        [SerializeField] TMP_Text versionText;
        [Tooltip("아직 연결되지 않은 버튼을 누르면 잠깐 보이는 안내")]
        [SerializeField] TMP_Text noticeText;

        float _noticeUntil;
        int _tab;

        void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (outsideButton != null) outsideButton.onClick.AddListener(Close);
            for (int i = 0; tabs != null && i < tabs.Length; i++)
            {
                int k = i;
                if (tabs[i] != null) tabs[i].onClick.AddListener(() => ShowTab(k));
            }
            if (bgmSwitch != null) bgmSwitch.Toggled += on => SaveData.Current.SetBgm(on);
            if (sfxSwitch != null) sfxSwitch.Toggled += on => SaveData.Current.SetSfx(on);
            if (vibrationSwitch != null) vibrationSwitch.Toggled += on => SaveData.Current.SetVibration(on);
            if (privacyButton != null) privacyButton.onClick.AddListener(() => OpenPage(privacyUrl, "개인정보처리방침"));
            if (termsButton != null) termsButton.onClick.AddListener(() => OpenPage(termsUrl, "이용약관"));
        }

        /// <summary>정해 둔 https 주소만 브라우저로 연다 (http나 빈 값이면 안내만).</summary>
        void OpenPage(string url, string what)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith("https://"))
            {
                Notice($"{what} 주소가 아직 없습니다");
                return;
            }
            Application.OpenURL(url);
        }

        void OnEnable()
        {
            var s = SaveData.Current;
            if (bgmSwitch != null) bgmSwitch.Set(s.bgmOn);
            if (sfxSwitch != null) sfxSwitch.Set(s.sfxOn);
            if (vibrationSwitch != null) vibrationSwitch.Set(s.vibrationOn);
            if (versionText != null) versionText.text = $"버전 v{Application.version}";
            if (noticeText != null) noticeText.text = "";
            ShowTab(_tab);
        }

        void Update()
        {
            if (noticeText != null && _noticeUntil > 0f && Time.unscaledTime > _noticeUntil)
            {
                noticeText.text = "";
                _noticeUntil = 0f;
            }
        }

        public void Open() => gameObject.SetActive(true);
        public void Close() => gameObject.SetActive(false);

        void ShowTab(int k)
        {
            _tab = k;
            for (int i = 0; tabPages != null && i < tabPages.Length; i++)
                if (tabPages[i] != null) tabPages[i].SetActive(i == k);
            for (int i = 0; tabImages != null && i < tabImages.Length; i++)
                if (tabImages[i] != null) tabImages[i].color = i == k ? tabColorSelected : tabColorNormal;
            for (int i = 0; tabLabels != null && i < tabLabels.Length; i++)
                if (tabLabels[i] != null) tabLabels[i].color = i == k ? tabLabelSelected : tabLabelNormal;
        }

        void Notice(string message)
        {
            if (noticeText == null) return;
            noticeText.text = message;
            _noticeUntil = Time.unscaledTime + 2f;
        }
    }
}
