using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CheonMyeong
{
    /// <summary>
    /// 로딩: SceneFlow.Next 씬을 불러오면서 진행 바를 채운다. 너무 빨리 끝나도 최소 시간은 보여 준다.
    /// 다 불러오면 로딩 화면(이 Canvas)은 다음 씬 위에 남아 있다가, 게임이면 맵·길찾기 준비가 끝난 뒤
    /// 게임을 시작시키고(GameManager.BeginRun) 사라진다. 로딩 중에는 게임이 시작되지 않는다.
    /// 가운데 그림(Mudang_Loading)은 돌리지 않고, 아래 글이 「로딩중. → 로딩중.. → 로딩중...」으로 되풀이된다 (2026-12-05, 진행 바 없음).
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        [SerializeField] RectTransform progressFill;
        [Tooltip("로딩 화면을 보여 주는 최소 시간 (초). 빨리 불러와도 이만큼은 기다린다")]
        [SerializeField, Min(0)] float minimumSeconds = 3f;
        [Tooltip("점이 바뀌는 글 (비우면 안 바꿈)")]
        [SerializeField] TMP_Text loadingText;
        [SerializeField] string loadingWord = "로딩중";
        [Tooltip("점 하나가 늘어나는 간격 (초)")]
        [SerializeField, Min(0.05f)] float dotSeconds = 0.4f;
        [SerializeField, Min(1)] int maxDots = 3;
        [Tooltip("다음 씬 위에 덮어 둘 때 Canvas 정렬 (다른 UI보다 위)")]
        [SerializeField] int coverSortingOrder = 1000;
        [Tooltip("게임 준비를 기다리는 최대 시간 (초, 넘으면 그냥 시작)")]
        [SerializeField, Min(1f)] float readyTimeout = 10f;

        int _shownDots = -1;

        void Update()
        {
            if (loadingText == null) return;
            int dots = 1 + (int)(Time.unscaledTime / dotSeconds) % maxDots;
            if (dots == _shownDots) return;
            _shownDots = dots;
            // 안 보이는 점으로 글 폭을 맞춰 가운데 정렬이 흔들리지 않게
            loadingText.text = loadingWord + new string('.', dots) + "<alpha=#00>" + new string('.', maxDots - dots);
        }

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

            // 로딩 화면을 다음 씬 위에 남긴다 (씬이 바뀌어도 지워지지 않게)
            bool toGame = SceneFlow.Next == SceneFlow.Game;
            SceneFlow.HoldGameStart = toGame;
            GameObject cover = transform.root.gameObject;
            var canvas = cover.GetComponent<Canvas>();
            if (canvas != null) canvas.sortingOrder = coverSortingOrder;
            DontDestroyOnLoad(cover);

            op.allowSceneActivation = true;
            while (!op.isDone)
                yield return null;

            if (toGame)
            {
                // 게임 씬의 Awake·Start(맵·길찾기·풀 준비)가 끝날 때까지 기다린다
                float waited = 0f;
                while ((GameManager.Instance == null || !GameManager.Instance.ReadyToBegin) && waited < readyTimeout)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
                yield return null; // 첫 화면을 한 번 그린 뒤
                if (GameManager.Instance != null)
                    GameManager.Instance.BeginRun();
                SceneFlow.HoldGameStart = false;
            }
            Destroy(cover);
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
