using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 맵 범위: 플레이어가 다닐 수 있는 곳, 카메라가 보여 줄 수 있는 곳, 시작 위치.
    /// 값은 PC 천명 달밤 폐장터(MapBounds)에서 가져왔다. Scene 뷰에서 선택하면 범위가 보인다.
    /// </summary>
    public class MapArea : MonoBehaviour
    {
        public static MapArea Instance { get; private set; }

        [Tooltip("플레이어·원귀가 다닐 수 있는 범위 (노랑)")]
        [SerializeField] Rect playableArea = new Rect(-36f, -36f, 72f, 72f);
        [Tooltip("카메라가 이 밖은 보여 주지 않는다 (하늘색)")]
        [SerializeField] Rect cameraArea = new Rect(-40f, -40f, 80f, 80f);
        [Tooltip("게임 시작 위치")]
        [SerializeField] Vector2 startPoint = new Vector2(0f, -34f);
        [Tooltip("보스(어린 억쇠·억쇠)가 나오는 곳 (빨강). 막혀 있으면 가까운 빈 곳")]
        [SerializeField] Vector2 bossSpawnPoint = new Vector2(0f, -3.6f);

        public Rect PlayableArea => playableArea;
        public Rect CameraArea => cameraArea;
        public Vector2 StartPoint => startPoint;
        public Vector2 BossSpawnPoint => bossSpawnPoint;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public bool Contains(Vector2 p) => playableArea.Contains(p);

        public Vector2 ClampInside(Vector2 p)
        {
            return new Vector2(Mathf.Clamp(p.x, playableArea.xMin, playableArea.xMax),
                               Mathf.Clamp(p.y, playableArea.yMin, playableArea.yMax));
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(playableArea.center, playableArea.size);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(cameraArea.center, cameraArea.size);
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(startPoint, 0.5f);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(bossSpawnPoint, 0.6f);
        }
    }
}
