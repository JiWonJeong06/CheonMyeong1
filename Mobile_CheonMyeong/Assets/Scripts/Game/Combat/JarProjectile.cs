using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 역귀의 호리병: 빙글빙글 날아가 플레이어에 맞으면 중독시킨다.
    /// </summary>
    public class JarProjectile : MonoBehaviour
    {
        const float HitRadius = 0.45f;
        const float SpinDegreesPerSecond = 540f;
        static readonly Stack<JarProjectile> Pool = new Stack<JarProjectile>();

        SpriteRenderer _sr;
        Vector2 _dir;
        float _speed;
        float _left;
        float _poison;
        int _ticks;

        public static void Launch(Sprite sprite, Vector2 from, Vector2 to, float speed, float range, float poisonDamage, int poisonTicks)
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
            }
            j.gameObject.SetActive(true);
            j._sr.sprite = sprite;
            j.transform.position = from;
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

        void End()
        {
            gameObject.SetActive(false);
            Pool.Push(this);
        }
    }
}
