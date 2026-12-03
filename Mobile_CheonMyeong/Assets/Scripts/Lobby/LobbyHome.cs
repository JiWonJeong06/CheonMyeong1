using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 위쪽 줄: 고른 캐릭터 초상화·이름, 엽전. 저장이 바뀌면 다시 그린다.
    /// </summary>
    public class LobbyHome : MonoBehaviour
    {
        [SerializeField] CharacterCatalog catalog;
        [SerializeField] Image portraitImage;
        [SerializeField] TMP_Text characterText;
        [SerializeField] TMP_Text yeopjeonText;

        void OnEnable() { SaveData.Changed += Refresh; }
        void OnDisable() { SaveData.Changed -= Refresh; }

        void Start()
        {
            Time.timeScale = 1f;
            Refresh();
        }

        void Refresh()
        {
            var save = SaveData.Current;
            if (yeopjeonText != null) yeopjeonText.text = $"{save.yeopjeon}";
            var c = catalog != null ? catalog.Selected : null;
            if (characterText != null) characterText.text = c != null ? c.displayName : save.selectedCharacter;
            if (portraitImage != null && c != null && c.portrait != null) portraitImage.sprite = c.portrait;
        }
    }
}
