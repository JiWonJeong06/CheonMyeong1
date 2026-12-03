using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 바닥 예고 표시(붉은 원·부채꼴·직선·화살표). 보스와 중형 원귀 스킬이 "피하라"고 먼저 보여 줄 때 쓴다.
    /// 그림은 코드로 만들고 모양별로 하나씩만 만들어 재사용한다.
    /// </summary>
    public class GroundMarker : MonoBehaviour
    {
        public enum Shape { Circle, Rect, Sector }

        public static Color DefaultColor = new Color(0.9f, 0.1f, 0.1f, 0.35f);
        const int SortingOrder = -6;

        static Sprite _circle;
        static Sprite _rect;
        static readonly Dictionary<int, Sprite> Sectors = new Dictionary<int, Sprite>();
        static readonly Stack<GroundMarker> Pool = new Stack<GroundMarker>();

        SpriteRenderer _sr;
        float _life = -1f;
        Color _color;

        /// <summary>원: 가운데 center, 반지름 radius</summary>
        public static GroundMarker Circle(Vector2 center, float radius, float seconds, Color? color = null)
        {
            var m = Get();
            m._sr.sprite = CircleSprite();
            m.Place(center, 0f, new Vector2(radius * 2f, radius * 2f));
            m.Begin(seconds, color);
            return m;
        }

        /// <summary>직선: from에서 dir 방향으로 length 길이, width 폭</summary>
        public static GroundMarker Line(Vector2 from, Vector2 dir, float length, float width, float seconds, Color? color = null)
        {
            var m = Get();
            m._sr.sprite = RectSprite();
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            m.Place(from + dir * (length * 0.5f), angle, new Vector2(length, width));
            m.Begin(seconds, color);
            return m;
        }

        /// <summary>부채꼴: 가운데 center, dir 방향, 반지름 radius, 각도 arc</summary>
        public static GroundMarker Sector(Vector2 center, Vector2 dir, float radius, float arcDegrees, float seconds, Color? color = null)
        {
            var m = Get();
            m._sr.sprite = SectorSprite(Mathf.RoundToInt(Mathf.Clamp(arcDegrees, 1f, 360f)));
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            m.Place(center, angle, new Vector2(radius * 2f, radius * 2f));
            m.Begin(seconds, color);
            return m;
        }

        public void Hide()
        {
            _life = -1f;
            gameObject.SetActive(false);
            Pool.Push(this);
        }

        static GroundMarker Get()
        {
            GroundMarker m = null;
            while (Pool.Count > 0 && m == null)
                m = Pool.Pop();
            if (m == null)
            {
                var go = new GameObject("GroundMarker");
                m = go.AddComponent<GroundMarker>();
                m._sr = go.AddComponent<SpriteRenderer>();
                m._sr.sortingOrder = SortingOrder;
            }
            m.gameObject.SetActive(true);
            return m;
        }

        void Place(Vector2 center, float angle, Vector2 size)
        {
            transform.position = new Vector3(center.x, center.y, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            Vector2 spriteSize = _sr.sprite.bounds.size;
            transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
        }

        void Begin(float seconds, Color? color)
        {
            _color = color ?? DefaultColor;
            _sr.color = _color;
            _life = seconds;
        }

        void Update()
        {
            if (_life < 0f)
                return;
            _life -= Time.deltaTime;
            // 끝나갈수록 진해진다
            float pulse = 1f + 0.6f * Mathf.Clamp01(1f - _life);
            Color c = _color;
            c.a = Mathf.Clamp01(_color.a * pulse);
            _sr.color = c;
            if (_life <= 0f)
                Hide();
        }

        // ───── 그림 만들기 ─────
        const int Size = 64;

        static Sprite CircleSprite()
        {
            if (_circle == null)
                _circle = Build((x, y) => x * x + y * y <= 1f);
            return _circle;
        }

        static Sprite RectSprite()
        {
            if (_rect == null)
            {
                var tex = new Texture2D(4, 4) { filterMode = FilterMode.Point };
                var px = new Color32[16];
                for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(px);
                tex.Apply();
                _rect = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            }
            return _rect;
        }

        static Sprite SectorSprite(int arc)
        {
            if (Sectors.TryGetValue(arc, out var s))
                return s;
            float half = arc * 0.5f;
            s = Build((x, y) => x * x + y * y <= 1f && (arc >= 360 || Mathf.Abs(Mathf.Atan2(y, x) * Mathf.Rad2Deg) <= half));
            Sectors[arc] = s;
            return s;
        }

        static Sprite Build(System.Func<float, float, bool> inside)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float fx = (x + 0.5f) / Size * 2f - 1f;
                    float fy = (y + 0.5f) / Size * 2f - 1f;
                    px[y * Size + x] = inside(fx, fy) ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }
    }
}
