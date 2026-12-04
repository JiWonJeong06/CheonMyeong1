using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>Pulse 그림을 사라지게 하는 도우미 (필요할 때 저절로 만들어짐)</summary>
    public class SintongFxRunner : MonoBehaviour
    {
        static SintongFxRunner _instance;
        public static SintongFxRunner Instance
        {
            get
            {
                if (_instance == null) _instance = new GameObject("SintongFxRunner").AddComponent<SintongFxRunner>();
                return _instance;
            }
        }

        struct Item { public SpriteRenderer r; public float t, total, scale; public bool keepScale; }
        readonly List<Item> _items = new List<Item>();

        /// <param name="keepScale">켜면 크기는 그대로 두고 흐려지기만 함 (길게 늘인 그림)</param>
        public void Fade(SpriteRenderer r, float seconds, float scale, bool keepScale = false)
        {
            _items.Add(new Item { r = r, t = 0f, total = Mathf.Max(0.01f, seconds), scale = scale, keepScale = keepScale });
        }

        void Update()
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var it = _items[i];
                it.t += Time.deltaTime;
                float k = it.t / it.total;
                if (it.r == null || k >= 1f)
                {
                    SintongFx.Release(it.r);
                    _items.RemoveAt(i);
                    continue;
                }
                var c = it.r.color; c.a = 1f - k * k; it.r.color = c;
                if (!it.keepScale) it.r.transform.localScale = Vector3.one * it.scale * (0.85f + 0.25f * k);
                _items[i] = it;
            }
        }
    }
}
