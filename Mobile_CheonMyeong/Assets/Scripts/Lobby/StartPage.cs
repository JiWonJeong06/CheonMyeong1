using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 가운데 "시작" 화면: 맵 카드(좌우 화살표로 고르기) + 고른 캐릭터 도트 + 시작 버튼.
    /// 맵은 달밤의 폐장터 하나만 열려 있다 (나머지는 추후 공개). 캐릭터 고르기는 영웅 화면에서.
    /// </summary>
    public class StartPage : MonoBehaviour
    {
        static readonly string[] MapNames = { "달밤의 폐장터", "추후 공개", "추후 공개" };
        static readonly string[] MapIds = { "dalbam", null, null };

        [SerializeField] CharacterCatalog catalog;
        [SerializeField] TMP_Text mapNameText;
        [SerializeField] TMP_Text mapIndexText;
        [SerializeField] Button prevMapButton;
        [SerializeField] Button nextMapButton;
        [SerializeField] FrameLoop preview;
        [SerializeField] TMP_Text characterText;
        [SerializeField] Button startButton;
        [SerializeField] TMP_Text startLabel;

        int _map;
        string _shownCharacter;

        void Awake()
        {
            if (prevMapButton != null) prevMapButton.onClick.AddListener(() => { _map = (_map + MapNames.Length - 1) % MapNames.Length; Refresh(); });
            if (nextMapButton != null) nextMapButton.onClick.AddListener(() => { _map = (_map + 1) % MapNames.Length; Refresh(); });
            if (startButton != null) startButton.onClick.AddListener(StartGame);
        }

        void OnEnable() { SaveData.Changed += Refresh; Refresh(); }
        void OnDisable() { SaveData.Changed -= Refresh; }

        void Refresh()
        {
            bool open = MapIds[_map] != null;
            if (mapNameText != null) mapNameText.text = MapNames[_map];
            if (mapIndexText != null) mapIndexText.text = $"{_map + 1} / {MapNames.Length}";
            if (startButton != null) startButton.interactable = open;
            if (startLabel != null) startLabel.text = open ? "시작" : "준비 중";

            var c = catalog != null ? catalog.Selected : null;
            if (c == null) return;
            if (characterText != null) characterText.text = c.displayName;
            if (preview != null && c.characterId != _shownCharacter)
            {
                _shownCharacter = c.characterId;
                preview.SetFrames(c.lobbyIdleFrames, c.lobbyIdleFps * 0.6f);
            }
        }

        void StartGame()
        {
            if (MapIds[_map] == null) return;
            SceneFlow.SelectedMap = MapIds[_map];
            SceneFlow.GoVia(SceneFlow.Game);
        }
    }
}
