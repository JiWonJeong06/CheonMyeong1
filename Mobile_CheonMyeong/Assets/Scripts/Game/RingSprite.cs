using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 도트 느낌의 고리(원 테두리) 스프라이트를 코드로 만든다. 사거리·조준 표시에 쓴다.
    /// </summary>
    public static class RingSprite
    {
        /// <param name="radius">반지름 (유닛)</param>
        /// <param name="thicknessPx">테두리 두께 (픽셀)</param>
        /// <param name="ppu">Pixels Per Unit (프로젝트 기준 64)</param>
        public static Sprite Create(float radius, int thicknessPx, int ppu, bool filled = false)
        {
            int r = Mathf.Max(2, Mathf.RoundToInt(radius * ppu));
            int size = r * 2 + 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[size * size];
            float c = size * 0.5f;
            float outer = r;
            float inner = filled ? 0f : Mathf.Max(0f, r - thicknessPx);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c;
                    float dy = y + 0.5f - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    bool on = d <= outer && d >= inner;
                    pixels[y * size + x] = on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
        }
    }
}
