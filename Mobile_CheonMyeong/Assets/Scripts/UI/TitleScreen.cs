using UnityEngine;
using UnityEngine.EventSystems;

namespace CheonMyeong
{
    /// <summary>
    /// 타이틀: 화면 아무 곳이나 누르면 로비로 간다. "누르면 시작" 글자는 깜빡인다.
    /// 화면 전체를 덮는 투명 Image(Raycast Target 켜짐)에 붙인다.
    /// </summary>
    public class TitleScreen : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] CanvasGroup tapHint;
        [SerializeField, Min(0.1f)] float blinkSpeed = 2f;

        bool _leaving;

        void Update()
        {
            if (tapHint != null)
                tapHint.alpha = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * blinkSpeed));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_leaving) return;
            _leaving = true;
            SceneFlow.GoDirect(SceneFlow.Lobby);
        }
    }
}
