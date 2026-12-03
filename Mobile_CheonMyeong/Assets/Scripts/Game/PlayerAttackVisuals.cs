using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 공격을 눈으로 보이게 한다: 사거리 고리, 지금 노리는 원귀 표시, 베는 방향 화살표, 베기 이펙트.
    /// 표시 오브젝트는 실행할 때 자식으로 만든다. 색·크기·켜고 끄기는 Inspector에서.
    /// </summary>
    [RequireComponent(typeof(PlayerAttack))]
    public class PlayerAttackVisuals : MonoBehaviour
    {
        [Header("사거리 고리")]
        [SerializeField] bool showRange = true;
        [Tooltip("사거리가 이보다 길면 고리를 그리지 않는다 (원거리 캐릭터는 화면보다 커서)")]
        [SerializeField, Min(0.5f)] float maxRingRadius = 4f;
        [SerializeField] Color rangeColor = new Color(1f, 1f, 1f, 0.25f);

        [Header("노리는 원귀 표시")]
        [SerializeField] bool showTarget = true;
        [SerializeField] Color targetColor = new Color(1f, 0.25f, 0.25f, 0.9f);
        [Tooltip("원귀 충돌 반지름보다 얼마나 크게 그릴지 (유닛)")]
        [SerializeField] float targetPadding = 0.15f;
        [Tooltip("원귀 발밑에서 얼마나 내려서 그릴지 (유닛)")]
        [SerializeField] float targetYOffset = 0f;

        [Header("베는 방향 화살표")]
        [SerializeField] bool showArrow = true;
        [SerializeField] Color arrowColor = new Color(1f, 0.85f, 0.3f, 0.9f);
        [Tooltip("화살표를 사거리의 몇 배 거리에 그릴지")]
        [SerializeField, Range(0f, 1.5f)] float arrowDistance = 0.75f;
        [Tooltip("화살표 길이 (유닛)")]
        [SerializeField, Min(0.1f)] float arrowLength = 0.6f;

        [Header("베기 이펙트 (원본 그림은 왼쪽을 향함)")]
        [SerializeField] Sprite[] slashFrames;
        [Tooltip("프레임당 시간 (기획서: 50ms)")]
        [SerializeField, Min(0.01f)] float frameSeconds = 0.05f;
        [Tooltip("이펙트 높이를 사거리 지름의 몇 배로 할지")]
        [SerializeField, Min(0.05f)] float sizeToRange = 0.9f;
        [Tooltip("캐릭터에서 앞으로 사거리의 몇 배만큼 띄울지")]
        [SerializeField, Range(0f, 1f)] float forwardOffset = 0.5f;
        [SerializeField] int effectSortingOrder = 20;
        [Tooltip("베기 이펙트를 발밑에서 얼마나 올려 그릴지 (유닛). 캐릭터 위치는 발밑이다")]
        [SerializeField] float effectYOffset = 0.6f;

        const int Ppu = 64;

        PlayerAttack _attack;
        SpriteRenderer _rangeRenderer;
        SpriteRenderer _targetRenderer;
        SpriteRenderer _slashRenderer;
        SpriteRenderer _arrowRenderer;
        static Sprite _arrowSprite;
        float _rangeBuiltFor = -1f;
        float _targetBuiltFor = -1f;
        float _slashTime = -1f;

        void Awake()
        {
            _attack = GetComponent<PlayerAttack>();
            _rangeRenderer = MakeChild("RangeRing", -5);
            _targetRenderer = MakeChild("TargetMarker", -5);
            _slashRenderer = MakeChild("SlashEffect", effectSortingOrder);
            _arrowRenderer = MakeChild("AimArrow", -4);
            _arrowRenderer.sprite = ArrowSprite();
            _targetRenderer.transform.SetParent(null, false);
            _slashRenderer.enabled = false;
        }

        void Start()
        {
            // 고른 캐릭터의 이펙트 그림을 쓴다 (원거리는 투사체가 곧 공격 표시라 없음)
            var player = GetComponent<Player>();
            if (player != null && player.Character != null)
                slashFrames = player.Character.effectFrames;
        }

        void OnEnable()
        {
            if (_attack != null)
                _attack.Slashed += OnSlashed;
        }

        void OnDisable()
        {
            if (_attack != null)
                _attack.Slashed -= OnSlashed;
        }

        void OnDestroy()
        {
            if (_targetRenderer != null)
                Destroy(_targetRenderer.gameObject);
        }

        SpriteRenderer MakeChild(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            return sr;
        }

        void LateUpdate()
        {
            UpdateRange();
            UpdateTarget();
            UpdateArrow();
            UpdateSlash();
        }

        void UpdateRange()
        {
            float range = _attack.Range;
            _rangeRenderer.enabled = showRange && range > 0f && range <= maxRingRadius;
            if (!_rangeRenderer.enabled)
                return;
            if (!Mathf.Approximately(range, _rangeBuiltFor))
            {
                _rangeRenderer.sprite = RingSprite.Create(range, 1, Ppu);
                _rangeBuiltFor = range;
            }
            _rangeRenderer.color = rangeColor;
        }

        void UpdateTarget()
        {
            Hittable t = _attack.CurrentTarget;
            bool on = showTarget && t != null && t.CanBeHit;
            _targetRenderer.enabled = on;
            if (!on)
                return;
            float radius = t.Radius + targetPadding;
            if (!Mathf.Approximately(radius, _targetBuiltFor))
            {
                _targetRenderer.sprite = RingSprite.Create(radius, 2, Ppu);
                _targetBuiltFor = radius;
            }
            _targetRenderer.color = targetColor;
            _targetRenderer.transform.position = t.transform.position + new Vector3(0f, targetYOffset, 0f);
        }

        void UpdateArrow()
        {
            bool on = showArrow && _attack.HasAim && _attack.Range > 0f;
            _arrowRenderer.enabled = on;
            if (!on)
                return;
            Vector2 dir = _attack.AimDirection;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Transform t = _arrowRenderer.transform;
            t.localPosition = dir * (_attack.Range * arrowDistance);
            t.localRotation = Quaternion.Euler(0f, 0f, angle);
            float s = arrowLength / Mathf.Max(0.01f, _arrowRenderer.sprite.bounds.size.x);
            t.localScale = new Vector3(s, s, 1f);
            _arrowRenderer.color = arrowColor;
        }

        /// <summary>오른쪽을 가리키는 도트 화살표 (16×16)</summary>
        static Sprite ArrowSprite()
        {
            if (_arrowSprite != null)
                return _arrowSprite;
            const int n = 16;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int dy = Mathf.Abs(y * 2 + 1 - n) / 2;          // 가운데 줄에서 떨어진 칸 수
                    bool head = x >= 8 && dy <= 15 - x;               // 오른쪽 삼각형
                    bool shaft = x < 8 && x >= 1 && dy <= 1;          // 왼쪽 막대
                    px[y * n + x] = head || shaft ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _arrowSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 64f);
            return _arrowSprite;
        }

        void OnSlashed(Vector2 dir, float range)
        {
            if (slashFrames == null || slashFrames.Length == 0 || slashFrames[0] == null)
                return;
            if (dir.sqrMagnitude < 0.0001f)
                dir = Vector2.left;
            dir.Normalize();

            Transform t = _slashRenderer.transform;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 180f; // 원본 앞쪽 = 왼쪽
            t.localPosition = (Vector3)(dir * (range * forwardOffset)) + new Vector3(0f, effectYOffset, 0f);
            t.localRotation = Quaternion.Euler(0f, 0f, angle);
            var player = GetComponent<Player>();
            bool thrust = player != null && player.Stats != null && player.Stats.attackStyle == AttackStyle.MeleeThrust;
            float scale;
            if (thrust)
            {
                // 찌르기 그림은 길고 가늘다 → 길이(가로)를 사거리에 맞추고 같은 배율
                float w = slashFrames[0].bounds.size.x;
                scale = w > 0.0001f ? range / w : 1f;
            }
            else
            {
                float h = slashFrames[0].bounds.size.y;
                scale = h > 0.0001f ? range * 2f * sizeToRange / h : 1f;
            }
            t.localScale = new Vector3(scale, scale, 1f);
            _slashRenderer.flipY = dir.x > 0f; // 오른쪽을 볼 때 위아래가 뒤집히지 않게

            _slashTime = 0f;
            _slashRenderer.sprite = slashFrames[0];
            _slashRenderer.enabled = true;
        }

        void UpdateSlash()
        {
            if (_slashTime < 0f)
                return;
            _slashTime += Time.deltaTime;
            int index = Mathf.FloorToInt(_slashTime / frameSeconds);
            if (index >= slashFrames.Length)
            {
                _slashTime = -1f;
                _slashRenderer.enabled = false;
                return;
            }
            _slashRenderer.sprite = slashFrames[index];
        }
    }
}
