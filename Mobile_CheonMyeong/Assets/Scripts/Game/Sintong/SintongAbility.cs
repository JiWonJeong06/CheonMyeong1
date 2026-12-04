using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 공격 신통력 하나의 동작 (PlayerSintong이 매 프레임 Tick). 그림은 코드로 만드는 SpriteRenderer(SintongFx)로 그린다.
    /// 피해는 PlayerAttack.ApplyHit(공격력 × 비율, 기본 공격 아님)으로 주므로 치명타·고유 패시브가 함께 적용된다.
    /// </summary>
    public abstract class SintongAbility
    {
        protected PlayerSintong owner;
        protected SintongData data;
        protected int level = 1;
        protected float timer;

        protected SintongLevel L => data.Level(level);
        protected bool Awakened => level >= 6 && data.levels.Length >= 6;
        protected Player P => owner.Player;
        protected Vector2 PlayerPos => P != null ? (Vector2)P.transform.position : Vector2.zero;
        protected float Area => owner.AreaMultiplier;
        protected float Dur => owner.DurationMultiplier;
        protected float Cd(float baseSeconds) => Mathf.Max(0.05f, baseSeconds * owner.CooldownMultiplier);
        protected int Count(int baseCount) => Mathf.Max(1, baseCount + (data.usesProjectileCount ? owner.ExtraProjectiles : 0));

        public static SintongAbility Create(PlayerSintong owner, SintongData data)
        {
            SintongAbility a;
            switch (data.behavior)
            {
                case SintongBehavior.FireCharm: a = new FireCharmAbility(); break;
                case SintongBehavior.Bells: a = new BellsAbility(); break;
                case SintongBehavior.Bird: a = new BirdAbility(); break;
                case SintongBehavior.Millstone: a = new MillstoneAbility(); break;
                case SintongBehavior.Fan: a = new FanAbility(); break;
                case SintongBehavior.Lightning: a = new LightningAbility(); break;
                case SintongBehavior.Rope: a = new RopeAbility(); break;
                case SintongBehavior.Jegi: a = new JegiAbility(); break;
                case SintongBehavior.Rocket: a = new RocketAbility(); break;
                case SintongBehavior.SwordDance: a = new SwordDanceAbility(); break;
                case SintongBehavior.SevenSwords: a = new SevenSwordsAbility(); break;
                case SintongBehavior.BindCharm: a = new BindCharmAbility(); break;
                case SintongBehavior.WardCharm: a = new WardCharmAbility(); break;
                case SintongBehavior.IronCharge: a = new IronChargeAbility(); break;
                case SintongBehavior.GroundSlam: a = new GroundSlamAbility(); break;
                case SintongBehavior.KnifeBounce: a = new KnifeBounceAbility(); break;
                case SintongBehavior.KnifePlant: a = new KnifePlantAbility(); break;
                case SintongBehavior.WhistleArrow: a = new WhistleArrowAbility(); break;
                case SintongBehavior.ArrowRain: a = new ArrowRainAbility(); break;
                case SintongBehavior.FullMoon: a = new FullMoonAbility(); break;
                case SintongBehavior.Whirl: a = new WhirlAbility(); break;
                case SintongBehavior.HuntGeneral: a = new HuntGeneralAbility(); break;
                case SintongBehavior.SpearSweep: a = new SpearSweepAbility(); break;
                case SintongBehavior.PetalDance: a = new PetalDanceAbility(); break;
                case SintongBehavior.WindWall: a = new WindWallAbility(); break;
                default: return null;
            }
            a.owner = owner;
            a.data = data;
            a.timer = 0.5f; // 처음 얻으면 곧 한 번
            return a;
        }

        public virtual void SetLevel(int newLevel) { level = newLevel; }
        public abstract void Tick(float dt);
        public virtual void Dispose() { }

        // ───── 공통 도우미 ─────

        protected void Hit(Hittable h, float ratio, Vector2 from)
        {
            if (h == null || !h.CanBeHit || P == null) return;
            if (h.TargetPriority >= 2) ratio *= data.bossDamageMultiplier;
            PlayerAttack.ApplyHit(P, h, from, ratio, false);
        }

        static readonly List<Hittable> Tmp = new List<Hittable>();

        /// <summary>원 안 모두에게 피해</summary>
        protected void HitCircle(Vector2 c, float radius, float ratio, List<Hittable> collect = null)
        {
            Tmp.Clear();
            var all = Hittable.All;
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i];
                if (h == null || !h.CanBeHit) continue;
                float r = radius + h.Radius;
                if (((Vector2)h.transform.position - c).sqrMagnitude <= r * r) Tmp.Add(h);
            }
            foreach (var h in Tmp)
            {
                Hit(h, ratio, c);
                collect?.Add(h);
            }
        }

        /// <summary>center에서 range 안의 맞을 수 있는 것 (원거리 기준: 잠긴 물귀신 제외)</summary>
        protected static void InRange(Vector2 center, float range, List<Hittable> result)
        {
            result.Clear();
            var all = Hittable.All;
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i];
                if (h == null || !h.CanBeHit || h.HiddenFromRanged) continue;
                float r = range + h.Radius;
                if (((Vector2)h.transform.position - center).sqrMagnitude <= r * r) result.Add(h);
            }
        }

        /// <summary>range 안에서 서로 다른 대상 n개 (가까운 순). 모자라면 있는 만큼.</summary>
        protected static void Nearest(Vector2 center, float range, int n, List<Hittable> result)
        {
            InRange(center, range, result);
            result.Sort((a, b) => ((Vector2)a.transform.position - center).sqrMagnitude
                .CompareTo(((Vector2)b.transform.position - center).sqrMagnitude));
            if (result.Count > n) result.RemoveRange(n, result.Count - n);
        }

        /// <summary>range 안에서 서로 다른 대상 n개 (무작위). 모자라면 있는 만큼.</summary>
        protected static void RandomTargets(Vector2 center, float range, int n, List<Hittable> result)
        {
            InRange(center, range, result);
            for (int i = 0; i < result.Count; i++)
            {
                int k = Random.Range(i, result.Count);
                (result[i], result[k]) = (result[k], result[i]);
            }
            if (result.Count > n) result.RemoveRange(n, result.Count - n);
        }

        /// <summary>range 안에서 둘레 radius에 원귀가 가장 많이 모인 원귀 (무리 가운데). 없으면 null.</summary>
        protected static Hittable Densest(Vector2 center, float range, float radius, List<Hittable> buffer)
        {
            InRange(center, range, buffer);
            Hittable best = null;
            int bestN = -1;
            float r2 = radius * radius;
            for (int i = 0; i < buffer.Count; i++)
            {
                Vector2 p = buffer[i].transform.position;
                int n = 0;
                for (int k = 0; k < buffer.Count; k++)
                    if (((Vector2)buffer[k].transform.position - p).sqrMagnitude <= r2) n++;
                if (n > bestN) { bestN = n; best = buffer[i]; }
            }
            return best;
        }

        /// <summary>center 둘레 radius 안에 맞을 수 있는 것이 있는지</summary>
        protected static bool AnyWithin(Vector2 center, float radius)
        {
            var all = Hittable.All;
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i];
                if (h == null || !h.CanBeHit) continue;
                float r = radius + h.Radius;
                if (((Vector2)h.transform.position - center).sqrMagnitude <= r * r) return true;
            }
            return false;
        }

        /// <summary>그림을 방향 dir로 돌림 (원본 그림은 왼쪽을 향함)</summary>
        protected static void Face(SpriteRenderer r, Vector2 dir)
        {
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            r.transform.rotation = Quaternion.Euler(0f, 0f, ang - 180f);
            r.flipY = dir.x > 0f;
        }

        protected static Vector2 RandomAround(Vector2 c, float min, float max) =>
            c + Random.insideUnitCircle.normalized * Random.Range(min, max);

        protected Vector2 FacingDir()
        {
            if (P != null && P.HasFacingTarget)
            {
                Vector2 d = P.FacingTarget - PlayerPos;
                if (d.sqrMagnitude > 0.0001f) return d.normalized;
            }
            return Vector2.left;
        }

        /// <summary>터지는 그림 (지름 = radius × 2)</summary>
        protected void Burst(Vector2 at, float radius)
        {
            if (data.burstSprite == null) return;
            SintongFx.Pulse(data.burstSprite, at, radius * 2f / SintongFx.SpriteWidth(data.burstSprite), 0.25f, 20);
        }
    }

    /// <summary>신통력 그림용 SpriteRenderer 풀 (코드로 만듦, 씬이 바뀌면 함께 사라짐)</summary>
    public static class SintongFx
    {
        static readonly Stack<SpriteRenderer> Pool = new Stack<SpriteRenderer>();
        static Material _unlit;

        public static float SpriteWidth(Sprite s) => s != null ? Mathf.Max(0.01f, s.bounds.size.x) : 1f;

        public static SpriteRenderer Get(Sprite sprite, int order, float scale = 1f)
        {
            SpriteRenderer r = null;
            while (Pool.Count > 0 && r == null) r = Pool.Pop();
            if (r == null)
            {
                var go = new GameObject("SintongFx");
                r = go.AddComponent<SpriteRenderer>();
                if (_unlit == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (sh != null) _unlit = new Material(sh);
                }
                if (_unlit != null) r.sharedMaterial = _unlit;
            }
            r.gameObject.SetActive(true);
            r.sprite = sprite;
            r.sortingOrder = order;
            r.color = Color.white;
            r.flipX = r.flipY = false;
            r.transform.rotation = Quaternion.identity;
            r.transform.localScale = Vector3.one * scale;
            return r;
        }

        public static void Release(SpriteRenderer r)
        {
            if (r == null) return;
            r.gameObject.SetActive(false);
            Pool.Push(r);
        }

        /// <summary>잠깐 보였다가 사라지는 그림 (폭발 · 벼락)</summary>
        public static void Pulse(Sprite sprite, Vector2 at, float scale, float seconds, int order)
        {
            var r = Get(sprite, order, scale);
            r.transform.position = at;
            var runner = SintongFxRunner.Instance;
            if (runner != null) runner.Fade(r, seconds, scale);
            else Release(r);
        }
    }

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

        struct Item { public SpriteRenderer r; public float t, total, scale; }
        readonly List<Item> _items = new List<Item>();

        public void Fade(SpriteRenderer r, float seconds, float scale)
        {
            _items.Add(new Item { r = r, t = 0f, total = Mathf.Max(0.01f, seconds), scale = scale });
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
                it.r.transform.localScale = Vector3.one * it.scale * (0.85f + 0.25f * k);
                _items[i] = it;
            }
        }
    }
}
