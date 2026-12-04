using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 한쪽 방향(예: 위아래)으로만 스크롤하는 ScrollRect. 다른 방향으로 민 것은 부모에게 넘긴다.
    /// 로비 영웅 격자처럼 좌우로 넘기는 화면(LobbyPager) 안에 있어도 좌우로 밀면 화면이 넘어간다.
    /// Inspector 값은 보통 ScrollRect와 같다.
    /// </summary>
    public class PassThroughScrollRect : ScrollRect
    {
        bool _toParent;

        public override void OnInitializePotentialDrag(PointerEventData e)
        {
            ExecuteEvents.ExecuteHierarchy(Parent, e, ExecuteEvents.initializePotentialDrag);
            base.OnInitializePotentialDrag(e);
        }

        public override void OnBeginDrag(PointerEventData e)
        {
            bool sideways = Mathf.Abs(e.delta.x) > Mathf.Abs(e.delta.y);
            _toParent = (vertical && !horizontal && sideways) || (horizontal && !vertical && !sideways);
            if (_toParent) ExecuteEvents.ExecuteHierarchy(Parent, e, ExecuteEvents.beginDragHandler);
            else base.OnBeginDrag(e);
        }

        public override void OnDrag(PointerEventData e)
        {
            if (_toParent) ExecuteEvents.ExecuteHierarchy(Parent, e, ExecuteEvents.dragHandler);
            else base.OnDrag(e);
        }

        public override void OnEndDrag(PointerEventData e)
        {
            if (_toParent) ExecuteEvents.ExecuteHierarchy(Parent, e, ExecuteEvents.endDragHandler);
            else base.OnEndDrag(e);
            _toParent = false;
        }

        GameObject Parent => transform.parent != null ? transform.parent.gameObject : null;
    }
}
