using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 월간 출석 창: 하루에 한 칸씩 1일째부터 받는다 (매달 1일에 처음부터, 기기 날짜 기준).
    /// 칸은 씬에 둔 칸 하나(꺼 둠)를 칸 수만큼 복제한다. 자식 Day(TMP) · Reward(TMP) · Done(TMP).
    /// 여는 버튼에 「받을 것 있음」 점이 붙는다.
    /// </summary>
    public class AttendancePanel : MonoBehaviour
    {
        [SerializeField] ShopConfig config;
        [SerializeField] CharacterCatalog catalog;
        [Tooltip("여는 버튼 (시작 화면)")]
        [SerializeField] Button openButton;
        [Tooltip("오늘 받을 것이 있을 때 보이는 점")]
        [SerializeField] GameObject openDot;
        [SerializeField] Button[] closeButtons;
        [SerializeField] TMP_Text titleText;
        [SerializeField] Image cellTemplate;
        [SerializeField] Button claimButton;
        [SerializeField] TMP_Text claimLabel;
        [Tooltip("받은 보상 · 안내")]
        [SerializeField] TMP_Text noteText;
        [SerializeField] Color doneColor = new Color(0.11f, 0.11f, 0.14f, 1f);
        [SerializeField] Color todayColor = new Color(0.71f, 0.17f, 0.23f, 1f);
        [SerializeField] Color normalColor = new Color(0.19f, 0.19f, 0.24f, 1f);
        [Tooltip("7일째마다 (다이아 칸) 테두리 느낌으로 쓰는 색")]
        [SerializeField] Color weekColor = new Color(0.3f, 0.26f, 0.16f, 1f);

        readonly List<Image> _cells = new List<Image>();
        string _lastNote = "";

        void Awake()
        {
            if (openButton != null) openButton.onClick.AddListener(Open);
            for (int i = 0; closeButtons != null && i < closeButtons.Length; i++)
                if (closeButtons[i] != null) closeButtons[i].onClick.AddListener(Close);
            if (claimButton != null) claimButton.onClick.AddListener(Claim);
            SaveData.Changed += RefreshDot;
            RefreshDot();
            gameObject.SetActive(false);
        }

        void OnDestroy() { SaveData.Changed -= RefreshDot; }

        int Days => config != null ? config.AttendanceDays : 0;

        void RefreshDot()
        {
            if (openDot != null) openDot.SetActive(Days > 0 && SaveData.Current.CanClaimAttendance(Days));
        }

        public void Open()
        {
            _lastNote = "";
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close() { gameObject.SetActive(false); }

        void EnsureCells()
        {
            if (cellTemplate == null) return;
            cellTemplate.gameObject.SetActive(false);
            while (_cells.Count < Days)
            {
                var c = Instantiate(cellTemplate, cellTemplate.transform.parent);
                c.name = "Day_" + (_cells.Count + 1);
                _cells.Add(c);
            }
        }

        void Refresh()
        {
            RefreshDot();
            if (config == null) return;
            EnsureCells();
            var save = SaveData.Current;
            int got = save.AttendanceProgress;
            bool can = save.CanClaimAttendance(Days);
            var cfg = catalog != null ? catalog.equipment : null;
            if (titleText != null) titleText.text = $"월간 출석 · {System.DateTime.Now.Month}월";
            for (int i = 0; i < _cells.Count; i++)
            {
                var c = _cells[i];
                bool has = i < Days;
                c.gameObject.SetActive(has);
                if (!has) continue;
                var r = config.attendance[i];
                bool done = i < got;
                bool today = can && i == got;
                c.color = done ? doneColor : today ? todayColor : (i + 1) % 7 == 0 ? weekColor : normalColor;
                SetText(c.transform, "Day", $"{i + 1}일");
                SetText(c.transform, "Reward", Rewards.Label(r, cfg).Replace(" ", "\n"));
                var doneT = c.transform.Find("Done");
                if (doneT != null) doneT.gameObject.SetActive(done);
            }
            if (claimButton != null) claimButton.interactable = can;
            if (claimLabel != null) claimLabel.text = can ? $"{got + 1}일째 받기" : got >= Days ? "이번 달 모두 받음" : "내일 다시";
            if (noteText != null)
                noteText.text = _lastNote.Length > 0 ? _lastNote : "하루 한 칸 · 매달 1일에 처음부터 (기기 날짜 기준)";
        }

        static void SetText(Transform root, string child, string text)
        {
            var t = root.Find(child);
            if (t != null && t.TryGetComponent<TMP_Text>(out var tmp)) tmp.text = text;
        }

        void Claim()
        {
            var save = SaveData.Current;
            if (config == null || !save.CanClaimAttendance(Days)) { Sound.Play(Sfx.UiClick, 0.7f); return; }
            int i = save.MarkAttendance();
            string got = Rewards.Grant(config.attendance[i], catalog != null ? catalog.equipment : null, false);
            save.Save();
            _lastNote = $"{i + 1}일째 보상: {got}";
            Sound.Play(Sfx.BellRise);
            Refresh();
        }
    }
}
