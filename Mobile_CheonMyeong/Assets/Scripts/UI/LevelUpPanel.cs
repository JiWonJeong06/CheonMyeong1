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

        [Header("제한 시간 (2026-12-05)")]
        [Tooltip("남은 시간 막대 (가로로 줄어듦, 왼쪽 기준)")]
        [SerializeField] RectTransform timerFill;
        [SerializeField] TMP_Text timerText;
        [Tooltip("5초 아래로 남으면 이 색")]
        [SerializeField] Color timerWarnColor = new Color(0.95f, 0.35f, 0.35f, 1f);

        [Header("고른 신통력 (아래 줄, 2026-12-05)")]
        [Tooltip("칸 (Icon · Level 자식). 꺼 두고 실행 중에 칸 수만큼 복제해 가운데 정렬로 한 줄에")]
        [SerializeField] RectTransform ownedTemplate;
        [SerializeField, Min(0)] float ownedGap = 4f;
        [SerializeField] Color ownedColor = new Color(0.19f, 0.19f, 0.24f, 1f);
        [SerializeField] Color emptyColor = new Color(0.12f, 0.12f, 0.15f, 0.8f);

        readonly List<SintongChoice> _shown = new List<SintongChoice>();
        readonly List<RectTransform> _ownedCells = new List<RectTransform>();
        float _timeLimit, _timeLeft;
        Color _timerBaseColor = Color.white;
        bool _timerColorRead;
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

        /// <summary>제한 시간을 건다 (0 이하면 없음). Show 다음에 부른다.</summary>
        public void StartTimer(float seconds)
        {
            _timeLimit = _timeLeft = Mathf.Max(0f, seconds);
            if (timerText != null && !_timerColorRead) { _timerBaseColor = timerText.color; _timerColorRead = true; }
            if (timerFill != null) timerFill.gameObject.SetActive(_timeLimit > 0f);
            if (timerText != null) timerText.gameObject.SetActive(_timeLimit > 0f);
            DrawTimer();
        }

        void Update()
        {
            if (_timeLimit <= 0f || _shown.Count == 0) return;
            // 앱을 나갔다 오면 한 번에 크게 줄지 않게 한 프레임 최대 0.1초
            _timeLeft -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            DrawTimer();
            if (_timeLeft <= 0f)
            {
                _timeLimit = 0f;
                Choose(UnityEngine.Random.Range(0, _shown.Count)); // 시간 초과 = 무작위로 하나
            }
        }

        void DrawTimer()
        {
            float k = _timeLimit > 0f ? Mathf.Clamp01(_timeLeft / _timeLimit) : 0f;
            if (timerFill != null) timerFill.anchorMax = new Vector2(k, timerFill.anchorMax.y);
            if (timerText != null)
            {
                timerText.text = $"{Mathf.CeilToInt(Mathf.Max(0f, _timeLeft))}초";
                timerText.color = _timeLeft <= 5f ? timerWarnColor : _timerBaseColor;
            }
        }

        /// <summary>아래 줄: 고른 신통력 (아이콘 + 단계), 빈 칸은 어둡게. 누르면 말풍선.</summary>
        public void SetOwned(IReadOnlyList<PlayerSintong.Owned> owned, int slots)
        {
            if (ownedTemplate == null) return;
            ownedTemplate.gameObject.SetActive(false);
            while (_ownedCells.Count < slots)
            {
                var c = Instantiate(ownedTemplate, ownedTemplate.parent);
                c.name = "Owned_" + (_ownedCells.Count + 1);
                _ownedCells.Add(c);
            }
            float step = ownedTemplate.sizeDelta.x + ownedGap;
            float x0 = ownedTemplate.anchoredPosition.x - step * (slots - 1) * 0.5f;
            for (int i = 0; i < _ownedCells.Count; i++)
            {
                var c = _ownedCells[i];
                bool show = i < slots;
                c.gameObject.SetActive(show);
                if (!show) continue;
                c.anchoredPosition = new Vector2(x0 + step * i, ownedTemplate.anchoredPosition.y);
                var o = owned != null && i < owned.Count ? owned[i] : null;
                if (c.TryGetComponent<Image>(out var bg)) bg.color = o != null ? ownedColor : emptyColor;
                var ic = c.Find("Icon");
                if (ic != null && ic.TryGetComponent<Image>(out var im))
                {
                    im.sprite = o != null ? o.data.icon : null;
                    im.enabled = im.sprite != null;
                }
                var lv = c.Find("Level");
                if (lv != null && lv.TryGetComponent<TMP_Text>(out var tx))
                    tx.text = o == null ? "" : o.data.kind == SintongKind.Attack && o.level >= o.data.MaxLevel && o.level > 5 ? "각성" : $"Lv.{o.level}";
                var data = o != null ? o.data : null;
                int level = o != null ? o.level : 0;
                InfoTip.Bind(c.gameObject, () => data == null ? null : new InfoTip.Content
                {
                    title = $"{data.displayName}  Lv.{level}",
                    body = data.Description(level)
                });
            }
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
            _timeLimit = 0f;
            InfoTip.Hide();
            gameObject.SetActive(false);
        }

        void Choose(int index)
        {
            if (index < _shown.Count)
            {
                _timeLimit = 0f;
                InfoTip.Hide();
                Chosen?.Invoke(_shown[index]);
            }
        }
    }
}
