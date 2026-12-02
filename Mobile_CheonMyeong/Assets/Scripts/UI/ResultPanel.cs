using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 결과 창: 클리어 또는 쓰러짐, 기록, 다시 하기 버튼.
    /// </summary>
    public class ResultPanel : MonoBehaviour
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text detailText;
        [SerializeField] Button retryButton;

        public event Action RetryClicked;

        void Awake()
        {
            if (retryButton != null)
                retryButton.onClick.AddListener(() => RetryClicked?.Invoke());
            gameObject.SetActive(false);
        }

        public void Show(bool cleared, int wave, int waveCount, int level, int kills, int grudge)
        {
            if (titleText != null)
                titleText.text = cleared ? "클리어" : "쓰러짐";
            if (detailText != null)
                detailText.text = $"{wave} / {waveCount} 웨이브\nLv.{level}\n퇴마 {kills}\n원한 {grudge}";
            gameObject.SetActive(true);
        }
    }
}
