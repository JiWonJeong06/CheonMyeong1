using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 플레이어 투사체 (부적·신칼·화살·부채 바람). 곧게 날아가거나 대상을 향해 꺾이고(유도),
    /// 정한 수만큼 꿰뚫고, 맞은 원귀를 밀어낼 수 있다. 원본 그림은 왼쪽을 향한다.
    /// </summary>
    public class PlayerProjectile : MonoBehaviour
    {
        static readonly Stack<PlayerProjectile> Pool = new Stack<PlayerProjectile>();

        SpriteRenderer _sr;
        Vector2 _dir;
        float _speed, _travelLeft, _radius, _homing, _spin, _angle;
        int _pierceLeft;
        int _bounceLeft;
        float _bounceRange;
        float _ratio = 1f;
        bool _basic = true;
        Hittable _target;
        Player _owner;
        readonly HashSet<Hittable> _hit = new HashSet<Hittable>();

        /// <summary>기본 공격 투사체 (캐릭터 스탯대로)</summary>
        public static void Launch(Player owner, Sprite sprite, Vector2 from, Vector2 dir, Hittable target)
        {
            var s = owner.Stats;
            var p = Take(owner, sprite, from, dir, s.projectileScale);
            p._speed = s.projectileSpeed;
            p._travelLeft = owner.AttackRange + 1f;
            var bounce = owner.Sinnaerim != null ? owner.Sinnaerim.BasicBounce : null; // 이아라 신내림
            p._bounceLeft = bounce != null ? Mathf.Max(0, bounce.count) : 0;
            p._bounceRange = bounce != null ? bounce.range : 0f;
            p._radius = s.projectileRadius;
            p._homing = s.homingDegreesPerSecond;
            p._spin = s.projectileSpinDegreesPerSecond;
            int extra = owner.Passive != null ? owner.Passive.ExtraPierce : 0; // 최환조 패시브
            p._pierceLeft = s.projectilePierce < 0 ? -1 : s.projectilePierce + extra;
            p._target = target;
            p._ratio = 1f;
            p._basic = true;
            p.ApplyRotation();
        }

        /// <summary>패시브·신통력 투사체: 곧게 날아가고 공격력 × ratio 피해 (pierce -1 = 끝까지 꿰뚫음)</summary>
        public static void LaunchShot(Player owner, Sprite sprite, Vector2 from, Vector2 dir, float speed, float range,
                                      float radius, float scale, int pierce, float ratio)
        {
            var p = Take(owner, sprite, from, dir, scale);
            p._speed = speed;
            p._travelLeft = range;
            p._radius = radius;
            p._homing = 0f;
            p._spin = 0f;
            p._pierceLeft = pierce;
            p._target = null;
            p._ratio = ratio;
            p._basic = false;
            p._bounceLeft = 0;
            p.ApplyRotation();
        }

        static PlayerProjectile Take(Player owner, Sprite sprite, Vector2 from, Vector2 dir, float scale)
        {
            PlayerProjectile p = null;
            while (Pool.Count > 0 && p == null) p = Pool.Pop();
            if (p == null)
            {
                var go = new GameObject("PlayerProjectile");
                p = go.AddComponent<PlayerProjectile>();
                p._sr = go.AddComponent<SpriteRenderer>();
                p._sr.sortingOrder = 15;
            }
            p.gameObject.SetActive(true);
            p._owner = owner;
            p._sr.sprite = sprite;
            p.transform.position = from;
            p.transform.localScale = Vector3.one * scale;
            p._dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.left;
            p._angle = Mathf.Atan2(p._dir.y, p._dir.x) * Mathf.Rad2Deg;
            p._hit.Clear();
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_homing > 0f && _target != null && _target.CanBeHit)
            {
                Vector2 want = ((Vector2)_target.transform.position - (Vector2)transform.position).normalized;
                float a = Vector2.SignedAngle(_dir, want);
                float step = Mathf.Clamp(a, -_homing * dt, _homing * dt);
                _dir = (Vector2)(Quaternion.Euler(0f, 0f, step) * _dir);
            }
            float move = _speed * dt;
            transform.position += (Vector3)(_dir * move);
            _travelLeft -= move;
            if (_spin != 0f) _angle += _spin * dt;
            else _angle = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
            ApplyRotation();

            var list = Hittable.All;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (i >= list.Count) continue;
                Hittable h = list[i];
                if (h == null || !h.CanBeHit || h.HiddenFromRanged || _hit.Contains(h)) continue;
                float r = _radius + h.Radius;
                if (((Vector2)h.transform.position - (Vector2)transform.position).sqrMagnitude > r * r) continue;
                // 최환조 신내림: 꿰뚫을 때마다 피해 + (기본 공격만)
                float ramp = _basic && _owner.Sinnaerim != null ? _owner.Sinnaerim.PierceRamp * _hit.Count : 0f;
                _hit.Add(h);
                PlayerAttack.ApplyHit(_owner, h, transform.position, _ratio * (1f + ramp), _basic);
                if (_bounceLeft > 0 && Bounce()) return;  // 이아라 신내림: 다른 원귀로 튕김
                if (_pierceLeft < 0) continue;            // -1: 끝까지 꿰뚫음
                if (_pierceLeft-- <= 0) { End(); return; }
            }
            if (_travelLeft <= 0f) End();
        }

        /// <summary>가까운 다른 원귀로 방향을 바꾼다 (없으면 false)</summary>
        bool Bounce()
        {
            Hittable next = null;
            float best = float.MaxValue;
            Vector2 at = transform.position;
            var list = Hittable.All;
            for (int i = 0; i < list.Count; i++)
            {
                var h = list[i];
                if (h == null || !h.CanBeHit || h.HiddenFromRanged || _hit.Contains(h)) continue;
                float r = _bounceRange + h.Radius;
                float sq = ((Vector2)h.transform.position - at).sqrMagnitude;
                if (sq <= r * r && sq < best) { best = sq; next = h; }
            }
            if (next == null) return false;
            _bounceLeft--;
            _dir = ((Vector2)next.transform.position - at).normalized;
            _target = next;
            _travelLeft = _bounceRange + 1f;
            return true;
        }

        void ApplyRotation()
        {
            // 원본 그림은 왼쪽(-X)을 향한다
            transform.rotation = Quaternion.Euler(0f, 0f, _angle - 180f);
            _sr.flipY = _spin == 0f && _dir.x > 0f; // 오른쪽으로 갈 때 위아래가 뒤집히지 않게
        }

        void End()
        {
            gameObject.SetActive(false);
            Pool.Push(this);
        }
    }
}
