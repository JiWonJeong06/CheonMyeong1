using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 레벨업 선택 창. 세로로 긴 부적 카드(가로로 나란히)를 눌러 신통력 하나를 고른다. 리롤 없음.
    /// 카드: 아이콘 / 이름 / 설명(다음 단계) / 단계 글(새로 얻음 · Lv.n → n+1 · 각성). 아래 글: 지금 칸 현황.
    /// </summary>
    public class LevelUpPanel : MonoBehaviour
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] Button[] optionButtons;
        [SerializeField] TMP_Text[] optionLabels;
        [SerializeField] TMP_Text[] optionDescriptions;
        [Tooltip("신통력 단계 (새로 얻음 · Lv.1 → 2 · 각성)")]
        [SerializeField] TMP_Text[] optionLevels;
        [SerializeField] Image[] optionIcons;
        [Tooltip("카드 위아래 띠 (각성 카드는 금색)")]
        [SerializeField] Image[] optionBands;
        [SerializeField] Color bandColor = new Color(0.71f, 0.17f, 0.23f, 1f);
        [SerializeField] Color awakenBandColor = new Color(0.95f, 0.75f, 0.25f, 1f);
        [Tooltip("아래 안내 (칸 현황)")]
        [SerializeField] TMP_Text noteText;

        readonly List<SintongChoice> _shown = new List<SintongChoice>();
        // 씬에 놓인 카드 x 위치 (카드가 2장 · 1장일 때 가운데로 모으는 기준)
        float[] _baseX;
        float _centerX, _spacing;

        public event Action<SintongChoice> Chosen;

        void Awake()
        {
            for (int i = 0; i < optionButtons.Length; i++)
            {
                int index = i;
                optionButtons[i].onClick.AddListener(() => Choose(index));
            }
            gameObject.SetActive(false);
        }

        public void Show(int level, IReadOnlyList<SintongChoice> options, string note, string title = null)
        {
            _shown.Clear();
            _shown.AddRange(options);
            if (titleText != null)
                titleText.text = string.IsNullOrEmpty(title) ? "레벨업! 하나를 고르세요" : title;
            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool has = i < _shown.Count;
                optionButtons[i].gameObject.SetActive(has);
                if (!has) continue;
                PlaceCard(i, Mathf.Min(_shown.Count, optionButtons.Length));
                var c = _shown[i];
                var d = c.data;
                if (i < optionLabels.Length && optionLabels[i] != null)
                    optionLabels[i].text = c.IsAwakening ? d.displayName + " 각성" : d.displayName;
                if (optionDescriptions != null && i < optionDescriptions.Length && optionDescriptions[i] != null)
                    optionDescriptions[i].text = d.Description(c.toLevel);
                if (optionLevels != null && i < optionLevels.Length && optionLevels[i] != null)
                {
                    optionLevels[i].gameObject.SetActive(true);
                    optionLevels[i].text = c.IsNew ? "새로 얻음" : c.IsAwakening ? "각성!" : $"Lv.{c.fromLevel} → {c.toLevel}";
                }
                if (optionIcons != null && i < optionIcons.Length && optionIcons[i] != null)
                {
                    optionIcons[i].sprite = d.icon;
                    optionIcons[i].enabled = d.icon != null;
                }
                if (optionBands != null)
                    for (int b = i * 2; b < i * 2 + 2 && b < optionBands.Length; b++)
                        if (optionBands[b] != null) optionBands[b].color = c.IsAwakening ? awakenBandColor : bandColor;
            }
            if (noteText != null) noteText.text = note;
            gameObject.SetActive(true);
        }

        /// <summary>보이는 카드 수에 맞춰 가운데 정렬 (간격은 씬에 놓인 카드 간격 그대로)</summary>
        void PlaceCard(int i, int shownCount)
        {
            if (_baseX == null)
            {
                int n = optionButtons.Length;
                _baseX = new float[n];
                float sum = 0f;
                for (int k = 0; k < n; k++)
                {
                    _baseX[k] = ((RectTransform)optionButtons[k].transform).anchoredPosition.x;
                    sum += _baseX[k];
                }
                _centerX = n > 0 ? sum / n : 0f;
                _spacing = n > 1 ? (_baseX[n - 1] - _baseX[0]) / (n - 1) : 0f;
            }
            var rt = (RectTransform)optionButtons[i].transform;
            Vector2 pos = rt.anchoredPosition;
            pos.x = _centerX + (i - (shownCount - 1) * 0.5f) * _spacing;
            rt.anchoredPosition = pos;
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
