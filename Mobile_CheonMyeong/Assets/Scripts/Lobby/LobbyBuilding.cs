using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 건물 하나. 캐릭터가 가까이 오면 외곽선(Hover) 그림으로 바뀌고 들어가기 버튼이 뜬다.
    /// 이 오브젝트 위치 = 건물 입구(바닥 가운데). 충돌(BoxCollider2D)은 건물 바닥만 막는다.
    /// </summary>
    public class LobbyBuilding : MonoBehaviour
    {
        public enum Kind { Sortie, Recruit, SkillTree, StoryStorage }

        [SerializeField] Kind kind;
        [SerializeField] string displayName = "출격";
        [SerializeField] SpriteRenderer normalRenderer;
        [SerializeField] SpriteRenderer hoverRenderer;
        [Tooltip("입구에서 이 거리 안이면 들어갈 수 있다 (유닛)")]
        [SerializeField, Min(0.1f)] float interactRadius = 2.66f;

        public Kind BuildingKind => kind;
        public string DisplayName => displayName;
        public float InteractRadius => interactRadius;

        public void SetHighlighted(bool on)
        {
            if (normalRenderer != null) normalRenderer.enabled = !on;
            if (hoverRenderer != null) hoverRenderer.enabled = on;
        }

        void Awake()
        {
            SetHighlighted(false);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, interactRadius);
        }
    }
}
