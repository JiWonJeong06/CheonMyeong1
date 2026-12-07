using System;
using System.Collections.Generic;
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
        [Tooltip("가방 가득 참 등 안내 글 (없으면 숨김)")]
        [SerializeField] TMP_Text equipText;

        [Header("받은 보상 아이콘 (2026-12-05: 글 대신 아이콘, 누르면 말풍선)")]
        [Tooltip("보상 칸 (Icon · Count 자식). 꺼 두고 실행 중에 복제해 가운데 정렬로 한 줄에 늘어놓는다")]
        [SerializeField] RectTransform rewardTemplate;
        [SerializeField, Min(0)] float rewardGap = 4f;
        [SerializeField] Sprite yeopjeonIcon;
        [SerializeField] Sprite ohsaekIcon;
        [SerializeField] Sprite yeongokIcon;
        [SerializeField] EquipmentConfig equipment;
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

        public struct Reward
        {
            public RewardKind kind;
            public int amount;
            public EquipItem item;
        }

        readonly List<RectTransform> _rewardCells = new List<RectTransform>();

        /// <summary>받은 보상을 아이콘 줄로 (재화는 개수, 장비는 등급 이름)</summary>
        public void SetRewards(List<Reward> rewards)
        {
            if (rewardTemplate == null) return;
            rewardTemplate.gameObject.SetActive(false);
            int n = rewards != null ? rewards.Count : 0;
            while (_rewardCells.Count < n)
            {
                var c = Instantiate(rewardTemplate, rewardTemplate.parent);
                c.name = "Reward_" + (_rewardCells.Count + 1);
                _rewardCells.Add(c);
            }
            float step = rewardTemplate.sizeDelta.x + rewardGap;
            float x0 = rewardTemplate.anchoredPosition.x - step * (n - 1) * 0.5f;
            for (int i = 0; i < _rewardCells.Count; i++)
            {
                var c = _rewardCells[i];
                bool has = i < n;
                c.gameObject.SetActive(has);
                if (!has) continue;
                var r = rewards[i];
                c.anchoredPosition = new Vector2(x0 + step * i, rewardTemplate.anchoredPosition.y);
                Sprite icon;
                string count;
                Color countColor = Color.white;
                if (r.kind == RewardKind.Equipment && r.item != null && equipment != null)
                {
                    var sd = equipment.SlotOf(r.item.slot);
                    var g = equipment.GradeOf(r.item.grade);
                    icon = sd != null ? sd.icon : null;
                    count = g != null ? g.gradeName : "";
                    countColor = equipment.GradeColor(r.item.grade);
                    var item = r.item;
                    InfoTip.Bind(c.gameObject, () => Rewards.Tip(equipment, item));
                }
                else
                {
                    icon = r.kind == RewardKind.Yeopjeon ? yeopjeonIcon : r.kind == RewardKind.Ohsaekcheon ? ohsaekIcon : yeongokIcon;
                    count = $"{r.amount:N0}";
                    var kind = r.kind;
                    int amount = r.amount;
                    InfoTip.Bind(c.gameObject, () => Rewards.Tip(kind, amount));
                }
                var ic = c.Find("Icon");
                if (ic != null && ic.TryGetComponent<Image>(out var im)) { im.sprite = icon; im.enabled = icon != null; }
                var ct = c.Find("Count");
                if (ct != null && ct.TryGetComponent<TMP_Text>(out var tx)) { tx.text = count; tx.color = countColor; }
            }
        }

        /// <summary>안내 글 (빈 글이면 숨김)</summary>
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
