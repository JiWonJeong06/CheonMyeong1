using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 그림 여러 장을 차례로 넘긴다 (UI Image 또는 SpriteRenderer). 타이틀 대문, 로딩, 로비 캐릭터 미리보기 등.
    /// </summary>
    public class FrameLoop : MonoBehaviour
    {
        [SerializeField] Image image;
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Sprite[] frames;
        [SerializeField, Min(0.1f)] float fps = 8f;
        [Tooltip("끄면 마지막 그림에서 멈춘다")]
        [SerializeField] bool loop = true;
        [Tooltip("멈춘 시간에도 움직인다 (일시정지 화면용)")]
        [SerializeField] bool unscaledTime = true;

        float _t;

        /// <summary>한 번 재생하는 데 걸리는 시간 (초)</summary>
        public float Duration => frames != null && frames.Length > 0 ? frames.Length / Mathf.Max(0.1f, fps) : 0f;

        public void SetFrames(Sprite[] newFrames, float newFps)
        {
            frames = newFrames;
            fps = Mathf.Max(0.1f, newFps);
            _t = 0f;
            Apply(0);
        }

        void OnEnable()
        {
            _t = 0f;
            Apply(0);
        }

        void Update()
        {
            if (frames == null || frames.Length == 0) return;
            _t += unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            int i = Mathf.FloorToInt(_t * fps);
            i = loop ? i % frames.Length : Mathf.Min(i, frames.Length - 1);
            Apply(i);
        }

        void Apply(int i)
        {
            if (frames == null || frames.Length == 0 || i >= frames.Length) return;
            if (image != null) image.sprite = frames[i];
            if (spriteRenderer != null) spriteRenderer.sprite = frames[i];
        }
    }
}
