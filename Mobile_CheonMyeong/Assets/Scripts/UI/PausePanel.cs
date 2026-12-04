using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 일시정지 창: 계속하기 · 다시 하기 · 로비로(포기) · 배경음/효과음 켜기·끄기 스위치.
    /// 소리 설정은 저장 파일(SaveData)에 남는다.
    /// </summary>
    public class PausePanel : MonoBehaviour
    {
        [SerializeField] Button resumeButton;
        [SerializeField] Button retryButton;
        [SerializeField] Button lobbyButton;
        [SerializeField] OnOffSwitch bgmSwitch;
        [SerializeField] OnOffSwitch sfxSwitch;
        [Tooltip("포기 안내 (주운 엽전은 받는다)")]
        [SerializeField] TMP_Text noteText;

        public event Action ResumeClicked;
        public event Action RetryClicked;
        public event Action LobbyClicked;

        public bool IsOpen => gameObject.activeSelf;

        void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(() => ResumeClicked?.Invoke());
            if (retryButton != null) retryButton.onClick.AddListener(() => RetryClicked?.Invoke());
            if (lobbyButton != null) lobbyButton.onClick.AddListener(() => LobbyClicked?.Invoke());
            if (bgmSwitch != null) bgmSwitch.Toggled += on => SaveData.Current.SetBgm(on);
            if (sfxSwitch != null) sfxSwitch.Toggled += on => SaveData.Current.SetSfx(on);
            gameObject.SetActive(false);
        }

        public void Show(int runCoins)
        {
            if (noteText != null) noteText.text = $"포기해도 이번 판에서 주운 엽전 {runCoins}개는 받습니다";
            var s = SaveData.Current;
            if (bgmSwitch != null) bgmSwitch.Set(s.bgmOn);
            if (sfxSwitch != null) sfxSwitch.Set(s.sfxOn);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
