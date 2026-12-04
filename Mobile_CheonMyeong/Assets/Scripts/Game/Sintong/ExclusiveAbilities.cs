using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    // 캐릭터 전용 공격 신통력 16종 (캐릭터당 2종). 수치는 각 신통력 에셋(Data/Sintong/Ex_*)의 단계 값,
    // 문서에 없는 세부(거리·속도·판정·흩어짐)는 에셋 「동작 세부」 (Claude가 정한 값).

    /// <summary>움직이는 물건 하나가 지나가며 한 번씩 때리는 도우미</summary>
    static class Sweep
    {
        /// <summary>pos 둘레 radius에 닿은, 아직 안 맞은 것을 hit에 넣고 돌려준다</summary>
        public static void Touch(Vector2 pos, float radius, HashSet<Hittable> hit, List<Hittable> result, bool ranged)
        {
            result.Clear();
            var all = Hittable.All;
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i];
                if (h == null || !h.CanBeHit || (ranged && h.HiddenFromRanged) || hit.Contains(h)) continue;
                float r = radius + h.Radius;
                if (((Vector2)h.transform.position - pos).sqrMagnitude > r * r) continue;
                hit.Add(h);
                result.Add(h);
            }
        }
    }

    // ───────────────────────── 하영 ─────────────────────────

    /// <summary>하영 검무: 제자리에서 한 바퀴 돌며 둘레 전체를 벤다. 각성: 끝날 때 칼바람 8방향.</summary>
    public class SwordDanceAbility : SintongAbility
    {
        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer > 0f) return;
            float radius = L.radius * Area;
            if (!AnyWithin(PlayerPos, radius)) { timer = 0.2f; return; }
            timer = Cd(L.cooldown);
            Vector2 c = PlayerPos;
            if (data.sprite != null)
                SintongFx.Pulse(data.sprite, c, radius * 2f / SintongFx.SpriteWidth(data.sprite), 0.3f, 19);
            HitCircle(c, radius, L.damage);
            if (!Awakened || data.sprite2 == null) return;
            int n = Mathf.Max(1, L.subCount);
            for (int i = 0; i < n; i++)
            {
                Vector2 d = Quaternion.Euler(0f, 0f, i * 360f / n) * Vector2.right;
                PlayerProjectile.LaunchShot(P, data.sprite2, c, d, data.speed, data.range, data.hitRadius, data.spriteScale, -1, L.bonusDamage);
            }
        }
    }

    /// <summary>하영 칠성 검비: 원귀 무리 위로 칼 일곱 자루가 쏟아진다. 각성: 꽂힌 자리 칼날 장판.</summary>
    public class SevenSwordsAbility : SintongAbility
    {
        class Sword { public SpriteRenderer r; public Vector2 at; public float delay, t; }
        class Field { public SpriteRenderer r; public Vector2 pos; public float left, tick, radius; }
        readonly List<Sword> _swords = new List<Sword>();
        readonly List<Field> _fields = new List<Field>();
        readonly List<Hittable> _buf = new List<Hittable>();
        const float FallTime = 0.22f, FallHeight = 3f;

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                var center = Densest(PlayerPos, data.range, data.spread, _buf);
                if (center == null) timer = 0.2f;
                else
                {
                    timer = Cd(L.cooldown);
                    Vector2 c = center.transform.position;
                    int n = Mathf.Max(1, L.count);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 at = i == 0 ? c : RandomAround(c, 0.3f, data.spread);
                        var r = SintongFx.Get(data.sprite, 22, data.spriteScale);
                        r.transform.position = at + Vector2.up * FallHeight;
                        r.enabled = false;
                        _swords.Add(new Sword { r = r, at = at, delay = i * 0.06f });
                    }
                }
            }
            for (int i = _swords.Count - 1; i >= 0; i--)
            {
                var s = _swords[i];
                if (s.delay > 0f) { s.delay -= dt; continue; }
                s.r.enabled = true;
                s.t += dt;
                float k = Mathf.Clamp01(s.t / FallTime);
                s.r.transform.position = s.at + Vector2.up * (FallHeight * (1f - k));
                if (k < 1f) continue;
                float radius = L.radius * Area;
                HitCircle(s.at, radius, L.damage);
                Burst(s.at, radius);
                SintongFx.Release(s.r);
                _swords.RemoveAt(i);
                if (Awakened && data.sprite2 != null)
                {
                    var fr = SintongFx.Get(data.sprite2, -40, radius * 2f / SintongFx.SpriteWidth(data.sprite2));
                    fr.transform.position = s.at;
                    _fields.Add(new Field { r = fr, pos = s.at, left = L.duration * Dur, tick = L.interval, radius = radius });
                }
            }
            for (int i = _fields.Count - 1; i >= 0; i--)
            {
                var f = _fields[i];
                f.left -= dt;
                f.tick -= dt;
                if (f.tick <= 0f) { f.tick = L.interval; HitCircle(f.pos, f.radius, L.bonusDamage); }
                if (f.left <= 0f) { SintongFx.Release(f.r); _fields.RemoveAt(i); }
            }
        }

        public override void Dispose()
        {
            foreach (var s in _swords) SintongFx.Release(s.r);
            foreach (var f in _fields) SintongFx.Release(f.r);
        }
    }

    // ───────────────────────── 한주원 ─────────────────────────

    /// <summary>한주원 결박부: 부적이 원귀 여럿에 붙어 묶는다 (보스는 느려짐). 각성: 묶인 원귀가 받는 피해 +30%.</summary>
    public class BindCharmAbility : SintongAbility
    {
        class Charm { public SpriteRenderer r; public Hittable target; public Vector2 from; public float t, stay; public bool landed; }
        readonly List<Charm> _charms = new List<Charm>();
        readonly List<Hittable> _targets = new List<Hittable>();
        const float FlyTime = 0.25f;

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                Nearest(PlayerPos, data.range, Mathf.Max(1, L.count), _targets);
                if (_targets.Count == 0) timer = 0.2f;
                else
                {
                    timer = Cd(L.cooldown);
                    foreach (var t in _targets)
                        _charms.Add(new Charm { r = SintongFx.Get(data.sprite, 21, data.spriteScale), target = t, from = PlayerPos });
                }
            }
            for (int i = _charms.Count - 1; i >= 0; i--)
            {
                var c = _charms[i];
                bool alive = c.target != null && c.target.isActiveAndEnabled && !c.target.IsDying;
                if (!c.landed)
                {
                    if (!alive) { Drop(i); continue; }
                    c.t += dt;
                    float k = Mathf.Clamp01(c.t / FlyTime);
                    c.r.transform.position = Vector2.Lerp(c.from, c.target.transform.position, k);
                    if (k < 1f) continue;
                    c.landed = true;
                    float sec = L.control * Dur;
                    c.stay = sec;
                    Hit(c.target, L.damage, c.target.transform.position);
                    if (c.target.TargetPriority >= 2) c.target.Slow(Hittable.BossControlSlow, sec);
                    else
                    {
                        c.target.Root(sec);
                        if (Awakened && L.bonusDamage > 0f)
                        {
                            c.target.damageTakenBonus = L.bonusDamage;
                            c.target.damageTakenBonusUntil = Time.time + sec;
                        }
                    }
                    continue;
                }
                c.stay -= dt;
                if (!alive || c.stay <= 0f) { Drop(i); continue; }
                c.r.transform.position = (Vector2)c.target.transform.position + Vector2.up * 0.35f;
            }
        }

        void Drop(int i)
        {
            SintongFx.Release(_charms[i].r);
            _charms.RemoveAt(i);
        }

        public override void Dispose()
        {
            foreach (var c in _charms) SintongFx.Release(c.r);
        }
    }

    /// <summary>
    /// 한주원 벽사부: 부적이 원귀에 붙어 잠시 뒤 터진다. 붙은 원귀가 죽으면 가까운 다른 원귀에 새 부적이 붙어 연쇄.
    /// 각성: 연쇄 제한 없음, 연쇄마다 피해가 줄어듦(하한 있음).
    /// </summary>
    public class WardCharmAbility : SintongAbility
    {
        class Charm { public SpriteRenderer r; public Hittable target; public Vector2 last; public float left, ratio; public int chainsLeft; }
        readonly List<Charm> _charms = new List<Charm>();
        readonly List<Charm> _add = new List<Charm>();
        readonly List<Hittable> _targets = new List<Hittable>();
        readonly List<Hittable> _near = new List<Hittable>();

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                int n = Count(L.count);
                RandomTargets(PlayerPos, data.range, n, _targets);
                if (_targets.Count == 0) timer = 0.2f;
                else
                {
                    timer = Cd(L.cooldown);
                    foreach (var t in _targets) Attach(t, L.damage, Awakened ? -1 : L.subCount);
                }
            }
            for (int i = _charms.Count - 1; i >= 0; i--)
            {
                var c = _charms[i];
                bool alive = c.target != null && c.target.isActiveAndEnabled && !c.target.IsDying;
                if (alive) c.last = (Vector2)c.target.transform.position;
                c.r.transform.position = c.last + Vector2.up * 0.35f;
                c.left -= dt;
                if (c.left > 0f) continue;
                float radius = L.radius * Area;
                HitCircle(c.last, radius, c.ratio);
                Burst(c.last, radius);
                SintongFx.Release(c.r);
                _charms.RemoveAt(i);
                bool died = c.target == null || !c.target.isActiveAndEnabled || c.target.IsDying;
                if (!died || c.chainsLeft == 0) continue;
                // 가까운 다른 원귀에 새 부적
                Nearest(c.last, data.spread, 2, _near);
                Hittable next = null;
                foreach (var h in _near) if (h != c.target && !h.IsDying) { next = h; break; }
                if (next == null) continue;
                float ratio = Awakened ? Mathf.Max(L.minDamage, c.ratio - L.bonusDamage) : c.ratio;
                Attach(next, ratio, c.chainsLeft < 0 ? -1 : c.chainsLeft - 1, true);
            }
            if (_add.Count > 0) { _charms.AddRange(_add); _add.Clear(); }
        }

        void Attach(Hittable t, float ratio, int chains, bool deferred = false)
        {
            var c = new Charm
            {
                r = SintongFx.Get(data.sprite, 21, data.spriteScale), target = t, last = t.transform.position,
                left = L.duration, ratio = ratio, chainsLeft = chains,
            };
            if (deferred) _add.Add(c); else _charms.Add(c);
        }

        public override void Dispose()
        {
            foreach (var c in _charms) SintongFx.Release(c.r);
            foreach (var c in _add) SintongFx.Release(c.r);
        }
    }

    // ───────────────────────── 박규혁 ─────────────────────────

    /// <summary>박규혁 철기 돌격: 움직이는 방향(서 있으면 바라보는 방향)으로 짧게 돌진, 길 위 원귀를 꿰뚫고 밀어냄. 각성: 왕복.</summary>
    public class IronChargeAbility : SintongAbility
    {
        readonly HashSet<Hittable> _hit = new HashSet<Hittable>();
        readonly List<Hittable> _touch = new List<Hittable>();
        Vector2 _start;
        int _leg; // 0 = 쉼, 1 = 가는 중, 2 = 돌아오는 중
        bool _started;

        public override void Tick(float dt)
        {
            if (_leg > 0)
            {
                if (!_started) { _started = P.IsDashing; if (!_started) { _leg = 0; return; } }
                Sweep.Touch(PlayerPos, data.hitRadius, _hit, _touch, false);
                foreach (var h in _touch)
                {
                    Hit(h, L.damage, PlayerPos);
                    if (L.push > 0f && h is Enemy e) e.Knockback(PlayerPos, L.push);
                }
                if (P.IsDashing) return;
                if (_leg == 1 && Awakened && L.subCount > 0)
                {
                    _leg = 2;
                    _hit.Clear();
                    _started = false;
                    P.Dash(_start, data.speed);
                    P.GrantInvulnerable(L.duration);
                    return;
                }
                _leg = 0;
                return;
            }
            timer -= dt;
            if (timer > 0f) return;
            float dist = L.radius;
            if (P.IsSuppressed || P.IsDashing || !AnyWithin(PlayerPos, dist + 1f)) { timer = 0.2f; return; }
            timer = Cd(L.cooldown);
            Vector2 dir = P.MoveInput.sqrMagnitude > 0.0001f ? P.MoveInput.normalized
                : P.HasFacingTarget ? FacingDir() : P.LastMoveDir;
            _start = PlayerPos;
            _hit.Clear();
            _leg = 1;
            _started = false;
            P.Dash(_start + dir * dist, data.speed);
            P.GrantInvulnerable(L.duration);
        }
    }

    /// <summary>박규혁 땅 찍기: 둘레 원형 충격파 + 기절. 각성: 갈라진 땅 장판.</summary>
    public class GroundSlamAbility : SintongAbility
    {
        class Field { public SpriteRenderer r; public Vector2 pos; public float left, tick, radius; }
        readonly List<Field> _fields = new List<Field>();
        readonly List<Hittable> _struck = new List<Hittable>();

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                float radius = L.radius * Area;
                if (!AnyWithin(PlayerPos, radius)) timer = 0.2f;
                else
                {
                    timer = Cd(L.cooldown);
                    Vector2 c = PlayerPos;
                    _struck.Clear();
                    HitCircle(c, radius, L.damage, _struck);
                    foreach (var h in _struck) if (!h.IsDying) h.Stun(L.control);
                    if (data.sprite != null)
                        SintongFx.Pulse(data.sprite, c, radius * 2f / SintongFx.SpriteWidth(data.sprite), 0.3f, 19);
                    CameraFollow.Shake(0.05f, 0.1f);
                    if (Awakened && data.sprite2 != null)
                    {
                        var fr = SintongFx.Get(data.sprite2, -40, radius * 2f / SintongFx.SpriteWidth(data.sprite2));
                        fr.transform.position = c;
                        _fields.Add(new Field { r = fr, pos = c, left = L.duration * Dur, tick = L.interval, radius = radius });
                    }
                }
            }
            for (int i = _fields.Count - 1; i >= 0; i--)
            {
                var f = _fields[i];
                f.left -= dt;
                f.tick -= dt;
                if (f.tick <= 0f) { f.tick = L.interval; HitCircle(f.pos, f.radius, L.bonusDamage); }
                if (f.left <= 0f) { SintongFx.Release(f.r); _fields.RemoveAt(i); }
            }
        }

        public override void Dispose()
        {
            foreach (var f in _fields) SintongFx.Release(f.r);
        }
    }

    // ───────────────────────── 이아라 ─────────────────────────

    /// <summary>이아라 신칼 튕기기: 신칼이 원귀에서 다음 원귀로 튕긴다. 각성: 튕길 때마다 피해가 쌓임.</summary>
    public class KnifeBounceAbility : SintongAbility
    {
        class Knife { public SpriteRenderer r; public Vector2 pos; public Hittable target; public int bouncesLeft; public float ratio; public HashSet<Hittable> hit = new HashSet<Hittable>(); }
        readonly List<Knife> _knives = new List<Knife>();
        readonly List<Hittable> _targets = new List<Hittable>();
        readonly List<Hittable> _near = new List<Hittable>();

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                RandomTargets(PlayerPos, data.range, Count(L.count), _targets);
                if (_targets.Count == 0) timer = 0.2f;
                else
                {
                    timer = Cd(L.cooldown);
                    int n = Count(L.count);
                    for (int i = 0; i < n; i++)
                        _knives.Add(new Knife
                        {
                            r = SintongFx.Get(data.sprite, 18, data.spriteScale), pos = PlayerPos,
                            target = _targets[i % _targets.Count], bouncesLeft = L.subCount, ratio = L.damage,
                        });
                }
            }
            for (int i = _knives.Count - 1; i >= 0; i--)
            {
                var k = _knives[i];
                if (k.target == null || !k.target.isActiveAndEnabled || !k.target.CanBeHit || k.target.HiddenFromRanged)
                {
                    k.target = NextTarget(k);
                    if (k.target == null) { SintongFx.Release(k.r); _knives.RemoveAt(i); continue; }
                }
                Vector2 to = (Vector2)k.target.transform.position - k.pos;
                float step = data.speed * dt;
                if (to.magnitude > step + k.target.Radius * 0.5f)
                {
                    k.pos += to.normalized * step;
                    k.r.transform.position = k.pos;
                    Face(k.r, to);
                    continue;
                }
                k.pos = k.target.transform.position;
                k.hit.Add(k.target);
                Hit(k.target, k.ratio, k.pos);
                if (k.bouncesLeft-- <= 0) { SintongFx.Release(k.r); _knives.RemoveAt(i); continue; }
                if (Awakened) k.ratio += L.bonusDamage;
                k.target = NextTarget(k);
                if (k.target == null) { SintongFx.Release(k.r); _knives.RemoveAt(i); }
            }
        }

        Hittable NextTarget(Knife k)
        {
            Nearest(k.pos, data.spread, 8, _near);
            foreach (var h in _near) if (!k.hit.Contains(h)) return h;
            return null;
        }

        public override void Dispose()
        {
            foreach (var k in _knives) SintongFx.Release(k.r);
        }
    }

    /// <summary>이아라 신칼 꽂기: 둘레 땅에 신칼을 꽂았다가 한꺼번에 나에게 돌아오며 벤다. 각성: 돌아온 뒤 다시 바깥으로.</summary>
    public class KnifePlantAbility : SintongAbility
    {
        class Knife { public SpriteRenderer r; public Vector2 pos, spot; public bool planted; public HashSet<Hittable> hit = new HashSet<Hittable>(); }
        readonly List<Knife> _knives = new List<Knife>();
        readonly List<Hittable> _touch = new List<Hittable>();
        enum Stage { Idle, Out, Wait, Back, OutAgain }
        Stage _stage;
        float _wait;
        float _outRadius;

        public override void Tick(float dt)
        {
            if (_stage == Stage.Idle)
            {
                timer -= dt;
                if (timer > 0f) return;
                _outRadius = L.radius * Area;
                if (!AnyWithin(PlayerPos, _outRadius + 1f)) { timer = 0.2f; return; }
                timer = Cd(L.cooldown);
                int n = Count(L.count);
                float a0 = Random.value * 360f;
                for (int i = 0; i < n; i++)
                {
                    Vector2 d = Quaternion.Euler(0f, 0f, a0 + i * 360f / n) * Vector2.right;
                    _knives.Add(new Knife { r = SintongFx.Get(data.sprite, 18, data.spriteScale), pos = PlayerPos, spot = PlayerPos + d * _outRadius });
                }
                _stage = Stage.Out;
            }
            float step = data.speed * dt;
            bool allDone = true;
            foreach (var k in _knives)
            {
                Vector2 goal = _stage == Stage.Back ? PlayerPos : k.spot;
                if (_stage == Stage.Wait) continue;
                Vector2 to = goal - k.pos;
                if (to.magnitude > step)
                {
                    allDone = false;
                    k.pos += to.normalized * step;
                    Face(k.r, _stage == Stage.Back ? -to : to);
                }
                else
                {
                    k.pos = goal;
                    if (_stage == Stage.Out && !k.planted) { k.planted = true; HitCircle(k.spot, data.hitRadius * Area, L.damage); }
                }
                k.r.transform.position = k.pos;
                if (_stage != Stage.Out)
                {
                    Sweep.Touch(k.pos, data.hitRadius, k.hit, _touch, false);
                    foreach (var h in _touch) Hit(h, L.bonusDamage, k.pos);
                }
            }
            switch (_stage)
            {
                case Stage.Out:
                    if (allDone) { _stage = Stage.Wait; _wait = L.duration; }
                    break;
                case Stage.Wait:
                    _wait -= dt;
                    if (_wait <= 0f) { _stage = Stage.Back; foreach (var k in _knives) k.hit.Clear(); }
                    break;
                case Stage.Back:
                    if (!allDone) break;
                    if (Awakened && L.subCount > 0)
                    {
                        _stage = Stage.OutAgain;
                        foreach (var k in _knives)
                        {
                            k.hit.Clear();
                            k.spot = PlayerPos + (k.spot - PlayerPos).normalized * _outRadius;
                        }
                    }
                    else Clear();
                    break;
                case Stage.OutAgain:
                    if (allDone) Clear();
                    break;
            }
        }

        void Clear()
        {
            foreach (var k in _knives) SintongFx.Release(k.r);
            _knives.Clear();
            _stage = Stage.Idle;
        }

        public override void Dispose() { Clear(); }
    }

    // ───────────────────────── 최환조 ─────────────────────────

    /// <summary>최환조 효시: 꿰뚫는 화살, 지나는 길 둘레 원귀를 묶는다. 각성: 떨어진 자리에 소리가 퍼져 피해 + 기절.</summary>
    public class WhistleArrowAbility : SintongAbility
    {
        class Arrow { public SpriteRenderer r; public Vector2 pos, dir; public float left; public HashSet<Hittable> hit = new HashSet<Hittable>(); public HashSet<Hittable> rooted = new HashSet<Hittable>(); }
        readonly List<Arrow> _arrows = new List<Arrow>();
        readonly List<Hittable> _touch = new List<Hittable>();
        readonly List<Hittable> _struck = new List<Hittable>();

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                var t = Hittable.FindNearest(PlayerPos, data.range, true);
                if (t == null) timer = 0.2f;
                else
                {
                    timer = Cd(L.cooldown);
                    Vector2 dir = ((Vector2)t.transform.position - PlayerPos).normalized;
                    int n = Count(L.count);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 d = Quaternion.Euler(0f, 0f, (i - (n - 1) * 0.5f) * data.spread) * dir;
                        var r = SintongFx.Get(data.sprite, 18, data.spriteScale);
                        _arrows.Add(new Arrow { r = r, pos = PlayerPos, dir = d, left = data.range });
                    }
                }
            }
            for (int i = _arrows.Count - 1; i >= 0; i--)
            {
                var a = _arrows[i];
                float step = data.speed * dt;
                a.pos += a.dir * step;
                a.left -= step;
                a.r.transform.position = a.pos;
                Face(a.r, a.dir);
                Sweep.Touch(a.pos, data.hitRadius, a.hit, _touch, true);
                foreach (var h in _touch) Hit(h, L.damage, a.pos);
                Sweep.Touch(a.pos, L.radius, a.rooted, _touch, false);
                foreach (var h in _touch) h.Root(L.control);
                if (a.left > 0f) continue;
                if (Awakened && L.bonusRadius > 0f)
                {
                    float br = L.bonusRadius * Area;
                    _struck.Clear();
                    HitCircle(a.pos, br, L.bonusDamage, _struck);
                    foreach (var h in _struck) if (!h.IsDying) h.Stun(L.duration);
                    if (data.sprite2 != null)
                        SintongFx.Pulse(data.sprite2, a.pos, br * 2f / SintongFx.SpriteWidth(data.sprite2), 0.3f, 19);
                }
                SintongFx.Release(a.r);
                _arrows.RemoveAt(i);
            }
        }

        public override void Dispose()
        {
            foreach (var a in _arrows) SintongFx.Release(a.r);
        }
    }

    /// <summary>최환조 화살비: 원귀 무리 위로 화살이 쏟아진다. 각성: 꽂힌 자리 가시 장판.</summary>
    public class ArrowRainAbility : SintongAbility
    {
        class Drop { public SpriteRenderer r; public Vector2 at; public float delay, t; }
        class Field { public SpriteRenderer r; public Vector2 pos; public float left, tick, radius; }
        readonly List<Drop> _drops = new List<Drop>();
        readonly List<Field> _fields = new List<Field>();
        readonly List<Hittable> _buf = new List<Hittable>();
        const float FallTime = 0.18f, FallHeight = 2.5f, Spread = 0.6f;

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                float radius = L.radius * Area;
                var center = Densest(PlayerPos, data.range, radius, _buf);
                if (center == null) timer = 0.2f;
                else
                {
                    timer = Cd(L.cooldown);
                    Vector2 c = center.transform.position;
                    int n = Mathf.Max(1, L.count);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 at = c + Random.insideUnitCircle * radius;
                        var r = SintongFx.Get(data.sprite, 22, data.spriteScale);
                        r.transform.rotation = Quaternion.Euler(0f, 0f, 90f); // 왼쪽을 향한 화살 → 아래로
                        r.transform.position = at + Vector2.up * FallHeight;
                        r.enabled = false;
                        _drops.Add(new Drop { r = r, at = at, delay = Random.value * Spread });
                    }
                    if (Awakened && data.sprite2 != null)
                    {
                        var fr = SintongFx.Get(data.sprite2, -40, radius * 2f / SintongFx.SpriteWidth(data.sprite2));
                        fr.transform.position = c;
                        _fields.Add(new Field { r = fr, pos = c, left = L.duration * Dur + Spread, tick = Spread + L.interval, radius = radius });
                    }
                }
            }
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                var d = _drops[i];
                if (d.delay > 0f) { d.delay -= dt; continue; }
                d.r.enabled = true;
                d.t += dt;
                float k = Mathf.Clamp01(d.t / FallTime);
                d.r.transform.position = d.at + Vector2.up * (FallHeight * (1f - k));
                if (k < 1f) continue;
                HitCircle(d.at, data.hitRadius * Area, L.damage);
                SintongFx.Release(d.r);
                _drops.RemoveAt(i);
            }
            for (int i = _fields.Count - 1; i >= 0; i--)
            {
                var f = _fields[i];
                f.left -= dt;
                f.tick -= dt;
                if (f.tick <= 0f) { f.tick = L.interval; HitCircle(f.pos, f.radius, L.bonusDamage); }
                if (f.left <= 0f) { SintongFx.Release(f.r); _fields.RemoveAt(i); }
            }
        }

        public override void Dispose()
        {
            foreach (var d in _drops) SintongFx.Release(d.r);
            foreach (var f in _fields) SintongFx.Release(f.r);
        }
    }

    // ───────────────────────── 신지현 ─────────────────────────

    /// <summary>신지현 만월 베기: 둥근 칼빛이 둘레에서 바깥으로 퍼진다. 각성: 퍼진 뒤 오므라들며 한 번 더.</summary>
    public class FullMoonAbility : SintongAbility
    {
        readonly HashSet<Hittable> _hit = new HashSet<Hittable>();
        SpriteRenderer _ring;
        Vector2 _center;
        float _r, _max;
        int _stage; // 0 쉼, 1 퍼짐, 2 오므라듦

        public override void Tick(float dt)
        {
            if (_stage == 0)
            {
                timer -= dt;
                if (timer > 0f) return;
                _max = L.radius * Area;
                if (!AnyWithin(PlayerPos, _max)) { timer = 0.2f; return; }
                timer = Cd(L.cooldown);
                _center = PlayerPos;
                _r = 0.2f;
                _stage = 1;
                _hit.Clear();
                if (_ring == null) _ring = SintongFx.Get(data.sprite, 19, 1f);
            }
            _center = PlayerPos; // 칼빛은 나를 따라다닌다
            float step = data.speed * dt;
            _r = _stage == 1 ? Mathf.Min(_max, _r + step) : Mathf.Max(0f, _r - step);
            _ring.transform.position = _center;
            _ring.transform.localScale = Vector3.one * (Mathf.Max(0.05f, _r) * 2f / SintongFx.SpriteWidth(data.sprite));
            // 고리가 지나간 원귀 (고리 두께 = hitRadius)
            var all = Hittable.All;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (i >= all.Count) continue;
                var h = all[i];
                if (h == null || !h.CanBeHit || _hit.Contains(h)) continue;
                float d = ((Vector2)h.transform.position - _center).magnitude;
                bool passed = _stage == 1 ? d <= _r + h.Radius : d >= _r - h.Radius - data.hitRadius && d <= _max + h.Radius;
                if (!passed) continue;
                _hit.Add(h);
                Hit(h, L.damage, _center);
            }
            if (_stage == 1 && _r >= _max)
            {
                if (Awakened && L.subCount > 0) { _stage = 2; _hit.Clear(); }
                else End();
            }
            else if (_stage == 2 && _r <= 0f) End();
        }

        void End()
        {
            _stage = 0;
            if (_ring != null) { SintongFx.Release(_ring); _ring = null; }
        }

        public override void Dispose() { End(); }
    }

    /// <summary>신지현 휘몰이: 칼 자국이 둘레를 따로 움직이며 벤다. 각성: 가까운 원귀를 쫓아다님.</summary>
    public class WhirlAbility : SintongAbility
    {
        class Mark { public SpriteRenderer r; public Vector2 pos; public float angle, tick; }
        readonly List<Mark> _marks = new List<Mark>();
        float _left;

        public override void Tick(float dt)
        {
            if (_marks.Count == 0)
            {
                timer -= dt;
                if (timer > 0f) return;
                if (!AnyWithin(PlayerPos, data.range)) { timer = 0.2f; return; }
                timer = Cd(L.cooldown);
                _left = L.duration * Dur;
                int n = Mathf.Max(1, L.count);
                for (int i = 0; i < n; i++)
                {
                    float a = i * 360f / n;
                    _marks.Add(new Mark { r = SintongFx.Get(data.sprite, 19, data.spriteScale * Area), angle = a, pos = PlayerPos, tick = 0.1f * i });
                }
            }
            _left -= dt;
            float radius = L.radius * Area;
            foreach (var m in _marks)
            {
                Vector2 goal;
                Hittable chase = Awakened ? Hittable.FindNearest(m.pos, data.range) : null;
                if (chase != null) goal = chase.transform.position;
                else
                {
                    m.angle += 120f * dt;
                    goal = PlayerPos + (Vector2)(Quaternion.Euler(0f, 0f, m.angle) * Vector2.right) * data.spread;
                }
                m.pos = Vector2.MoveTowards(m.pos, goal, data.speed * dt);
                m.r.transform.position = m.pos;
                m.r.transform.Rotate(0f, 0f, 600f * dt);
                m.tick -= dt;
                if (m.tick <= 0f) { m.tick = L.interval; HitCircle(m.pos, radius, L.damage); }
            }
            if (_left <= 0f)
            {
                foreach (var m in _marks) SintongFx.Release(m.r);
                _marks.Clear();
            }
        }

        public override void Dispose()
        {
            foreach (var m in _marks) SintongFx.Release(m.r);
            _marks.Clear();
        }
    }

    // ───────────────────────── 임훈 ─────────────────────────

    /// <summary>
    /// 임훈 적장 사냥: 가장 센 원귀(보스 > 중형 > 체력 많은 일반)에게 달려들어 찌르고 돌아온다. 이동 중 무적.
    /// 보스에게는 피해 배율(bossDamageMultiplier)만큼. 각성: 찌른 자리 충격.
    /// </summary>
    public class HuntGeneralAbility : SintongAbility
    {
        Hittable _target;
        Vector2 _home;
        int _leg; // 0 쉼, 1 가는 중, 2 돌아오는 중
        bool _started;

        public override void Tick(float dt)
        {
            if (_leg > 0)
            {
                P.GrantInvulnerable(0.1f);
                if (!_started) { _started = P.IsDashing; if (!_started) { _leg = 0; return; } }
                if (P.IsDashing) return;
                if (_leg == 1)
                {
                    Vector2 at = _target != null && _target.isActiveAndEnabled ? (Vector2)_target.transform.position : PlayerPos;
                    if (_target != null && _target.CanBeHit) Hit(_target, L.damage, PlayerPos);
                    if (data.burstSprite != null) Burst(at, 0.6f);
                    if (Awakened && L.bonusRadius > 0f)
                    {
                        float br = L.bonusRadius * Area;
                        HitCircle(at, br, L.bonusDamage);
                        if (data.sprite2 != null)
                            SintongFx.Pulse(data.sprite2, at, br * 2f / SintongFx.SpriteWidth(data.sprite2), 0.3f, 19);
                        CameraFollow.Shake(0.04f, 0.08f);
                    }
                    _leg = 2;
                    _started = false;
                    P.Dash(_home, data.speed);
                    return;
                }
                _leg = 0;
                return;
            }
            timer -= dt;
            if (timer > 0f) return;
            if (P.IsSuppressed || P.IsDashing) { timer = 0.2f; return; }
            _target = Strongest(PlayerPos, L.radius);
            if (_target == null) { timer = 0.2f; return; }
            timer = Cd(L.cooldown);
            _home = PlayerPos;
            Vector2 to = (Vector2)_target.transform.position - PlayerPos;
            float stop = Mathf.Max(0f, to.magnitude - (_target.Radius + 0.3f));
            _leg = 1;
            _started = false;
            P.Dash(PlayerPos + to.normalized * stop, data.speed);
            P.GrantInvulnerable(0.1f);
        }

        static Hittable Strongest(Vector2 c, float range)
        {
            Hittable best = null;
            int bestPri = int.MinValue;
            float bestHp = -1f;
            var all = Hittable.All;
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i];
                if (h == null || !h.CanBeHit) continue;
                float r = range + h.Radius;
                if (((Vector2)h.transform.position - c).sqrMagnitude > r * r) continue;
                int pri = h.TargetPriority;
                float hp = h.CurrentHealth;
                if (pri > bestPri || (pri == bestPri && hp > bestHp)) { best = h; bestPri = pri; bestHp = hp; }
            }
            return best;
        }
    }

    /// <summary>임훈 창 휘두르기: 앞쪽 부채꼴을 쓸고 밀어낸다. 각성: 앞뒤 양쪽으로.</summary>
    public class SpearSweepAbility : SintongAbility
    {
        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer > 0f) return;
            float radius = L.radius * Area;
            var t = Hittable.FindNearest(PlayerPos, radius);
            if (t == null) { timer = 0.2f; return; }
            timer = Cd(L.cooldown);
            Vector2 dir = ((Vector2)t.transform.position - PlayerPos).normalized;
            int sides = Awakened ? Mathf.Max(1, L.subCount) : 1;
            for (int s = 0; s < sides; s++)
            {
                Vector2 d = s == 0 ? dir : -dir;
                SweepCone(PlayerPos, d, radius);
            }
        }

        static readonly List<Hittable> Tmp = new List<Hittable>();

        void SweepCone(Vector2 c, Vector2 dir, float radius)
        {
            if (data.sprite != null)
            {
                var r = SintongFx.Get(data.sprite, 19, radius * 2f / SintongFx.SpriteWidth(data.sprite));
                r.transform.position = c;
                Face(r, dir);
                SintongFxRunner.Instance.Fade(r, 0.22f, r.transform.localScale.x);
            }
            float half = data.spread * 0.5f;
            Tmp.Clear();
            var all = Hittable.All;
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i];
                if (h == null || !h.CanBeHit) continue;
                Vector2 to = (Vector2)h.transform.position - c;
                float rr = radius + h.Radius;
                if (to.sqrMagnitude > rr * rr) continue;
                if (to.sqrMagnitude > 0.01f && Vector2.Angle(dir, to) > half) continue;
                Tmp.Add(h);
            }
            foreach (var h in Tmp)
            {
                Hit(h, L.damage, c);
                if (L.push > 0f && h is Enemy e) e.Knockback(c, L.push);
            }
        }
    }

    // ───────────────────────── 심여레 ─────────────────────────

    /// <summary>심여레 꽃잎 춤: 꽃잎이 나선으로 흩날리며 꿰뚫어 벤다. 각성: 닿으면 터져 작은 꽃잎 3장.</summary>
    public class PetalDanceAbility : SintongAbility
    {
        class Petal { public SpriteRenderer r; public Vector2 origin, pos; public float angle, dist; public bool small; public Vector2 dir; public HashSet<Hittable> hit = new HashSet<Hittable>(); }
        readonly List<Petal> _petals = new List<Petal>();
        readonly List<Petal> _add = new List<Petal>();
        readonly List<Hittable> _touch = new List<Hittable>();
        const float SpinDegrees = 140f, SmallRange = 2f, MaxSmall = 60;

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f)
            {
                if (!AnyWithin(PlayerPos, data.range)) timer = 0.2f;
                else
                {
                    timer = Cd(L.cooldown);
                    int n = Count(L.count);
                    float a0 = Random.value * 360f;
                    for (int i = 0; i < n; i++)
                        _petals.Add(new Petal { r = SintongFx.Get(data.sprite, 18, data.spriteScale), origin = PlayerPos, pos = PlayerPos, angle = a0 + i * 360f / n });
                }
            }
            int smallCount = 0;
            foreach (var p in _petals) if (p.small) smallCount++;
            for (int i = _petals.Count - 1; i >= 0; i--)
            {
                var p = _petals[i];
                float step = data.speed * dt;
                p.dist += step;
                if (p.small) p.pos += p.dir * step;
                else
                {
                    p.angle += SpinDegrees * dt;
                    p.pos = p.origin + (Vector2)(Quaternion.Euler(0f, 0f, p.angle) * Vector2.right) * p.dist;
                }
                p.r.transform.position = p.pos;
                p.r.transform.Rotate(0f, 0f, 360f * dt);
                Sweep.Touch(p.pos, data.hitRadius, p.hit, _touch, true);
                foreach (var h in _touch)
                {
                    Hit(h, p.small ? L.bonusDamage : L.damage, p.pos);
                    if (p.small) { p.dist = float.MaxValue; break; }
                    if (Awakened && L.subCount > 0 && smallCount < MaxSmall)
                    {
                        float a0 = Random.value * 360f;
                        for (int s = 0; s < L.subCount; s++)
                        {
                            Vector2 d = Quaternion.Euler(0f, 0f, a0 + s * 360f / L.subCount) * Vector2.right;
                            var sp = new Petal { r = SintongFx.Get(data.sprite, 18, data.spriteScale * 0.6f), pos = p.pos, dir = d, small = true };
                            sp.hit.Add(h);
                            _add.Add(sp);
                            smallCount++;
                        }
                    }
                }
                if (p.dist >= (p.small ? SmallRange : data.range))
                {
                    SintongFx.Release(p.r);
                    _petals.RemoveAt(i);
                }
            }
            if (_add.Count > 0) { _petals.AddRange(_add); _add.Clear(); }
        }

        public override void Dispose()
        {
            foreach (var p in _petals) SintongFx.Release(p.r);
            foreach (var p in _add) SintongFx.Release(p.r);
        }
    }

    /// <summary>심여레 바람벽: 둥근 바람이 퍼지며 밀어낸다 (위기 탈출용). 각성: 밀려난 원귀 기절.</summary>
    public class WindWallAbility : SintongAbility
    {
        readonly List<Hittable> _struck = new List<Hittable>();

        public override void Tick(float dt)
        {
            timer -= dt;
            if (timer > 0f) return;
            float radius = L.radius * Area;
            if (!AnyWithin(PlayerPos, radius)) { timer = 0.2f; return; }
            timer = Cd(L.cooldown);
            Vector2 c = PlayerPos;
            _struck.Clear();
            HitCircle(c, radius, L.damage, _struck);
            foreach (var h in _struck)
            {
                if (h.IsDying) continue;
                if (h is Enemy e) e.Knockback(c, L.push);
                if (Awakened && L.control > 0f) h.Stun(L.control);
            }
            if (data.sprite != null)
                SintongFx.Pulse(data.sprite, c, radius * 2f / SintongFx.SpriteWidth(data.sprite), 0.35f, 19);
        }
    }
}
