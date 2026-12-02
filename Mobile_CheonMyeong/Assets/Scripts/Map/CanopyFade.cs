using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 당산나무 잎 반투명: 플레이어가 잎 아래(나무 뒤)에 들어가면 나무를 반투명하게 한다.
    /// 판정 = 그림 가로 범위 안 + 밑동(피벗)보다 위 + 그림 위끝 아래. (PC 천명 CanopyFade와 같은 방식)
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class CanopyFade : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float fadedAlpha = 0.45f;
        [Tooltip("밑동보다 이만큼(유닛) 위부터 반투명. 0이면 나무 뒤로 들어가자마자")]
        [SerializeField] float trunkHeight = 0f;
        [SerializeField] float fadeSpeed = 4f;

        SpriteRenderer _sr;
        float _alpha = 1f;

        void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        void LateUpdate()
        {
            float target = IsPlayerUnder() ? fadedAlpha : 1f;
            if (Mathf.Approximately(_alpha, target))
                return;
            _alpha = Mathf.MoveTowards(_alpha, target, fadeSpeed * Time.deltaTime);
            Color c = _sr.color;
            c.a = _alpha;
            _sr.color = c;
        }

        bool IsPlayerUnder()
        {
            Player p = Player.Instance;
            if (p == null)
                return false;
            Bounds b = _sr.bounds;
            Vector2 pos = p.transform.position;
            float baseY = transform.position.y;
            return pos.x >= b.min.x && pos.x <= b.max.x && pos.y >= baseY + trunkHeight && pos.y <= b.max.y;
        }
    }
}
