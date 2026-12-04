using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CheonMyeong
{
    /// <summary>
    /// 로딩: SceneFlow.Next 씬을 불러오면서 진행 바를 채운다. 너무 빨리 끝나도 최소 시간은 보여 준다.
    /// 다 불러오면 로딩 화면(이 Canvas)은 다음 씬 위에 남아 있다가, 게임이면 맵·길찾기 준비가 끝난 뒤
    /// 게임을 시작시키고(GameManager.BeginRun) 사라진다. 로딩 중에는 게임이 시작되지 않는다.
    /// 가운데 태극(지금은 자리 표시용 그림)을 천천히 돌린다.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        [SerializeField] RectTransform progressFill;
        [SerializeField, Min(0)] float minimumSeconds = 1f;
        [Tooltip("돌릴 그림 (태극)")]
        [SerializeField] RectTransform spinner;
        [Tooltip("초당 도는 각도 (음수 = 시계 방향)")]
        [SerializeField] float spinDegreesPerSecond = -60f;
        [Tooltip("다음 씬 위에 덮어 둘 때 Canvas 정렬 (다른 UI보다 위)")]
        [SerializeField] int coverSortingOrder = 1000;
        [Tooltip("게임 준비를 기다리는 최대 시간 (초, 넘으면 그냥 시작)")]
        [SerializeField, Min(1f)] float readyTimeout = 10f;

        void Update()
        {
            if (spinner != null) spinner.Rotate(0f, 0f, spinDegreesPerSecond * Time.unscaledDeltaTime);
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
