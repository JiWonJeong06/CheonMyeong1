using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CheonMyeong
{
    /// <summary>
    /// 시작 화면 맵 그림 위에서 좌우로 밀면 스테이지를 바꾼다 (로비 화면 넘기기와 따로).
    /// 이 오브젝트가 끌기를 받으므로 맵 위에서 민 것은 로비 화면이 넘어가지 않는다.
    /// 더 갈 스테이지가 없으면 그림이 살짝 밀렸다가 돌아온다.
    /// </summary>
    public class StageMapSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Tooltip("끄는 동안 따라 움직이는 그림")]
        [SerializeField] RectTransform art;
        [Tooltip("이만큼(UI 단위) 넘게 밀면 스테이지를 바꾼다")]
        [SerializeField, Min(1f)] float threshold = 50f;
        [Tooltip("끝에서 따라 움직이는 비율 (작을수록 덜 밀림)")]
        [SerializeField, Range(0f, 1f)] float edgeFollow = 0.3f;
        [SerializeField, Min(0.01f)] float returnSeconds = 0.18f;

        /// <summary>-1 = 이전 스테이지, +1 = 다음 스테이지. 바꿀 수 있으면 true를 돌려준다.</summary>
        public Func<int, bool> CanMove;
        public event Action<int> Moved;

        Vector2 _home;
        float _startX, _offset, _from, _t = 1f;
        bool _dragging;

        void Awake()
        {
            if (art != null) _home = art.anchoredPosition;
        }

        void Update()
        {
            if (art == null || _dragging || _t >= 1f) return;
            _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / returnSeconds);
            float k = 1f - (1f - _t) * (1f - _t);
            SetOffset(Mathf.Lerp(_from, 0f, k));
        }

        void SetOffset(float x)
        {
            _offset = x;
            if (art != null) art.anchoredPosition = _home + new Vector2(x, 0f);
        }

        float LocalX(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out Vector2 p);
            return p.x;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            _dragging = true;
            _startX = LocalX(e) - _offset;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_dragging) return;
            float d = LocalX(e) - _startX;
            int dir = d < 0f ? 1 : -1;
            bool can = CanMove != null && CanMove(dir);
            SetOffset(can ? d : d * edgeFollow);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_dragging) return;
            _dragging = false;
            int dir = _offset < 0f ? 1 : -1;
            if (Mathf.Abs(_offset) > threshold && CanMove != null && CanMove(dir))
                Moved?.Invoke(dir);
            _from = _offset;
            _t = 0f;
        }
    }
}
