using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비: 마당에서 캐릭터를 조이스틱으로 움직이고, 건물 가까이 가면 "들어가기" 버튼으로 화면을 연다.
    /// 위쪽에 선택한 캐릭터와 엽전을 보여 준다. 카메라는 캐릭터를 따라가되 배경 밖은 안 보이게 한다.
    /// </summary>
    public class LobbyController : MonoBehaviour
    {
        [Header("마당")]
        [SerializeField] Rigidbody2D avatar;
        [SerializeField] Animator avatarAnimator;
        [SerializeField] SpriteRenderer avatarRenderer;
        [Tooltip("고른 캐릭터 그림으로 걷게 한다 (있으면 Animator 대신)")]
        [SerializeField] CharacterFrames avatarFrames;
        [Tooltip("위쪽 초상화")]
        [SerializeField] Image portraitImage;
        [SerializeField] FloatingJoystick joystick;
        [SerializeField, Min(0.1f)] float moveSpeed = 5f;
        [Tooltip("캐릭터가 다닐 수 있는 범위 (월드)")]
        [SerializeField] Rect walkArea = new Rect(-14f, -8f, 28f, 6f);
        [SerializeField] LobbyBuilding[] buildings;

        [Header("카메라")]
        [SerializeField] Camera cam;
        [Tooltip("배경 그림 범위 (카메라가 이 밖은 안 보여 줌)")]
        [SerializeField] Rect backgroundArea = new Rect(-15f, -8.4375f, 30f, 16.875f);

        [Header("UI")]
        [SerializeField] TMP_Text yeopjeonText;
        [SerializeField] TMP_Text characterText;
        [SerializeField] Button enterButton;
        [SerializeField] TMP_Text enterLabel;
        [SerializeField] CharacterCatalog catalog;

        [Header("화면")]
        [SerializeField] GameObject choiceMapScreen;
        [SerializeField] RecruitScreen recruitScreen;
        [SerializeField] SkillTreeScreen skillTreeScreen;
        [SerializeField] GameObject storyStorageScreen;

        static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        string _shownCharacter;

        LobbyBuilding _near;
        Vector2 _input;

        void Awake()
        {
            if (enterButton != null) enterButton.onClick.AddListener(Enter);
        }

        void OnEnable() { SaveData.Changed += RefreshTop; }
        void OnDisable() { SaveData.Changed -= RefreshTop; }

        void Start()
        {
            Time.timeScale = 1f;
            RefreshTop();
        }

        bool ScreenOpen =>
            (choiceMapScreen != null && choiceMapScreen.activeSelf) ||
            (recruitScreen != null && recruitScreen.gameObject.activeSelf) ||
            (skillTreeScreen != null && skillTreeScreen.gameObject.activeSelf) ||
            (storyStorageScreen != null && storyStorageScreen.activeSelf);

        void Update()
        {
            _input = !ScreenOpen && joystick != null ? joystick.Direction : Vector2.zero;
            bool moving = _input.sqrMagnitude > 0.0001f;
            if (avatarFrames != null && _shownCharacter != null) avatarFrames.SetMoving(moving);
            else if (avatarAnimator != null) avatarAnimator.SetBool(IsMovingHash, moving);
            if (avatarRenderer != null && Mathf.Abs(_input.x) > 0.01f) avatarRenderer.flipX = _input.x > 0f; // 그림은 왼쪽을 봄

            // 가장 가까운 건물
            LobbyBuilding best = null;
            float bestD = float.MaxValue;
            if (avatar != null && buildings != null)
                foreach (var b in buildings)
                {
                    if (b == null) continue;
                    float d = Vector2.Distance(avatar.position, b.transform.position);
                    if (d <= b.InteractRadius && d < bestD) { bestD = d; best = b; }
                }
            if (best != _near)
            {
                if (_near != null) _near.SetHighlighted(false);
                _near = best;
                if (_near != null) _near.SetHighlighted(true);
            }
            if (enterButton != null)
            {
                bool show = _near != null && !ScreenOpen;
                if (enterButton.gameObject.activeSelf != show) enterButton.gameObject.SetActive(show);
                if (show && enterLabel != null) enterLabel.text = _near.DisplayName + " 들어가기";
            }
        }

        void FixedUpdate()
        {
            if (avatar == null) return;
            avatar.linearVelocity = _input * moveSpeed;
            Vector2 p = avatar.position;
            Vector2 c = new Vector2(Mathf.Clamp(p.x, walkArea.xMin, walkArea.xMax), Mathf.Clamp(p.y, walkArea.yMin, walkArea.yMax));
            if (c != p) avatar.position = c;
        }

        void LateUpdate()
        {
            if (cam == null || avatar == null) return;
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            Vector3 goal = new Vector3(avatar.position.x, avatar.position.y, cam.transform.position.z);
            goal.x = backgroundArea.width > halfW * 2f ? Mathf.Clamp(goal.x, backgroundArea.xMin + halfW, backgroundArea.xMax - halfW) : backgroundArea.center.x;
            goal.y = backgroundArea.height > halfH * 2f ? Mathf.Clamp(goal.y, backgroundArea.yMin + halfH, backgroundArea.yMax - halfH) : backgroundArea.center.y;
            cam.transform.position = goal;
        }

        void RefreshTop()
        {
            var save = SaveData.Current;
            if (yeopjeonText != null) yeopjeonText.text = $"{save.yeopjeon}";
            var c = catalog != null ? catalog.Selected : null;
            if (characterText != null) characterText.text = c != null ? c.displayName : save.selectedCharacter;
            if (c == null || c.characterId == _shownCharacter) return;
            _shownCharacter = c.characterId;
            if (portraitImage != null && c.portrait != null) portraitImage.sprite = c.portrait;
            if (avatarFrames != null)
            {
                avatarFrames.SetCharacter(c);
                if (avatarAnimator != null) avatarAnimator.enabled = false;
            }
        }

        void Enter()
        {
            if (_near == null) return;
            switch (_near.BuildingKind)
            {
                case LobbyBuilding.Kind.Sortie: if (choiceMapScreen != null) choiceMapScreen.SetActive(true); break;
                case LobbyBuilding.Kind.Recruit: if (recruitScreen != null) recruitScreen.gameObject.SetActive(true); break;
                case LobbyBuilding.Kind.SkillTree: if (skillTreeScreen != null) skillTreeScreen.gameObject.SetActive(true); break;
                case LobbyBuilding.Kind.StoryStorage: if (storyStorageScreen != null) storyStorageScreen.SetActive(true); break;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(walkArea.center, walkArea.size);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(backgroundArea.center, backgroundArea.size);
        }
    }
}
