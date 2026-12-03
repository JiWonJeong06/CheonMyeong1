using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 카메라가 대상을 따라간다. MapArea가 있으면 맵 밖이 보이지 않게 멈춘다.
    /// Pixel Perfect Camera가 위치를 픽셀 격자에 맞춘다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [Tooltip("0이면 바로 따라가고, 클수록 부드럽게 늦게 따라간다 (초)")]
        [SerializeField, Min(0)] float smoothTime = 0f;
        [Tooltip("켜면 MapArea의 카메라 범위 밖은 보여 주지 않는다")]
        [SerializeField] bool clampToMap = true;

        Camera _cam;
        Vector3 _velocity;
        Vector3 _base;
        bool _hasBase;
        static CameraFollow _main;
        float _shakeAmp, _shakeLeft, _shakeDur;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            _main = this;
        }

        void OnDestroy() { if (_main == this) _main = null; }

        /// <summary>화면 흔들림 (세기 = 유닛, 이미 흔들리는 중이면 센 쪽을 쓴다). 멈춤 중에도 흔들린다.</summary>
        public static void Shake(float amplitude, float seconds)
        {
            if (_main == null || amplitude <= 0f || seconds <= 0f) return;
            if (_main._shakeLeft > 0f && _main._shakeAmp * (_main._shakeLeft / _main._shakeDur) >= amplitude) return;
            _main._shakeAmp = amplitude;
            _main._shakeDur = _main._shakeLeft = seconds;
        }

        void LateUpdate()
        {
            if (target == null)
                return;
            if (!_hasBase) { _base = transform.position; _hasBase = true; }
            Vector3 goal = new Vector3(target.position.x, target.position.y, _base.z);
            if (clampToMap && MapArea.Instance != null)
                goal = Clamp(goal, MapArea.Instance.CameraArea);
            _base = smoothTime <= 0f
                ? goal
                : Vector3.SmoothDamp(_base, goal, ref _velocity, smoothTime);
            Vector3 pos = _base;
            if (_shakeLeft > 0f)
            {
                _shakeLeft -= Time.unscaledDeltaTime;
                float a = _shakeAmp * Mathf.Clamp01(_shakeLeft / _shakeDur);
                pos += (Vector3)(Random.insideUnitCircle * a);
                if (clampToMap && MapArea.Instance != null)
                    pos = Clamp(pos, MapArea.Instance.CameraArea);
            }
            transform.position = pos;
        }

        Vector3 Clamp(Vector3 p, Rect area)
        {
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;
            p.x = area.width > halfW * 2f ? Mathf.Clamp(p.x, area.xMin + halfW, area.xMax - halfW) : area.center.x;
            p.y = area.height > halfH * 2f ? Mathf.Clamp(p.y, area.yMin + halfH, area.yMax - halfH) : area.center.y;
            return p;
        }
    }
}
