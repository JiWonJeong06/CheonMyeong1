using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    // 공통 공격 신통력 9종. 수치는 각 신통력 에셋(Data/Sintong)의 단계 값, 문서에 없는 세부(거리·속도·판정)는 에셋 「동작 세부」.

    /// <summary>도깨비불 부적: 원귀 쪽으로 부적을 던져 도깨비불 장판. 각성: 장판이 사라질 때 폭발.</summary>
    public class FireCharmAbility : SintongAbility
    {
        class Flight { public SpriteRenderer r; public Vector2 from, to; public float t, total; }
        class Field { public SpriteRenderer r; public Vector2 pos; public float left, tick, radius; }
        readonly List<Flight> _flights = new List<Flight>();
        readonly List<Field> _fields = new List<Field>();
        readonly List<Hittable> _targets = new List<Hittable>();

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                timer = Cd(L.cooldown);
                int n = Count(L.count);
                RandomTargets(PlayerPos, data.range, n, _targets);
                for (int i = 0; i < n; i++)
                {
                    Vector2 to = i < _targets.Count ? (Vector2)_targets[i].transform.position : RandomAround(PlayerPos, 1.5f, 3f);
                    var r = SintongFx.Get(data.sprite, 16, data.spriteScale);
                    _flights.Add(new Flight { r = r, from = PlayerPos, to = to, t = 0f, total = 0.45f });
                }
            }
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                var f = _flights[i];
                f.t += dt;
                float k = Mathf.Clamp01(f.t / f.total);
                Vector2 p = Vector2.Lerp(f.from, f.to, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 1.2f);
                f.r.transform.position = p;
                f.r.transform.rotation = Quaternion.Euler(0f, 0f, k * 540f);
                if (k >= 1f)
                {
                    SintongFx.Release(f.r);
                    _flights.RemoveAt(i);
                    float radius = L.radius * Area;
                    var fr = SintongFx.Get(data.sprite2, -40, radius * 2f / SintongFx.SpriteWidth(data.sprite2));
                    fr.transform.position = f.to;
                    _fields.Add(new Field { r = fr, pos = f.to, left = L.duration * Dur, tick = 0f, radius = radius });
                }
            }
            for (int i = _fields.Count - 1; i >= 0; i--)
            {
                var f = _fields[i];
                f.left -= dt;
                f.tick -= dt;
                if (f.tick <= 0f)
                {
                    f.tick = L.interval;
                    HitCircle(f.pos, f.radius, L.damage);
                }
                var c = f.r.color; c.a = 0.75f + 0.25f * Mathf.Sin(Time.time * 8f + i); f.r.color = c;
                if (f.left <= 0f)
                {
                    if (Awakened)
                    {
                        float br = L.bonusRadius * Area;
                        HitCircle(f.pos, br, L.bonusDamage);
                        Burst(f.pos, br);
                    }
                    SintongFx.Release(f.r);
                    _fields.RemoveAt(i);
                }
            }
        }

        public override void Dispose()
        {
            foreach (var f in _flights) SintongFx.Release(f.r);
            foreach (var f in _fields) SintongFx.Release(f.r);
        }
    }

    /// <summary>오방 방울: 방울이 몸 둘레를 돌며 닿은 원귀에 피해 (돌고 쉼). 각성: 계속 돌고, 닿으면 기절.</summary>
    public class BellsAbility : SintongAbility
    {
        readonly List<SpriteRenderer> _bells = new List<SpriteRenderer>();
        readonly Dictionary<Hittable, float> _next = new Dictionary<Hittable, float>();
        bool _spinning;
        float _angle;

        public override void SetLevel(int newLevel)
        {
            base.SetLevel(newLevel);
            if (_spinning) Show(true);
        }

        void Show(bool on)
        {
            int want = on ? Mathf.Max(1, L.count) : 0;
            while (_bells.Count < want) _bells.Add(SintongFx.Get(data.sprite, 16, data.spriteScale));
            while (_bells.Count > want) { SintongFx.Release(_bells[_bells.Count - 1]); _bells.RemoveAt(_bells.Count - 1); }
        }

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                if (_spinning && !Awakened)
                {
                    _spinning = false;
                    timer = Cd(L.cooldown); // 쉼
                    Show(false);
                }
                else
                {
                    _spinning = true;
                    timer = L.duration * Dur; // 도는 시간
                    Show(true);
                }
            }
            if (Awakened && !_spinning) { _spinning = true; Show(true); }
            if (!_spinning) return;
            if (Awakened) timer = 1f; // 사라지지 않음

            _angle += data.speed * dt;
            float orbit = L.radius * Area;
            float t = Time.time;
            for (int i = 0; i < _bells.Count; i++)
            {
                float a = (_angle + 360f * i / _bells.Count) * Mathf.Deg2Rad;
                Vector2 pos = PlayerPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * orbit + Vector2.up * 0.3f;
                _bells[i].transform.position = pos;
                var all = Hittable.All;
                for (int k = all.Count - 1; k >= 0; k--)
                {
                    if (k >= all.Count) continue;
                    var h = all[k];
                    if (h == null || !h.CanBeHit) continue;
                    float r = data.hitRadius + h.Radius;
                    if (((Vector2)h.transform.position - pos).sqrMagnitude > r * r) continue;
                    if (_next.TryGetValue(h, out float nt) && t < nt) continue;
                    _next[h] = t + L.interval;
                    Hit(h, L.damage, pos);
                    if (Awakened && L.control > 0f) h.Stun(L.control);
                }
            }
            if (_next.Count > 200) _next.Clear();
        }

        public override void Dispose() { Show(false); }
    }

    /// <summary>솟대 새: 머리 위를 맴도는 새가 가까운 원귀에게 깃털을 쏨. 각성(봉황): 깃털 여러 갈래.</summary>
    public class BirdAbility : SintongAbility
    {
        readonly List<SpriteRenderer> _birds = new List<SpriteRenderer>();
        readonly List<float> _fire = new List<float>();

        public override void SetLevel(int newLevel)
        {
            base.SetLevel(newLevel);
            int want = Mathf.Max(1, L.count);
            while (_birds.Count < want) { _birds.Add(SintongFx.Get(data.sprite, 17, data.spriteScale)); _fire.Add(0.3f * _birds.Count); }
        }

        public override void Tick(float dt)
        {
            float t = Time.time;
            for (int i = 0; i < _birds.Count; i++)
            {
                float a = t * 1.6f + Mathf.PI * 2f * i / _birds.Count;
                Vector2 pos = PlayerPos + new Vector2(Mathf.Cos(a) * 0.9f, 1.4f + Mathf.Sin(a) * 0.25f);
                var b = _birds[i];
                b.flipX = Mathf.Sin(a) > 0f; // 그림은 왼쪽을 봄
                b.transform.position = pos;

                _fire[i] -= dt;
                if (_fire[i] > 0f) continue;
                Hittable target = Hittable.FindNearest(pos, data.range, true);
                if (target == null) { _fire[i] = 0.2f; continue; }
                _fire[i] = Cd(L.interval);
                Vector2 dir = ((Vector2)target.transform.position - pos).normalized;
                int shots = Awakened ? Mathf.Max(1, L.subCount) : 1;
                for (int s = 0; s < shots; s++)
                {
                    float ang = (s - (shots - 1) * 0.5f) * 15f;
                    Vector2 d = Quaternion.Euler(0f, 0f, ang) * dir;
                    PlayerProjectile.LaunchShot(P, data.sprite2, pos, d, data.speed, data.range + 1f, data.hitRadius, data.spriteScale, 0, L.damage);
                }
            }
        }

        public override void Dispose()
        {
            foreach (var b in _birds) SintongFx.Release(b);
            _birds.Clear();
        }
    }

    /// <summary>맷돌: 원귀 위로 맷돌이 떨어짐 (그림자 예고). 각성(천근 맷돌): 떨어진 뒤 굴러감.</summary>
    public class MillstoneAbility : SintongAbility
    {
        const float Warn = 0.45f, Drop = 3f;
        class Stone { public SpriteRenderer r, shadow; public Vector2 pos, dir; public float t, roll, tick; public bool landed; }
        readonly List<Stone> _stones = new List<Stone>();
        readonly List<Hittable> _targets = new List<Hittable>();

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                timer = Cd(L.cooldown);
                int n = Count(L.count);
                RandomTargets(PlayerPos, data.range, n, _targets);
                for (int i = 0; i < n; i++)
                {
                    Vector2 at = i < _targets.Count ? (Vector2)_targets[i].transform.position : RandomAround(PlayerPos, 1f, 3f);
                    float radius = L.radius * Area;
                    var sh = SintongFx.Get(data.sprite2, -39, radius * 2f / SintongFx.SpriteWidth(data.sprite2));
                    sh.transform.position = at;
                    var r = SintongFx.Get(data.sprite, 18, data.spriteScale * (radius / 0.8f));
                    r.transform.position = at + Vector2.up * Drop;
                    _stones.Add(new Stone { r = r, shadow = sh, pos = at, t = 0f, dir = Random.insideUnitCircle.normalized });
                }
            }
            for (int i = _stones.Count - 1; i >= 0; i--)
            {
                var s = _stones[i];
                s.t += dt;
                float radius = L.radius * Area;
                if (!s.landed)
                {
                    float k = Mathf.Clamp01(s.t / Warn);
                    s.r.transform.position = s.pos + Vector2.up * (Drop * (1f - k * k));
                    if (k < 1f) continue;
                    s.landed = true;
                    SintongFx.Release(s.shadow); s.shadow = null;
                    HitCircle(s.pos, radius, L.damage);
                    Burst(s.pos, radius);
                    CameraFollow.Shake(0.03f, 0.08f);
                    s.roll = Awakened ? L.duration * Dur : 0.2f;
                    s.tick = L.interval;
                    continue;
                }
                s.roll -= dt;
                if (Awakened)
                {
                    s.pos += s.dir * data.speed * dt;
                    s.r.transform.position = s.pos;
                    s.r.transform.Rotate(0f, 0f, -360f * dt);
                    s.tick -= dt;
                    if (s.tick <= 0f) { s.tick = L.interval; HitCircle(s.pos, radius, L.bonusDamage); }
                }
                if (s.roll <= 0f)
                {
                    SintongFx.Release(s.r);
                    _stones.RemoveAt(i);
                }
            }
        }

        public override void Dispose()
        {
            foreach (var s in _stones) { SintongFx.Release(s.r); SintongFx.Release(s.shadow); }
        }
    }

    /// <summary>돌아오는 부채: 원귀 쪽으로 날아갔다 돌아옴 (갈 때·올 때 피해). 각성(세 부채): 세 방향으로.</summary>
    public class FanAbility : SintongAbility
    {
        class Fan { public SpriteRenderer r; public Vector2 pos, dir; public float out_; public bool back; public HashSet<Hittable> hit = new HashSet<Hittable>(); }
        readonly List<Fan> _fans = new List<Fan>();
        readonly List<Hittable> _targets = new List<Hittable>();

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                timer = Cd(L.cooldown);
                int n = Count(L.count);
                Nearest(PlayerPos, data.range + 1f, n, _targets);
                for (int i = 0; i < n; i++)
                {
                    Vector2 dir = i < _targets.Count
                        ? ((Vector2)_targets[i].transform.position - PlayerPos).normalized
                        : (Vector2)(Quaternion.Euler(0f, 0f, i * 40f) * FacingDir());
                    int ways = Awakened ? Mathf.Max(1, L.subCount) : 1;
                    for (int w = 0; w < ways; w++)
                    {
                        float ang = (w - (ways - 1) * 0.5f) * 25f;
                        Vector2 d = Quaternion.Euler(0f, 0f, ang) * dir;
                        float size = L.radius / Mathf.Max(0.01f, data.levels[0].radius);
                        var r = SintongFx.Get(data.sprite, 16, data.spriteScale * size * Area);
                        _fans.Add(new Fan { r = r, pos = PlayerPos, dir = d, out_ = data.range });
                    }
                }
            }
            for (int i = _fans.Count - 1; i >= 0; i--)
            {
                var f = _fans[i];
                float step = data.speed * dt;
                if (!f.back)
                {
                    f.pos += f.dir * step;
                    f.out_ -= step;
                    if (f.out_ <= 0f) { f.back = true; f.hit.Clear(); }
                }
                else
                {
                    Vector2 to = PlayerPos - f.pos;
                    if (to.magnitude <= step + 0.2f)
                    {
                        SintongFx.Release(f.r);
                        _fans.RemoveAt(i);
                        continue;
                    }
                    f.pos += to.normalized * step;
                }
                f.r.transform.position = f.pos;
                f.r.transform.Rotate(0f, 0f, 720f * dt);
                float hr = L.radius * Area;
                var all = Hittable.All;
                for (int k = all.Count - 1; k >= 0; k--)
                {
                    if (k >= all.Count) continue;
                    var h = all[k];
                    if (h == null || !h.CanBeHit || h.HiddenFromRanged || f.hit.Contains(h)) continue;
                    float r = hr + h.Radius;
                    if (((Vector2)h.transform.position - f.pos).sqrMagnitude > r * r) continue;
                    f.hit.Add(h);
                    Hit(h, L.damage, f.pos);
                }
            }
        }

        public override void Dispose()
        {
            foreach (var f in _fans) SintongFx.Release(f.r);
        }
    }

    /// <summary>벽력: 원귀 위로 벼락. 각성(뇌신): 맞은 원귀에서 가까운 원귀로 연쇄.</summary>
    public class LightningAbility : SintongAbility
    {
        readonly List<Hittable> _targets = new List<Hittable>();
        readonly List<Hittable> _near = new List<Hittable>();
        readonly List<Hittable> _struck = new List<Hittable>();

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer > 0f) return;
            RandomTargets(PlayerPos, data.range, Mathf.Max(1, L.count), _targets);
            if (_targets.Count == 0) { timer = 0.2f; return; }
            timer = Cd(L.cooldown);
            float radius = L.radius * Area;
            foreach (var t in _targets)
            {
                Vector2 at = t.transform.position;
                Strike(at, 1f);
                _struck.Clear();
                HitCircle(at, radius, L.damage, _struck);
                if (!Awakened) continue;
                // 연쇄: 맞은 원귀 둘레의 다른 원귀
                Nearest(at, 3f, Mathf.Max(0, L.subCount) + 1, _near);
                int chained = 0;
                foreach (var n in _near)
                {
                    if (n == t || chained >= L.subCount) continue;
                    chained++;
                    Strike(n.transform.position, 0.6f);
                    Hit(n, L.bonusDamage, at);
                }
            }
            CameraFollow.Shake(0.02f, 0.06f);
        }

        void Strike(Vector2 at, float scale)
        {
            if (data.sprite2 != null) SintongFx.Pulse(data.sprite2, at, data.spriteScale * scale, 0.18f, 25);
        }
    }

    /// <summary>금줄 결계: 몸 둘레 원 안 원귀에게 피해 + 느려짐 (늘 켜짐). 각성(금줄 속박): 처음 들어온 원귀를 묶음.</summary>
    public class RopeAbility : SintongAbility
    {
        SpriteRenderer _ring;
        readonly HashSet<Hittable> _inside = new HashSet<Hittable>();
        readonly HashSet<Hittable> _nowInside = new HashSet<Hittable>();
        readonly Dictionary<Hittable, float> _rootReady = new Dictionary<Hittable, float>();

        public override void Tick(float dt)
        {
            float radius = L.radius * Area;
            if (_ring == null) _ring = SintongFx.Get(data.sprite, -38, 1f);
            _ring.transform.position = PlayerPos;
            _ring.transform.localScale = Vector3.one * (radius * 2f / SintongFx.SpriteWidth(data.sprite));
            _ring.transform.Rotate(0f, 0f, 20f * dt);

            _nowInside.Clear();
            var all = Hittable.All;
            float now = Time.time;
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i];
                if (h == null || !h.CanBeHit) continue;
                float r = radius + h.Radius;
                if (((Vector2)h.transform.position - PlayerPos).sqrMagnitude > r * r) continue;
                _nowInside.Add(h);
                h.Slow(L.slow, 0.3f);
                if (Awakened && !_inside.Contains(h) && (!_rootReady.TryGetValue(h, out float ready) || now >= ready))
                {
                    _rootReady[h] = now + L.cooldown;
                    h.Root(L.control);
                }
            }
            _inside.Clear();
            foreach (var h in _nowInside) _inside.Add(h);
            if (_rootReady.Count > 200) _rootReady.Clear();

            timer -= dt;
            if (timer > 0f) return;
            timer = L.interval;
            HitCircle(PlayerPos, radius, L.damage);
        }

        public override void Dispose() { SintongFx.Release(_ring); _ring = null; }
    }

    /// <summary>제기: 원귀 사이를 튕겨 다니며 피해. 각성(제기왕): 튕길 때마다 작은 폭발.</summary>
    public class JegiAbility : SintongAbility
    {
        class Ball { public SpriteRenderer r; public Vector2 pos, dir; public float left; public int bounces; public Hittable last; public float lastTime; }
        readonly List<Ball> _balls = new List<Ball>();
        readonly List<Hittable> _targets = new List<Hittable>();

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                timer = Cd(L.cooldown);
                int n = Count(L.count);
                RandomTargets(PlayerPos, data.range, n, _targets);
                for (int i = 0; i < n; i++)
                {
                    Vector2 dir = i < _targets.Count
                        ? ((Vector2)_targets[i].transform.position - PlayerPos).normalized
                        : Random.insideUnitCircle.normalized;
                    var r = SintongFx.Get(data.sprite, 16, data.spriteScale);
                    _balls.Add(new Ball { r = r, pos = PlayerPos + Vector2.up * 0.3f, dir = dir, left = L.duration * Dur });
                }
            }
            for (int i = _balls.Count - 1; i >= 0; i--)
            {
                var b = _balls[i];
                b.left -= dt;
                b.pos += b.dir * data.speed * dt;
                // 너무 멀어지면 플레이어 쪽으로 꺾음
                if ((b.pos - PlayerPos).sqrMagnitude > data.range * data.range)
                    b.dir = (PlayerPos - b.pos).normalized;
                b.r.transform.position = b.pos + Vector2.up * Mathf.Abs(Mathf.Sin(b.left * 10f)) * 0.25f;
                var all = Hittable.All;
                for (int k = all.Count - 1; k >= 0; k--)
                {
                    if (k >= all.Count) continue;
                    var h = all[k];
                    if (h == null || !h.CanBeHit || h.HiddenFromRanged) continue;
                    if (h == b.last && Time.time - b.lastTime < 0.4f) continue;
                    float r = data.hitRadius + h.Radius;
                    if (((Vector2)h.transform.position - b.pos).sqrMagnitude > r * r) continue;
                    Hit(h, L.damage, b.pos);
                    if (Awakened)
                    {
                        float br = L.bonusRadius * Area;
                        HitCircle(b.pos, br, L.bonusDamage);
                        Burst(b.pos, br);
                    }
                    b.last = h; b.lastTime = Time.time;
                    b.bounces++;
                    // 다음 원귀 쪽으로 튕김
                    Hittable next = null; float best = float.MaxValue;
                    for (int j = 0; j < all.Count; j++)
                    {
                        var o = all[j];
                        if (o == null || o == h || !o.CanBeHit || o.HiddenFromRanged) continue;
                        float sq = ((Vector2)o.transform.position - b.pos).sqrMagnitude;
                        if (sq < best && sq < 16f) { best = sq; next = o; }
                    }
                    b.dir = next != null ? ((Vector2)next.transform.position - b.pos).normalized : Random.insideUnitCircle.normalized;
                    break;
                }
                if (b.left <= 0f || b.bounces >= Mathf.Max(1, L.subCount))
                {
                    SintongFx.Release(b.r);
                    _balls.RemoveAt(i);
                }
            }
        }

        public override void Dispose()
        {
            foreach (var b in _balls) SintongFx.Release(b.r);
        }
    }

    /// <summary>신기전: 원귀에게 로켓을 쏴 맞으면 폭발. 각성(화차): 발 수 배로 부채꼴.</summary>
    public class RocketAbility : SintongAbility
    {
        class Rocket { public SpriteRenderer r; public Vector2 pos, dir; public Hittable target; public float left; }
        readonly List<Rocket> _rockets = new List<Rocket>();
        readonly List<Hittable> _targets = new List<Hittable>();

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                Nearest(PlayerPos, data.range, 1, _targets);
                if (_targets.Count == 0) timer = 0.2f;
                else
                {
                    timer = Cd(L.cooldown);
                    int n = Count(L.count) * (Awakened ? Mathf.Max(1, L.subCount) : 1);
                    Nearest(PlayerPos, data.range, n, _targets);
                    Vector2 baseDir = ((Vector2)_targets[0].transform.position - PlayerPos).normalized;
                    for (int i = 0; i < n; i++)
                    {
                        float ang = (i - (n - 1) * 0.5f) * 12f;
                        Vector2 d = Quaternion.Euler(0f, 0f, ang) * baseDir;
                        var r = SintongFx.Get(data.sprite, 17, data.spriteScale);
                        _rockets.Add(new Rocket { r = r, pos = PlayerPos + Vector2.up * 0.5f, dir = d,
                                                  target = _targets[i % _targets.Count], left = data.range + 3f });
                    }
                }
            }
            for (int i = _rockets.Count - 1; i >= 0; i--)
            {
                var k = _rockets[i];
                if (k.target != null && k.target.CanBeHit)
                {
                    Vector2 want = ((Vector2)k.target.transform.position - k.pos).normalized;
                    float a = Vector2.SignedAngle(k.dir, want);
                    k.dir = Quaternion.Euler(0f, 0f, Mathf.Clamp(a, -240f * dt, 240f * dt)) * k.dir;
                }
                float step = data.speed * dt;
                k.pos += k.dir * step;
                k.left -= step;
                k.r.transform.position = k.pos;
                k.r.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(k.dir.y, k.dir.x) * Mathf.Rad2Deg - 180f);
                k.r.flipY = k.dir.x > 0f;
                bool boom = k.left <= 0f;
                var all = Hittable.All;
                for (int j = 0; j < all.Count && !boom; j++)
                {
                    var h = all[j];
                    if (h == null || !h.CanBeHit || h.HiddenFromRanged) continue;
                    float r = data.hitRadius + h.Radius;
                    if (((Vector2)h.transform.position - k.pos).sqrMagnitude <= r * r) boom = true;
                }
                if (!boom) continue;
                float radius = L.radius * Area;
                HitCircle(k.pos, radius, L.damage);
                Burst(k.pos, radius);
                SintongFx.Release(k.r);
                _rockets.RemoveAt(i);
            }
        }

        public override void Dispose()
        {
            foreach (var k in _rockets) SintongFx.Release(k.r);
        }
    }
}
