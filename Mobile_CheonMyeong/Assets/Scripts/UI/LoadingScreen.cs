using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CheonMyeong
{
    /// <summary>
    /// 로딩: SceneFlow.Next 씬을 불러오면서 진행 바를 채운다. 너무 빨리 끝나도 최소 시간은 보여 준다.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        [SerializeField] RectTransform progressFill;
        [SerializeField, Min(0)] float minimumSeconds = 1f;

        IEnumerator Start()
        {
            Time.timeScale = 1f;
            float start = Time.unscaledTime;
            var op = SceneManager.LoadSceneAsync(SceneFlow.Next);
            if (op == null) yield break;
            op.allowSceneActivation = false;
            while (op.progress < 0.9f || Time.unscaledTime - start < minimumSeconds)
            {
                float shown = Mathf.Min(op.progress / 0.9f, (Time.unscaledTime - start) / Mathf.Max(0.01f, minimumSeconds));
                SetFill(shown);
                yield return null;
            }
            SetFill(1f);
            op.allowSceneActivation = true;
        }

        void SetFill(float ratio)
        {
            if (progressFill == null) return;
            var max = progressFill.anchorMax;
            max.x = Mathf.Clamp01(ratio);
            progressFill.anchorMax = max;
        }
    }
}
