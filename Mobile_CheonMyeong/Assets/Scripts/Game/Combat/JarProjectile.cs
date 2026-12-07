using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 역귀의 호리병: 빙글빙글 날아가 플레이어에 맞으면 중독시킨다.
    /// 2026-12-05: 잘 보이게 크게(Look.scale) + 뒤에 초록 빛(DropGlow 그림, 숨 쉬듯) + 달빛에 어두워지지 않는 재질.
    /// 맞는 판정(HitRadius)은 그대로 — 커진 건 보이는 크기만.
    /// </summary>
    public class JarProjectile : MonoBehaviour
    {
        const float HitRadius = 0.45f;
        const float SpinDegreesPerSecond = 540f;
        static readonly Stack<JarProjectile> Pool = new Stack<JarProjectile>();

        /// <summary>호리병 모양 (역귀 EliteEnemy Inspector에서 정함)</summary>
        public struct Look
        {
            public Sprite sprite;
            public float scale;
            public Material material;
            public Sprite glowSprite;
            public Color glowColor;
            public float glowSize;
        }

        SpriteRenderer _sr;
        Transform _glow;
        SpriteRenderer _glowSr;
        Material _defaultMaterial;
        Color _glowColor;
        float _glowSize;
        float _age;
        Vector2 _dir;
        float _speed;
        float _left;
        float _poison;
        int _ticks;

        public static void Launch(Look look, Vector2 from, Vector2 to, float speed, float range, float poisonDamage, int poisonTicks)
        {
            JarProjectile j = null;
            while (Pool.Count > 0 && j == null)
                j = Pool.Pop();
            if (j == null)
            {
                var go = new GameObject("Jar");
                j = go.AddComponent<JarProjectile>();
                j._sr = go.AddComponent<SpriteRenderer>();
                j._sr.sortingOrder = 15;
                j._defaultMaterial = j._sr.sharedMaterial;
                // 빛은 회전하지 않게 따로 둔다 (호리병을 따라 위치만 옮김)
                var g = new GameObject("JarGlow");
                j._glow = g.transform;
                j._glowSr = g.AddComponent<SpriteRenderer>();
                j._glowSr.sortingOrder = 14;
                g.transform.SetParent(go.transform.parent, false);
            }
            j.gameObject.SetActive(true);
            j._sr.sprite = look.sprite;
            j._sr.sharedMaterial = look.material != null ? look.material : j._defaultMaterial;
            float s = look.scale > 0f ? look.scale : 1f;
            j.transform.localScale = new Vector3(s, s, 1f);
            j.transform.rotation = Quaternion.identity;
            j.transform.position = from;

            bool glow = look.glowSprite != null && look.glowSize > 0f;
            j._glow.gameObject.SetActive(glow);
            if (glow)
            {
                j._glowSr.sprite = look.glowSprite;
                j._glowSr.sharedMaterial = look.material != null ? look.material : j._defaultMaterial;
                j._glowColor = look.glowColor;
                j._glowSize = look.glowSize;
                j._glow.position = from;
            }
            j._age = Random.value;

            Vector2 d = to - from;
            j._dir = d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.down;
            j._speed = Mathf.Max(0.1f, speed);
            j._left = range / j._speed;
            j._poison = poisonDamage;
            j._ticks = poisonTicks;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            transform.position += (Vector3)(_dir * _speed * dt);
            transform.Rotate(0f, 0f, SpinDegreesPerSecond * dt);
            _left -= dt;
            UpdateGlow(dt);

            Player p = Player.Instance;
            if (p != null && !p.IsDead && !Hittable.RealmActive)
            {
                float r = HitRadius + p.Radius;
                if (((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude <= r * r)
                {
                    p.Poison(_poison, _ticks);
                    End();
                    return;
                }
            }
            if (_left <= 0f)
                End();
        }

        // 숨 쉬듯 밝기 45~85% · 크기 0.85~1.15배 (0.5초 주기, 날아가는 동안이라 영혼보다 빠르게)
        void UpdateGlow(float dt)
        {
            if (_glow == null || !_glow.gameObject.activeSelf) return;
            _age += dt / 0.5f;
            float t = 0.5f - 0.5f * Mathf.Cos(_age * Mathf.PI * 2f);
            _glow.position = transform.position;
            float s = _glowSize * Mathf.Lerp(0.85f, 1.15f, t);
            _glow.localScale = new Vector3(s, s, 1f);
            Color c = _glowColor;
            c.a = Mathf.Lerp(0.45f, 0.85f, t);
            _glowSr.color = c;
        }

        void End()
        {
            if (_glow != null) _glow.gameObject.SetActive(false);
            gameObject.SetActive(false);
            Pool.Push(this);
        }

        void OnDestroy()
        {
            if (_glow != null) Destroy(_glow.gameObject);
        }
    }
}
