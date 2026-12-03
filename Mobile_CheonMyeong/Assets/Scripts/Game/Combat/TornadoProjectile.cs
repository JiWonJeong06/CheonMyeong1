using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 어린 억쇠의 흙먼지 회오리: 곧게 날아가 맞으면 피해 + 밀침. 한 번만 맞힌다.
    /// </summary>
    public class TornadoProjectile : MonoBehaviour
    {
        SpriteRenderer _sr;
        Sprite[] _frames;
        Vector2 _dir;
        float _speed, _left, _radius, _damage, _knock, _anim;
        bool _hit;

        public static void Launch(Sprite[] frames, Vector2 from, Vector2 dir, float speed, float distance,
                                  float hitRadius, float damage, float knockback)
        {
            var go = new GameObject("Tornado");
            var t = go.AddComponent<TornadoProjectile>();
            t._sr = go.AddComponent<SpriteRenderer>();
            t._sr.sortingOrder = 15;
            t._frames = frames;
            if (frames != null && frames.Length > 0) t._sr.sprite = frames[0];
            go.transform.position = from;
            t._dir = dir.normalized;
            t._speed = Mathf.Max(0.1f, speed);
            t._left = distance / t._speed;
            t._radius = hitRadius;
            t._damage = damage;
            t._knock = knockback;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            transform.position += (Vector3)(_dir * _speed * dt);
            _left -= dt;
            _anim += dt;
            if (_frames != null && _frames.Length > 0)
                _sr.sprite = _frames[Mathf.FloorToInt(_anim / 0.1f) % _frames.Length];

            Player p = Player.Instance;
            if (!_hit && p != null && !p.IsDead)
            {
                float r = _radius + p.Radius;
                if (((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude <= r * r)
                {
                    _hit = true;
                    p.TakeDamage(_damage);
                    p.Knockback(transform.position, _knock);
                }
            }
            if (_left <= 0f)
                Destroy(gameObject);
        }
    }
}
