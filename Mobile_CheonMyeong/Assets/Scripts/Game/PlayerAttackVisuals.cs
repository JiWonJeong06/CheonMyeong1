using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 공격을 눈으로 보이게 한다: 사거리 고리, 지금 노리는 원귀 표시, 베기 이펙트.
    /// 표시 오브젝트는 실행할 때 자식으로 만든다. 색·크기·켜고 끄기는 Inspector에서.
    /// </summary>
    [RequireComponent(typeof(PlayerAttack))]
    public class PlayerAttackVisuals : MonoBehaviour
    {
        [Header("사거리 고리")]
        [SerializeField] bool showRange = true;
        [SerializeField] Color rangeColor = new Color(1f, 1f, 1f, 0.25f);

        [Header("노리는 원귀 표시")]
        [SerializeField] bool showTarget = true;
        [SerializeField] Color targetColor = new Color(1f, 0.25f, 0.25f, 0.9f);
        [Tooltip("원귀 충돌 반지름보다 얼마나 크게 그릴지 (유닛)")]
        [SerializeField] float targetPadding = 0.15f;
        [Tooltip("원귀 발밑에서 얼마나 내려서 그릴지 (유닛)")]
        [SerializeField] float targetYOffset = -0.3f;

        [Header("베기 이펙트 (원본 그림은 왼쪽을 향함)")]
        [SerializeField] Sprite[] slashFrames;
        [Tooltip("프레임당 시간 (기획서: 50ms)")]
        [SerializeField, Min(0.01f)] float frameSeconds = 0.05f;
        [Tooltip("이펙트 높이를 사거리 지름의 몇 배로 할지")]
        [SerializeField, Min(0.05f)] float sizeToRange = 0.9f;
        [Tooltip("캐릭터에서 앞으로 사거리의 몇 배만큼 띄울지")]
        [SerializeField, Range(0f, 1f)] float forwardOffset = 0.5f;
        [SerializeField] int effectSortingOrder = 20;

        const int Ppu = 64;

        PlayerAttack _attack;
        SpriteRenderer _rangeRenderer;
        SpriteRenderer _targetRenderer;
        SpriteRenderer _slashRenderer;
        float _rangeBuiltFor = -1f;
        float _targetBuiltFor = -1f;
        float _slashTime = -1f;

        void Awake()
        {
            _attack = GetComponent<PlayerAttack>();
            _rangeRenderer = MakeChild("RangeRing", -5);
            _targetRenderer = MakeChild("TargetMarker", -5);
            _slashRenderer = MakeChild("SlashEffect", effectSortingOrder);
            _targetRenderer.transform.SetParent(null, false);
            _slashRenderer.enabled = false;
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
            UpdateSlash();
        }

        void UpdateRange()
        {
            float range = _attack.Range;
            _rangeRenderer.enabled = showRange && range > 0f;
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
            Enemy t = _attack.CurrentTarget;
            bool on = showTarget && t != null && !t.IsDying;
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

        void OnSlashed(Vector2 dir, float range)
        {
            if (slashFrames == null || slashFrames.Length == 0 || slashFrames[0] == null)
                return;
            if (dir.sqrMagnitude < 0.0001f)
                dir = Vector2.left;
            dir.Normalize();

            Transform t = _slashRenderer.transform;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 180f; // 원본 앞쪽 = 왼쪽
            t.localPosition = dir * (range * forwardOffset);
            t.localRotation = Quaternion.Euler(0f, 0f, angle);
            float h = slashFrames[0].bounds.size.y;
            float scale = h > 0.0001f ? range * 2f * sizeToRange / h : 1f;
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
