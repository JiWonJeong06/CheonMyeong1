using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 회사 로고 (2026-12-05): 앱을 켜면 맨 먼저 나오는 Splash 씬. 로고가 서서히 나타났다(페이드 인) 잠깐 머물고
    /// 서서히 사라진 뒤(페이드 아웃) 타이틀로 간다. 화면을 누르면 건너뛴다. 배경은 로딩 화면과 같은 #090909.
    /// </summary>
    public class SplashScreen : MonoBehaviour
    {
        [SerializeField] Graphic logo;
        [SerializeField, Min(0)] float waitBefore = 0.3f;
        [SerializeField, Min(0.01f)] float fadeInSeconds = 0.6f;
        [SerializeField, Min(0)] float holdSeconds = 1.2f;
        [SerializeField, Min(0.01f)] float fadeOutSeconds = 0.6f;
        [SerializeField, Min(0)] float waitAfter = 0.2f;
        [Tooltip("화면을 누르면 건너뛰기")]
        [SerializeField] bool tapToSkip = true;

        bool _skip, _leaving;

        IEnumerator Start()
        {
            Time.timeScale = 1f;
            if (logo is Image img && img.sprite == null) img.enabled = false; // 로고 그림을 아직 안 넣었으면 흰 네모 대신 빈 화면
            SetAlpha(0f);
            yield return Wait(waitBefore);
            yield return Fade(0f, 1f, fadeInSeconds);
            yield return Wait(holdSeconds);
            // 눌러서 건너뛰어도 사라지는 것은 지금 밝기에서 끝까지 보여 준다
            yield return Fade(logo != null ? logo.color.a : 1f, 0f, _skip ? fadeOutSeconds * 0.5f : fadeOutSeconds);
            yield return Wait(waitAfter);
            Leave();
        }

        void Update()
        {
            var p = Pointer.current;
            if (tapToSkip && !_leaving && p != null && p.press.wasReleasedThisFrame) _skip = true;
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !_skip; t += Time.unscaledDeltaTime) yield return null;
        }

        IEnumerator Fade(float from, float to, float seconds)
        {
            bool appearing = to > from;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (_skip && appearing) yield break; // 나타나는 중에 누르면 그 밝기에서 바로 사라지기로
                SetAlpha(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            SetAlpha(to);
        }

        void SetAlpha(float a)
        {
            if (logo == null) return;
            var c = logo.color;
            c.a = a;
            logo.color = c;
        }

        void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            SceneManager.LoadScene(SceneFlow.Title);
        }
    }
}
