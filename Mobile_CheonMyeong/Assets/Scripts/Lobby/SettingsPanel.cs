using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 설정 창: 위에 탭 [소리 | 게임 | 정보].
    /// 소리 = 배경음·효과음 켜기/끄기 + 음량 슬라이더(VolumeSlider), 게임 = 진동, 정보 = 개인정보처리방침·이용약관(자리만)·버전.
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
        [Tooltip("출시 때 웹 주소 연결 (지금은 자리만)")]
        [SerializeField] Button privacyButton;
        [SerializeField] Button termsButton;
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
            if (privacyButton != null) privacyButton.onClick.AddListener(() => Notice("개인정보처리방침은 출시 전에 연결됩니다"));
            if (termsButton != null) termsButton.onClick.AddListener(() => Notice("이용약관은 출시 전에 연결됩니다"));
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
