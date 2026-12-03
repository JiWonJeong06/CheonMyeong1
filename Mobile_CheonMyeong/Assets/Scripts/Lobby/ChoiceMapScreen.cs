using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 출격: 맵과 캐릭터를 고르고 출격하면 로딩을 거쳐 게임으로 간다.
    /// 맵은 달밤의 폐장터 하나(나머지는 추후 공개). 캐릭터는 보유 + 플레이 가능한 것만 고를 수 있다 (지금 하영).
    /// PC의 '친구와 함께'(멀티)는 넣지 않았다.
    /// </summary>
    public class ChoiceMapScreen : MonoBehaviour
    {
        static readonly string[] MapNames = { "달밤의 폐장터", "추후 공개", "추후 공개" };
        static readonly string[] MapIds = { "dalbam", null, null };

        [SerializeField] CharacterCatalog catalog;
        [SerializeField] Button[] mapButtons;
        [SerializeField] TMP_Text[] mapLabels;
        [SerializeField] Image[] mapImages;
        [SerializeField] Button[] characterButtons;
        [SerializeField] TMP_Text[] characterLabels;
        [SerializeField] Image[] characterImages;
        [SerializeField] Button startButton;
        [SerializeField] Button backButton;
        [SerializeField] Color selectedColor = new Color(0.75f, 0.55f, 0.2f, 1f);
        [SerializeField] Color normalColor = new Color(0.3f, 0.25f, 0.35f, 1f);
        [SerializeField] Color lockedColor = new Color(0.2f, 0.2f, 0.22f, 1f);

        int _map;

        void Awake()
        {
            for (int i = 0; i < mapButtons.Length; i++)
            {
                int k = i;
                mapButtons[i].onClick.AddListener(() => { if (k < MapIds.Length && MapIds[k] != null) { _map = k; Refresh(); } });
            }
            for (int i = 0; i < characterButtons.Length; i++)
            {
                int k = i;
                characterButtons[i].onClick.AddListener(() => SelectCharacter(k));
            }
            if (startButton != null) startButton.onClick.AddListener(StartGame);
            if (backButton != null) backButton.onClick.AddListener(() => gameObject.SetActive(false));
        }

        void OnEnable() { Refresh(); }

        void SelectCharacter(int i)
        {
            if (catalog == null || i >= catalog.characters.Length) return;
            var c = catalog.characters[i];
            if (catalog.IsOwned(c) && c.playable)
                SaveData.Current.SelectCharacter(c.characterId);
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < mapButtons.Length; i++)
            {
                bool exists = i < MapNames.Length;
                mapButtons[i].gameObject.SetActive(exists);
                if (!exists) continue;
                bool open = MapIds[i] != null;
                if (i < mapLabels.Length) mapLabels[i].text = MapNames[i];
                if (i < mapImages.Length && mapImages[i] != null) mapImages[i].color = !open ? lockedColor : i == _map ? selectedColor : normalColor;
                mapButtons[i].interactable = open;
            }
            if (catalog == null) return;
            string sel = SaveData.Current.selectedCharacter;
            for (int i = 0; i < characterButtons.Length; i++)
            {
                bool has = i < catalog.characters.Length;
                characterButtons[i].gameObject.SetActive(has);
                if (!has) continue;
                var c = catalog.characters[i];
                bool usable = catalog.IsOwned(c) && c.playable;
                string state = !catalog.IsOwned(c) ? "미보유" : !c.playable ? "준비 중" : c.characterId == sel ? "선택" : "";
                if (i < characterLabels.Length) characterLabels[i].text = $"{c.displayName}\n<size=10>{state}</size>";
                if (i < characterImages.Length && characterImages[i] != null)
                    characterImages[i].color = !usable ? lockedColor : c.characterId == sel ? selectedColor : normalColor;
                characterButtons[i].interactable = usable;
            }
        }

        void StartGame()
        {
            SceneFlow.SelectedMap = MapIds[_map] ?? "dalbam";
            SceneFlow.GoVia(SceneFlow.Game);
        }
    }
}
