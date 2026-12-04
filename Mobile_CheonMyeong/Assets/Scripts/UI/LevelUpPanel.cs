using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 레벨업 선택 창. 세로로 긴 부적 카드(가로로 나란히)를 눌러 선택지 하나를 고른다. 버튼 수만큼 선택지를 보여 준다.
    /// 카드: 아이콘 / 이름 / 설명 / 단계 글(신통력 단계 자리, 임시 카드에는 숨김).
    /// </summary>
    public class LevelUpPanel : MonoBehaviour
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] Button[] optionButtons;
        [SerializeField] TMP_Text[] optionLabels;
        [SerializeField] TMP_Text[] optionDescriptions;
        [Tooltip("신통력 단계 (Lv.1 → 2) 자리. 임시 카드에서는 숨긴다")]
        [SerializeField] TMP_Text[] optionLevels;

        readonly List<LevelUpOption> _shown = new List<LevelUpOption>();

        public event Action<LevelUpOption> Chosen;

        void Awake()
        {
            for (int i = 0; i < optionButtons.Length; i++)
            {
                int index = i;
                optionButtons[i].onClick.AddListener(() => Choose(index));
            }
            gameObject.SetActive(false);
        }

        public void Show(int level, IReadOnlyList<LevelUpOption> options)
        {
            _shown.Clear();
            _shown.AddRange(options);
            if (titleText != null)
                titleText.text = "레벨업! 하나를 고르세요";
            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool has = i < _shown.Count;
                optionButtons[i].gameObject.SetActive(has);
                if (!has) continue;
                if (i < optionLabels.Length && optionLabels[i] != null)
                    optionLabels[i].text = _shown[i].label;
                if (optionDescriptions != null && i < optionDescriptions.Length && optionDescriptions[i] != null)
                    optionDescriptions[i].text = _shown[i].description;
                if (optionLevels != null && i < optionLevels.Length && optionLevels[i] != null)
                    optionLevels[i].gameObject.SetActive(false);
            }
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        void Choose(int index)
        {
            if (index < _shown.Count)
                Chosen?.Invoke(_shown[index]);
        }
    }
}
