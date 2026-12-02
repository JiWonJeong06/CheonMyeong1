using UnityEngine;
using UnityEngine.EventSystems;

namespace CheonMyeong
{
    /// <summary>
    /// 떠다니는 조이스틱. 화면을 누른 자리에 조이스틱이 생기고, 끌면 그 방향으로 이동한다.
    /// 화면 전체를 덮는 투명 Image(Raycast Target 켜짐)에 붙이고, 자식으로 Background·Handle을 둔다.
    /// </summary>
    public class FloatingJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] RectTransform background;
        [SerializeField] RectTransform handle;
        [Tooltip("손잡이가 움직일 수 있는 최대 거리 (캔버스 단위)")]
        [SerializeField, Min(1)] float handleRange = 40f;
        [Tooltip("이 비율보다 적게 끌면 멈춘 것으로 본다")]
        [SerializeField, Range(0, 1)] float deadZone = 0.1f;

        RectTransform _area;
        int _pointerId = int.MinValue;

        /// <summary>이동 방향. 길이는 0~1.</summary>
        public Vector2 Direction { get; private set; }

        void Awake()
        {
            _area = (RectTransform)transform;
            Show(false);
        }

        void OnDisable()
        {
            Release();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != int.MinValue)
                return;
            _pointerId = eventData.pointerId;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                background.anchoredPosition = local;
                handle.anchoredPosition = Vector2.zero;
            }
            Show(true);
            Direction = Vector2.zero;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId)
                return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;

            Vector2 offset = Vector2.ClampMagnitude(local - background.anchoredPosition, handleRange);
            handle.anchoredPosition = offset;
            Vector2 dir = offset / handleRange;
            Direction = dir.magnitude < deadZone ? Vector2.zero : dir;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _pointerId)
                Release();
        }

        void Release()
        {
            _pointerId = int.MinValue;
            Direction = Vector2.zero;
            if (handle != null)
                handle.anchoredPosition = Vector2.zero;
            Show(false);
        }

        void Show(bool visible)
        {
            if (background != null)
                background.gameObject.SetActive(visible);
        }
    }
}
