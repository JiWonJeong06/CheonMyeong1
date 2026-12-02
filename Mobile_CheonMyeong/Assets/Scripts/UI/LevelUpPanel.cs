using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 레벨업 선택 창. 버튼을 눌러 선택지 하나를 고른다. 버튼 수만큼 선택지를 보여 준다.
    /// </summary>
    public class LevelUpPanel : MonoBehaviour
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] Button[] optionButtons;
        [SerializeField] TMP_Text[] optionLabels;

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
                titleText.text = $"레벨 업! Lv.{level}";
            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool has = i < _shown.Count;
                optionButtons[i].gameObject.SetActive(has);
                if (has && i < optionLabels.Length && optionLabels[i] != null)
                    optionLabels[i].text = _shown[i].label;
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
