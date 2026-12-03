using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CheonMyeong
{
    /// <summary>
    /// 타이틀: 화면을 누르면 입춘대길 대문이 열리는 애니메이션을 한 번 재생하고 로비로 간다.
    /// 누르기 전에는 대문이 닫힌 첫 그림에 멈춰 있다. "누르면 시작" 글자는 깜빡인다.
    /// 화면 전체를 덮는 투명 Image(Raycast Target 켜짐)에 붙인다.
    /// </summary>
    public class TitleScreen : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] CanvasGroup tapHint;
        [SerializeField, Min(0.1f)] float blinkSpeed = 2f;
        [Tooltip("대문 애니메이션 (처음엔 꺼 두고, 누르면 켠다)")]
        [SerializeField] FrameLoop gate;
        [Tooltip("대문이 다 열린 뒤 로비로 가기 전 잠깐 기다리는 시간 (초)")]
        [SerializeField, Min(0f)] float holdAfterOpen = 0.3f;

        bool _leaving;

        void Start()
        {
            if (gate != null) gate.enabled = false; // 닫힌 첫 그림에서 멈춤
        }

        void Update()
        {
            if (tapHint != null && !_leaving)
                tapHint.alpha = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * blinkSpeed));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_leaving) return;
            _leaving = true;
            StartCoroutine(OpenAndGo());
        }

        IEnumerator OpenAndGo()
        {
            if (tapHint != null) tapHint.alpha = 0f;
            float wait = 0f;
            if (gate != null)
            {
                gate.enabled = true; // OnEnable에서 첫 그림부터 한 번 재생
                wait = gate.Duration;
            }
            yield return new WaitForSecondsRealtime(wait + holdAfterOpen);
            SceneFlow.GoDirect(SceneFlow.Lobby);
        }
    }
}
