using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 일시정지 창: 계속하기 · 다시 하기 · 로비로(포기) · 배경음/효과음 켜기·끄기.
    /// 소리 설정은 저장 파일(SaveData)에 남는다.
    /// </summary>
    public class PausePanel : MonoBehaviour
    {
        [SerializeField] Button resumeButton;
        [SerializeField] Button retryButton;
        [SerializeField] Button lobbyButton;
        [SerializeField] Button bgmButton;
        [SerializeField] TMP_Text bgmLabel;
        [SerializeField] Button sfxButton;
        [SerializeField] TMP_Text sfxLabel;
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
            if (bgmButton != null) bgmButton.onClick.AddListener(() => { SaveData.Current.SetBgm(!SaveData.Current.bgmOn); RefreshSound(); });
            if (sfxButton != null) sfxButton.onClick.AddListener(() => { SaveData.Current.SetSfx(!SaveData.Current.sfxOn); RefreshSound(); });
            gameObject.SetActive(false);
        }

        public void Show(int runCoins)
        {
            if (noteText != null) noteText.text = $"포기해도 주운 엽전 {runCoins}개는 받습니다";
            RefreshSound();
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        void RefreshSound()
        {
            var s = SaveData.Current;
            if (bgmLabel != null) bgmLabel.text = s.bgmOn ? "배경음 켜짐" : "배경음 꺼짐";
            if (sfxLabel != null) sfxLabel.text = s.sfxOn ? "효과음 켜짐" : "효과음 꺼짐";
        }
    }
}
