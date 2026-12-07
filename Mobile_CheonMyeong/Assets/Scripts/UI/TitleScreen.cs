using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CheonMyeong
{
    /// <summary>
    /// 타이틀: 캐릭터 8명 도트가 나란히 서 있고 그 아래 「천명」 제목. 화면 아무 곳이나 누르면 로비(시작 화면)로 간다.
    /// "화면을 누르면 시작" 글자는 깜빡인다. 오른쪽 아래에 버전(Application.version).
    /// 화면 전체를 덮는 투명 Image(Raycast Target 켜짐)에 붙인다.
    /// </summary>
    public class TitleScreen : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] CanvasGroup tapHint;
        [SerializeField, Min(0.1f)] float blinkSpeed = 2f;
        [SerializeField] TMP_Text versionText;
        [Tooltip("캐릭터 단체 장면 (목록 순서대로 대기 동작을 돌린다, 비워 두면 씬에 넣은 그림 그대로)")]
        [SerializeField] CharacterCatalog catalog;
        [SerializeField] FrameLoop[] lineup;

        bool _leaving;

        void Start()
        {
            if (versionText != null) versionText.text = $"v{Application.version}";
            if (catalog != null && lineup != null)
                for (int i = 0; i < lineup.Length && i < catalog.characters.Length; i++)
                {
                    var c = catalog.characters[i];
                    if (lineup[i] != null && c.lobbyIdleFrames != null && c.lobbyIdleFrames.Length > 0)
                        lineup[i].SetFrames(c.lobbyIdleFrames, c.lobbyIdleFps * 0.6f);
                }
        }

        void Update()
        {
            // 화면 어디를 눌러도 시작 (TapArea가 그림 뒤에 있어도 됨): 손가락 · 마우스를 뗄 때
            var pointer = Pointer.current;
            if (!_leaving && pointer != null && pointer.press.wasReleasedThisFrame)
                Leave();
            if (tapHint != null && !_leaving)
                tapHint.alpha = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * blinkSpeed));
        }

        public void OnPointerClick(PointerEventData eventData) => Leave();

        void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            if (tapHint != null) tapHint.alpha = 0f;
            Sound.Play(Sfx.UiClick);
            SceneFlow.GoVia(SceneFlow.Lobby); // 로딩 화면을 거쳐 로비로
        }
    }
}
