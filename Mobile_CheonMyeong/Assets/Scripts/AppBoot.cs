using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace CheonMyeong
{
    /// <summary>
    /// 앱이 켜질 때 한 번: 초당 60장으로 그린다 (안드로이드 기본값은 30장이라 끊겨 보이고 눈이 피곤함).
    /// 씬마다: 누르다가 손가락이 조금 움직여도 "끌기"로 바뀌지 않게, 끌기로 보는 거리를 화면 밀도에 맞춘다
    /// (기본 10px은 고해상도 폰에서 너무 작아 버튼 누름이 끌기로 바뀌거나 빗나감).
    /// </summary>
    public static class AppBoot
    {
        public const int TargetFps = 60;
        /// <summary>끌기로 보는 거리 (인치). 0.06인치 ≈ 1.5mm</summary>
        public const float DragThresholdInches = 0.06f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFps;
            SceneManager.sceneLoaded += (_, __) => FixDragThreshold();
        }

        static void FixDragThreshold()
        {
            var es = EventSystem.current != null ? EventSystem.current : Object.FindAnyObjectByType<EventSystem>();
            if (es == null) return;
            float dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
            es.pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt(dpi * DragThresholdInches));
        }
    }
}
