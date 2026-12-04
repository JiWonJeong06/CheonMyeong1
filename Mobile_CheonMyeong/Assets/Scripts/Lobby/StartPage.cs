using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 "시작" 화면: 스테이지 맵 그림(좌우로 밀어 스테이지 고르기) + 위치 점 + 스테이지 이름 + 시작 버튼.
    /// 지금은 1스테이지(달밤의 폐장터)만 있다. 출전 영웅은 위쪽 바 프로필로 보여 준다.
    /// </summary>
    public class StartPage : MonoBehaviour
    {
        [System.Serializable]
        public class Stage
        {
            public string mapId = "dalbam";
            public string displayName = "1스테이지 · 달밤의 폐장터";
            public Sprite art;
            [Tooltip("끄면 '준비 중'으로 시작할 수 없다")]
            public bool open = true;
        }

        [SerializeField] Stage[] stages = { new Stage() };
        [SerializeField] StageMapSwipe mapSwipe;
        [SerializeField] Image mapImage;
        [Tooltip("스테이지 위치 점 (스테이지 수만큼 켜짐)")]
        [SerializeField] Image[] dots;
        [SerializeField] Color dotOn = new Color(0.96f, 0.94f, 0.9f, 1f);
        [SerializeField] Color dotOff = new Color(0.35f, 0.35f, 0.4f, 1f);
        [SerializeField] TMP_Text stageNameText;
        [SerializeField] Button startButton;
        [SerializeField] TMP_Text startLabel;

        int _stage;

        void Awake()
        {
            if (startButton != null) startButton.onClick.AddListener(StartGame);
            if (mapSwipe != null)
            {
                mapSwipe.CanMove = dir => _stage + dir >= 0 && _stage + dir < stages.Length;
                mapSwipe.Moved += dir =>
                {
                    _stage = Mathf.Clamp(_stage + dir, 0, stages.Length - 1);
                    Sound.Play(Sfx.PaperFlip, 1f, 0.5f);
                    Refresh();
                };
            }
        }

        void OnEnable() { Refresh(); }

        void Refresh()
        {
            if (stages == null || stages.Length == 0) return;
            var st = stages[_stage];
            if (mapImage != null && st.art != null) mapImage.sprite = st.art;
            if (stageNameText != null) stageNameText.text = st.displayName;
            for (int i = 0; dots != null && i < dots.Length; i++)
            {
                if (dots[i] == null) continue;
                dots[i].gameObject.SetActive(i < stages.Length);
                dots[i].color = i == _stage ? dotOn : dotOff;
            }
            bool can = st.open && !string.IsNullOrEmpty(st.mapId);
            if (startButton != null) startButton.interactable = can;
            if (startLabel != null) startLabel.text = can ? "시작" : "준비 중";
        }

        void StartGame()
        {
            if (stages == null || stages.Length == 0) return;
            var st = stages[_stage];
            if (!st.open || string.IsNullOrEmpty(st.mapId)) return;
            SceneFlow.SelectedMap = st.mapId;
            Sound.Repeat(Sfx.Drum, 2, 0.25f); // 출진
            SceneFlow.GoVia(SceneFlow.Game);
        }
    }
}
