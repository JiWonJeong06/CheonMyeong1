using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 결과 창: 봉인 성공 / 실패, 그림, 스테이지·웨이브, 처치 수 · 버틴 시간 · 원한(단계) · 획득 엽전, 다시 하기 / 로비로.
    /// </summary>
    public class ResultPanel : MonoBehaviour
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text stageText;
        [SerializeField] string stageName = "달밤의 폐장터";
        [Tooltip("처치 수 · 버틴 시간 · 원한(단계) · 획득 엽전")]
        [SerializeField] TMP_Text[] statValues;
        [Tooltip("주운 장비 · 가방 가득 참 안내 (없으면 숨김)")]
        [SerializeField] TMP_Text equipText;
        [SerializeField] Button retryButton;
        [SerializeField] Button lobbyButton;
        [SerializeField] Color clearColor = new Color(0.9f, 0.73f, 0.25f, 1f);
        [SerializeField] Color failColor = new Color(0.85f, 0.3f, 0.33f, 1f);

        public event Action RetryClicked;
        public event Action LobbyClicked;

        void Awake()
        {
            if (retryButton != null)
                retryButton.onClick.AddListener(() => RetryClicked?.Invoke());
            if (lobbyButton != null)
                lobbyButton.onClick.AddListener(() => LobbyClicked?.Invoke());
            gameObject.SetActive(false);
        }

        /// <summary>주운 장비 글 (빈 글이면 숨김)</summary>
        public void SetEquipment(string text)
        {
            if (equipText == null) return;
            equipText.gameObject.SetActive(!string.IsNullOrEmpty(text));
            equipText.text = text ?? "";
        }

        /// <param name="gaveUp">일시정지에서 로비로 나가 포기했을 때 (제목 "봉인 포기")</param>
        public void Show(bool cleared, int wave, int waveCount, int kills, float seconds, int grudge, string grudgeStage, int yeopjeon, bool gaveUp = false)
        {
            if (titleText != null)
            {
                titleText.text = cleared ? "봉인 성공" : gaveUp ? "봉인 포기" : "봉인 실패";
                titleText.color = cleared ? clearColor : failColor;
            }
            if (stageText != null) stageText.text = $"{stageName} · 웨이브 {wave}/{waveCount}";
            int t = Mathf.Max(0, Mathf.FloorToInt(seconds));
            string[] vals = { $"{kills}", $"{t / 60:00}:{t % 60:00}", $"{grudge} ({grudgeStage})", $"+{yeopjeon}" };
            for (int i = 0; statValues != null && i < statValues.Length; i++)
                if (statValues[i] != null) statValues[i].text = i < vals.Length ? vals[i] : "";
            gameObject.SetActive(true);
        }
    }
}
