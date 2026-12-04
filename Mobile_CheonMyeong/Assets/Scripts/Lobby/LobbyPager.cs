using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 화면 넘기기 (탕탕특공대식): 좌우로 밀면 옆 화면으로, 아래 탭을 누르면 그 화면으로 미끄러진다.
    /// 화면들은 viewport 너비에 맞춰 가로로 나란히 놓인다 (폰마다 너비가 달라 실행 중에 맞춤).
    /// </summary>
    public class LobbyPager : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] RectTransform viewport;
        [SerializeField] RectTransform content;
        [Tooltip("왼쪽부터: 상점 · 영웅 · 시작 · 스토리 · Coming Soon")]
        [SerializeField] RectTransform[] pages;
        [SerializeField] Button[] tabs;
        [SerializeField] Image[] tabImages;
        [SerializeField] TMP_Text[] tabLabels;
        [Tooltip("고른 칸 위쪽 진한 선 (고른 칸만 켜짐)")]
        [SerializeField] GameObject[] tabTopLines;
        [Tooltip("칸 그림 (비워 두면 색만 바꾼다)")]
        [SerializeField] Sprite tabNormal;
        [SerializeField] Sprite tabSelected;
        [SerializeField] Color tabColorNormal = new Color(0.129f, 0.129f, 0.165f, 1f);
        [SerializeField] Color tabColorSelected = new Color(0.71f, 0.17f, 0.23f, 1f);
        [SerializeField] Color tabLabelNormal = new Color(0.62f, 0.62f, 0.68f, 1f);
        [SerializeField] Color tabLabelSelected = new Color(0.96f, 0.94f, 0.9f, 1f);
        [Tooltip("처음 보여 줄 화면 (2 = 시작)")]
        [SerializeField, Min(0)] int startPage = 2;
        [Tooltip("미끄러지는 시간 (초)")]
        [SerializeField, Min(0.01f)] float snapSeconds = 0.22f;
        [Tooltip("화면 너비의 이만큼 넘게 밀면 옆 화면으로")]
        [SerializeField, Range(0.05f, 0.5f)] float pageThreshold = 0.2f;
        [Tooltip("빠르게 튕기면(초당 화면 너비 배수) 조금만 밀어도 넘어감")]
        [SerializeField, Min(0)] float flickSpeed = 1.2f;

        int _page;
        float _width = -1f;
        bool _dragging;
        float _dragStartX, _contentStartX, _lastX, _lastTime, _velocity;
        float _animFrom, _animTo, _animT = 1f;

        public int Page => _page;

        void Awake()
        {
            for (int i = 0; tabs != null && i < tabs.Length; i++)
            {
                int k = i;
                if (tabs[i] != null) tabs[i].onClick.AddListener(() => GoTo(k));
            }
            _page = Mathf.Clamp(startPage, 0, Mathf.Max(0, pages.Length - 1));
        }

        void Start()
        {
            Layout();
            SetX(-_page * _width);
            RefreshTabs();
        }

        void LateUpdate()
        {
            if (!Mathf.Approximately(viewport.rect.width, _width))
            {
                Layout();
                if (!_dragging) { _animT = 1f; SetX(-_page * _width); }
            }
            if (_animT < 1f && !_dragging)
            {
                _animT = Mathf.Min(1f, _animT + Time.unscaledDeltaTime / snapSeconds);
                float k = 1f - (1f - _animT) * (1f - _animT) * (1f - _animT); // 끝에서 천천히
                SetX(Mathf.Lerp(_animFrom, _animTo, k));
            }
        }

        void Layout()
        {
            _width = viewport.rect.width;
            for (int i = 0; i < pages.Length; i++)
            {
                var p = pages[i];
                if (p == null) continue;
                p.anchorMin = new Vector2(0f, 0f);
                p.anchorMax = new Vector2(0f, 1f);
                p.pivot = new Vector2(0f, 0.5f);
                p.sizeDelta = new Vector2(_width, 0f);
                p.anchoredPosition = new Vector2(i * _width, 0f);
            }
        }

        void SetX(float x)
        {
            var a = content.anchoredPosition;
            a.x = x;
            content.anchoredPosition = a;
        }

        public void GoTo(int page)
        {
            _page = Mathf.Clamp(page, 0, pages.Length - 1);
            _animFrom = content.anchoredPosition.x;
            _animTo = -_page * _width;
            _animT = 0f;
            RefreshTabs();
        }

        void RefreshTabs()
        {
            for (int i = 0; tabs != null && i < tabs.Length; i++)
            {
                bool on = i == _page;
                if (tabImages != null && i < tabImages.Length && tabImages[i] != null)
                {
                    var sp = on ? tabSelected : tabNormal;
                    if (sp != null) tabImages[i].sprite = sp;
                    tabImages[i].color = on ? tabColorSelected : tabColorNormal;
                }
                if (tabTopLines != null && i < tabTopLines.Length && tabTopLines[i] != null)
                    tabTopLines[i].SetActive(on);
                if (tabLabels != null && i < tabLabels.Length && tabLabels[i] != null)
                    tabLabels[i].color = on ? tabLabelSelected : tabLabelNormal;
            }
        }

        float LocalX(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, e.position, e.pressEventCamera, out Vector2 p);
            return p.x;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (Mathf.Abs(e.delta.x) < Mathf.Abs(e.delta.y)) return; // 세로로 미는 건 무시
            _dragging = true;
            _dragStartX = _lastX = LocalX(e);
            _contentStartX = content.anchoredPosition.x;
            _lastTime = Time.unscaledTime;
            _velocity = 0f;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_dragging) return;
            float x = LocalX(e);
            float dt = Mathf.Max(0.001f, Time.unscaledTime - _lastTime);
            _velocity = Mathf.Lerp(_velocity, (x - _lastX) / dt, 0.5f);
            _lastX = x;
            _lastTime = Time.unscaledTime;
            float target = _contentStartX + (x - _dragStartX);
            float min = -(pages.Length - 1) * _width, max = 0f;
            if (target > max) target = max + (target - max) * 0.35f;     // 끝에서는 덜 밀림
            if (target < min) target = min + (target - min) * 0.35f;
            SetX(target);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_dragging) return;
            _dragging = false;
            float moved = content.anchoredPosition.x - (-_page * _width);
            int next = _page;
            if (moved < -_width * pageThreshold || _velocity < -flickSpeed * _width) next = _page + 1;
            else if (moved > _width * pageThreshold || _velocity > flickSpeed * _width) next = _page - 1;
            if (Mathf.Clamp(next, 0, pages.Length - 1) != _page) Sound.Play(Sfx.PaperFlip, 1f, 0.5f);
            GoTo(next);
        }
    }
}
