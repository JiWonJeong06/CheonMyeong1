using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 스토리 보관함: 6칸 중 1칸("1화. 억쇠")만 있고, 달밤의 폐장터를 클리어해야 볼 수 있다 (PC와 같음).
    /// 열면 StoryPlayer로 인트로 컷신을 다시 본다.
    /// </summary>
    public class StoryStorageScreen : MonoBehaviour
    {
        static readonly string[] EpisodeTitles = { "1화. 억쇠" };
        static readonly string[] EpisodeMaps = { "dalbam" };

        [SerializeField] Button[] slots;
        [SerializeField] TMP_Text[] slotLabels;
        [SerializeField] Image[] slotImages;
        [Tooltip("잠긴 칸에 보일 자물쇠 그림")]
        [SerializeField] GameObject[] slotLocks;
        [SerializeField] StoryPlayer player;
        [SerializeField] Button backButton;
        [SerializeField] Color lockedColor = new Color(0.25f, 0.25f, 0.28f, 1f);
        [SerializeField] Color openColor = new Color(0.55f, 0.45f, 0.3f, 1f);

        void Awake()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                int k = i;
                slots[i].onClick.AddListener(() => Open(k));
            }
            if (backButton != null) backButton.onClick.AddListener(() => gameObject.SetActive(false));
        }

        void OnEnable() { Refresh(); }

        bool IsOpen(int i) => i < EpisodeMaps.Length && SaveData.Current.IsMapCleared(EpisodeMaps[i]);

        void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                bool exists = i < EpisodeTitles.Length;
                bool open = IsOpen(i);
                if (i < slotLabels.Length && slotLabels[i] != null)
                    slotLabels[i].text = !exists ? "?" : open ? EpisodeTitles[i] : EpisodeTitles[i] + "\n<size=11>클리어하면 열림</size>";
                if (i < slotImages.Length && slotImages[i] != null)
                    slotImages[i].color = open ? openColor : lockedColor;
                slots[i].interactable = open;
                if (slotLocks != null && i < slotLocks.Length && slotLocks[i] != null)
                    slotLocks[i].SetActive(!open);
            }
        }

        void Open(int i)
        {
            if (!IsOpen(i) || player == null) return;
            player.Play(() => player.gameObject.SetActive(false));
        }
    }
}
