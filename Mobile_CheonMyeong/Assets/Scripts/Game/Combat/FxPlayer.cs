using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 프레임 그림을 한 번 재생하고 사라지는 이펙트 (보스 베기·내려치기 등).
    /// </summary>
    public class FxPlayer : MonoBehaviour
    {
        static readonly Stack<FxPlayer> Pool = new Stack<FxPlayer>();

        SpriteRenderer _sr;
        Sprite[] _frames;
        float _frameSeconds;
        float _time;

        public static void Play(Sprite[] frames, Vector2 position, float angle, float scale, float frameSeconds = 0.1f,
                                int sortingOrder = 20, bool flipY = false, Color? color = null)
        {
            if (frames == null || frames.Length == 0)
                return;
            FxPlayer fx = null;
            while (Pool.Count > 0 && fx == null)
                fx = Pool.Pop();
            if (fx == null)
            {
                var go = new GameObject("Fx");
                fx = go.AddComponent<FxPlayer>();
                fx._sr = go.AddComponent<SpriteRenderer>();
            }
            fx.gameObject.SetActive(true);
            fx._frames = frames;
            fx._frameSeconds = Mathf.Max(0.01f, frameSeconds);
            fx._time = 0f;
            fx._sr.sprite = frames[0];
            fx._sr.sortingOrder = sortingOrder;
            fx._sr.flipY = flipY;
            fx._sr.color = color ?? Color.white;
            fx.transform.position = position;
            fx.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            fx.transform.localScale = new Vector3(scale, scale, 1f);
        }

        void Update()
        {
            _time += Time.deltaTime;
            int i = Mathf.FloorToInt(_time / _frameSeconds);
            if (i >= _frames.Length)
            {
                gameObject.SetActive(false);
                Pool.Push(this);
                return;
            }
            _sr.sprite = _frames[i];
        }
    }
}
