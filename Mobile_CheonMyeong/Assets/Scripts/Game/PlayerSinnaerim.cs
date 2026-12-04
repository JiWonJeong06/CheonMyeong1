using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 신내림 (성장 개편 4단계): 로비에서 연 칸의 효과를 판 안에 적용한다. Game 씬 Player 오브젝트에 붙는다.
    /// 공통 칸 값은 SinnaerimConfig, 캐릭터별 칸(기본 · 택1 · 각성)은 CharacterStats 「신내림」.
    /// 판 시작 때 정해지고 판 중에는 바뀌지 않는다.
    /// </summary>
    [RequireComponent(typeof(Player))]
    public class PlayerSinnaerim : MonoBehaviour
    {
        Player _player;
        SinnaerimConfig _cfg;
        readonly bool[] _open = new bool[SinnaerimRules.SlotCount];
        readonly List<SinnaerimEffect> _effects = new List<SinnaerimEffect>();
        SinnaerimEffect _awaken;
        float _awakenTimer, _shieldTimer;
        float _hasteUntil, _hasteBonus;
        float _frenzyUntil, _frenzyTick;
        int _eliteStacks;
        float _eliteLastHit;
        float _lastStandReady;
        bool _wasAboveHalf = true;
        // 이아라 각성 신칼
        readonly List<SpriteRenderer> _orbit = new List<SpriteRenderer>();
        float _orbitUntil, _orbitTick, _orbitAngle;
        static readonly List<Hittable> Tmp = new List<Hittable>();

        public float Shield { get; private set; }
        /// <summary>관문 칸이 열려 있음 (판 시작 때 전용 신통력 카드)</summary>
        public bool GateOpen => _open[7];
        public SinnaerimConfig Config => _cfg;

        public void Setup(Player player, SinnaerimConfig cfg)
        {
            _player = player;
            _cfg = cfg;
            string id = player.Character != null ? player.Character.characterId : null;
            var save = SaveData.Current;
            for (int i = 0; i < _open.Length; i++)
                _open[i] = id != null && save != null && save.IsNodeOpen(id, i);
            _effects.Clear();
            var s = player.Stats;
            if (s != null)
            {
                if (_open[0]) Add(s.sinBasic);
                if (_open[8]) Add(s.sinChoiceA);
                if (_open[9]) Add(s.sinChoiceB);
                if (_open[10] && s.sinAwaken != null && s.sinAwaken.kind != SinnaerimEffectKind.None) _awaken = s.sinAwaken;
            }
            _awakenTimer = cfg != null ? cfg.awakenFirstDelay : 30f;
            _shieldTimer = 0f;
        }

        void Add(SinnaerimEffect e)
        {
            if (e != null && e.kind != SinnaerimEffectKind.None) _effects.Add(e);
        }

        SinnaerimEffect Find(SinnaerimEffectKind k)
        {
            foreach (var e in _effects) if (e.kind == k) return e;
            return null;
        }

        float Sum(SinnaerimEffectKind k)
        {
            float v = 0f;
            foreach (var e in _effects) if (e.kind == k) v += e.amount;
            return v;
        }

        // ───── 스탯 ─────

        public float MaxHealthBonus => Sum(SinnaerimEffectKind.MaxHealth) + (_open[1] && _cfg != null ? _cfg.vanguardMaxHealth : 0f);
        public float DefenseBonus => _open[2] && _cfg != null ? _cfg.vanguardDefense : 0f;
        public float MoveSpeedBonus => Sum(SinnaerimEffectKind.MoveSpeed) + (_open[5] && _cfg != null ? _cfg.scoutMoveSpeed : 0f);
        public float AttackSpeedBonus => Sum(SinnaerimEffectKind.AttackSpeed) + (_open[6] && _cfg != null ? _cfg.scoutAttackSpeed : 0f)
                                         + (Time.time < _hasteUntil ? _hasteBonus : 0f)
                                         + (_awaken != null && Time.time < _frenzyUntil ? _awaken.amount : 0f);
        public float AttackPowerBonus => Sum(SinnaerimEffectKind.AttackPower);
        /// <summary>임훈 택1 B: 보스·중형을 때린 횟수만큼 공격력 배율</summary>
        public float AttackPowerStackMultiplier
        {
            get
            {
                var e = Find(SinnaerimEffectKind.EliteStack);
                if (e == null || _eliteStacks <= 0 || Time.time - _eliteLastHit > e.seconds) return 1f;
                return 1f + e.amount * _eliteStacks;
            }
        }
        public float CritChanceBonus => Sum(SinnaerimEffectKind.CritChance);
        public float CritDamageBonus => Sum(SinnaerimEffectKind.CritDamage);
        public float SoulGainBonus => Sum(SinnaerimEffectKind.SoulGain);
        public float AttackRangeFlat => Sum(SinnaerimEffectKind.AttackRangeFlat);
        public float AttackRangePercent => Sum(SinnaerimEffectKind.AttackRangePercent);

        // ───── 고유 패시브 보강 ─────

        public float PassiveThresholdBonus => Sum(SinnaerimEffectKind.PassiveThreshold);
        public float PassiveDamageBonus => Sum(SinnaerimEffectKind.PassiveDamage);
        public SinnaerimEffect KalbaramBoost => Find(SinnaerimEffectKind.KalbaramBoost);
        public SinnaerimEffect MarkExtend => Find(SinnaerimEffectKind.MarkExtend);
        public float PierceRamp => Sum(SinnaerimEffectKind.PierceRamp);
        public SinnaerimEffect BasicBounce => Find(SinnaerimEffectKind.BasicBounce);

        // ───── 일어난 일 ─────

        /// <summary>신통력 · 기본 공격으로 때린 뒤 (임훈 쌓기)</summary>
        public void OnHit(Hittable h)
        {
            if (h == null || h.TargetPriority <= 0) return;
            var e = Find(SinnaerimEffectKind.EliteStack);
            if (e == null) return;
            if (Time.time - _eliteLastHit > e.seconds) _eliteStacks = 0;
            _eliteStacks = Mathf.Min(Mathf.Max(1, e.count), _eliteStacks + 1);
            _eliteLastHit = Time.time;
        }

        /// <summary>내가 맞은 뒤 (독 제외)</summary>
        public void OnDamaged()
        {
            var e = Find(SinnaerimEffectKind.HitShockwave);
            if (e != null && Random.value < e.chance)
                Blast(e.radius, e.amount, e.sprite, e.spriteScale);
        }

        /// <summary>고유 패시브로 회복했을 때 (신지현)</summary>
        public void OnPassiveHeal()
        {
            var e = Find(SinnaerimEffectKind.HealHaste);
            if (e == null) return;
            _hasteBonus = e.amount;
            _hasteUntil = Time.time + e.seconds;
        }

        public void OnSoulCollected()
        {
            var e = Find(SinnaerimEffectKind.SoulPetalBurst);
            if (e != null && Random.value < e.chance)
                Blast(e.radius, e.amount, e.sprite, e.spriteScale);
        }

        /// <summary>원귀가 죽었을 때 (한주원: 낙인 걸린 원귀 폭발)</summary>
        public void OnEnemyKilled(Enemy enemy)
        {
            var e = MarkExtend;
            if (e == null || enemy == null || e.amount <= 0f) return;
            if (Time.time >= enemy.passiveMarkUntil) return;
            Vector2 at = enemy.transform.position;
            HitAround(at, e.radius, e.amount);
            Pulse(e.sprite, at, e.radius, e.spriteScale);
        }

        /// <summary>보호막이 먼저 피해를 받는다. 남은 피해를 돌려준다.</summary>
        public float AbsorbShield(float amount)
        {
            if (Shield <= 0f || amount <= 0f) return amount;
            float used = Mathf.Min(Shield, amount);
            Shield -= used;
            return amount - used;
        }

        // ───── 매 프레임 ─────

        void Update()
        {
            if (_player == null || _player.IsDead) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (_cfg != null)
            {
                if (_open[3] && _cfg.guardRegen > 0f) _player.Heal(_player.MaxHealth * _cfg.guardRegen * dt);
                if (_open[4])
                {
                    _shieldTimer -= dt;
                    if (_shieldTimer <= 0f)
                    {
                        _shieldTimer = _cfg.guardShieldInterval;
                        Shield = Mathf.Max(Shield, _player.MaxHealth * _cfg.guardShieldRatio);
                    }
                }
            }
            TickAwaken(dt);
        }

        void TickAwaken(float dt)
        {
            if (_awaken == null) return;
            if (_awaken.kind == SinnaerimEffectKind.AwakenLastStand)
            {
                bool above = _player.Health >= _player.MaxHealth * _awaken.amount2;
                if (_wasAboveHalf && !above && Time.time >= _lastStandReady)
                {
                    _lastStandReady = Time.time + _awaken.cooldown;
                    _player.GrantInvulnerable(_awaken.seconds);
                    Tmp.Clear();
                    Blast(_awaken.radius, _awaken.amount, _awaken.sprite, _awaken.spriteScale, Tmp);
                    foreach (var h in Tmp) if (h is Enemy en && !en.IsDying) en.Knockback(_player.transform.position, _awaken.range);
                    Announce();
                }
                _wasAboveHalf = above;
                return;
            }
            // 진행 중인 각성
            if (_awaken.kind == SinnaerimEffectKind.AwakenFrenzy && Time.time < _frenzyUntil)
            {
                _frenzyTick -= dt;
                if (_frenzyTick <= 0f)
                {
                    _frenzyTick = _awaken.interval;
                    Blast(_awaken.radius, _awaken.amount2, _awaken.sprite, _awaken.spriteScale);
                }
            }
            if (_orbit.Count > 0) TickOrbit(dt);

            _awakenTimer -= dt;
            if (_awakenTimer > 0f) return;
            _awakenTimer = _cfg != null ? _cfg.awakenInterval : 30f;
            Awaken();
        }

        void Awaken()
        {
            var e = _awaken;
            Vector2 c = _player.transform.position;
            switch (e.kind)
            {
                case SinnaerimEffectKind.AwakenSlash:
                    LineHit(c, Aim(c, e.range), e.range, e.radius, e.amount, e.slow, e.seconds, e.sprite, e.spriteScale);
                    break;
                case SinnaerimEffectKind.AwakenThrust:
                    LineHit(c, Aim(c, e.range), e.range, e.radius, e.amount, 0f, 0f, e.sprite, e.spriteScale);
                    break;
                case SinnaerimEffectKind.AwakenCharms:
                {
                    Tmp.Clear();
                    var all = Hittable.All;
                    for (int i = 0; i < all.Count; i++)
                    {
                        var h = all[i];
                        if (h == null || !h.CanBeHit) continue;
                        float r = e.range + h.Radius;
                        if (((Vector2)h.transform.position - c).sqrMagnitude <= r * r) Tmp.Add(h);
                    }
                    Tmp.Sort((a, b) => ((Vector2)a.transform.position - c).sqrMagnitude.CompareTo(((Vector2)b.transform.position - c).sqrMagnitude));
                    int n = Mathf.Min(Mathf.Max(1, e.count), Tmp.Count);
                    for (int i = 0; i < n; i++)
                    {
                        var h = Tmp[i];
                        if (_player.Passive != null) _player.Passive.ForceMark(h);
                        PlayerAttack.ApplyHit(_player, h, c, e.amount, false);
                        Pulse(e.sprite, h.transform.position, 0f, e.spriteScale);
                    }
                    break;
                }
                case SinnaerimEffectKind.AwakenKnifeOrbit:
                    ClearOrbit();
                    for (int i = 0; i < Mathf.Max(1, e.count); i++)
                        _orbit.Add(SintongFx.Get(e.sprite, 18, e.spriteScale));
                    _orbitUntil = Time.time + e.seconds;
                    _orbitTick = 0f;
                    break;
                case SinnaerimEffectKind.AwakenGiantArrow:
                {
                    Vector2 dir = Aim(c, e.range);
                    PlayerProjectile.LaunchShot(_player, e.sprite, c, dir, Mathf.Max(1f, e.interval), e.range, e.radius, e.spriteScale, -1, e.amount);
                    break;
                }
                case SinnaerimEffectKind.AwakenFrenzy:
                    _frenzyUntil = Time.time + e.seconds;
                    _frenzyTick = 0f;
                    break;
                case SinnaerimEffectKind.AwakenPetalStorm:
                {
                    var cam = Camera.main;
                    Rect view = cam != null
                        ? new Rect((Vector2)cam.transform.position - new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize),
                                   new Vector2(cam.orthographicSize * cam.aspect * 2f, cam.orthographicSize * 2f))
                        : new Rect(c - Vector2.one * 8f, Vector2.one * 16f);
                    Tmp.Clear();
                    var all = Hittable.All;
                    for (int i = 0; i < all.Count; i++)
                    {
                        var h = all[i];
                        if (h != null && h.CanBeHit && view.Contains(h.transform.position)) Tmp.Add(h);
                    }
                    foreach (var h in Tmp)
                    {
                        PlayerAttack.ApplyHit(_player, h, c, e.amount, false);
                        if (!h.IsDying) h.Slow(e.slow, e.seconds);
                        Pulse(e.sprite, h.transform.position, 0f, e.spriteScale);
                    }
                    CameraFollow.Shake(0.03f, 0.1f);
                    break;
                }
            }
            Announce();
        }

        void Announce()
        {
            var node = _player.Character != null && _player.Character.sinnaerim != null && _player.Character.sinnaerim.Length > 10
                ? _player.Character.sinnaerim[10] : null;
            string name = node != null && !string.IsNullOrEmpty(node.nodeName) ? node.nodeName : "각성";
            HitFeedback.ShowText((Vector2)_player.transform.position + Vector2.up * 0.6f, name,
                                 _cfg != null ? _cfg.awakenTextColor : Color.yellow);
            Sound.Play(Sfx.BellRise, 1.2f, 0.7f);
        }

        void TickOrbit(float dt)
        {
            var e = _awaken;
            Vector2 c = _player.transform.position;
            _orbitAngle += 360f * dt;
            for (int i = 0; i < _orbit.Count; i++)
            {
                float a = _orbitAngle + i * 360f / _orbit.Count;
                Vector2 d = Quaternion.Euler(0f, 0f, a) * Vector2.right;
                _orbit[i].transform.position = c + d * e.radius;
                _orbit[i].transform.rotation = Quaternion.Euler(0f, 0f, a - 90f);
            }
            _orbitTick -= dt;
            if (_orbitTick <= 0f)
            {
                _orbitTick = e.interval;
                // 도는 고리 둘레(신칼 판정 0.5칸)의 원귀
                Tmp.Clear();
                var all = Hittable.All;
                for (int i = 0; i < all.Count; i++)
                {
                    var h = all[i];
                    if (h == null || !h.CanBeHit) continue;
                    float d = ((Vector2)h.transform.position - c).magnitude;
                    if (Mathf.Abs(d - e.radius) <= 0.5f + h.Radius) Tmp.Add(h);
                }
                foreach (var h in Tmp) PlayerAttack.ApplyHit(_player, h, c, e.amount, false);
            }
            if (Time.time >= _orbitUntil) ClearOrbit();
        }

        void ClearOrbit()
        {
            foreach (var r in _orbit) SintongFx.Release(r);
            _orbit.Clear();
        }

        void OnDestroy() { ClearOrbit(); }

        // ───── 도우미 ─────

        /// <summary>가장 가까운 원귀 쪽 (없으면 바라보는 쪽)</summary>
        Vector2 Aim(Vector2 c, float range)
        {
            var t = Hittable.FindNearest(c, range);
            if (t != null)
            {
                Vector2 d = (Vector2)t.transform.position - c;
                if (d.sqrMagnitude > 0.0001f) return d.normalized;
            }
            if (_player.HasFacingTarget)
            {
                Vector2 d = _player.FacingTarget - c;
                if (d.sqrMagnitude > 0.0001f) return d.normalized;
            }
            return _player.LastMoveDir;
        }

        void LineHit(Vector2 c, Vector2 dir, float length, float halfWidth, float ratio, float slow, float slowSeconds, Sprite sprite, float scale)
        {
            Tmp.Clear();
            var all = Hittable.All;
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i];
                if (h == null || !h.CanBeHit) continue;
                Vector2 to = (Vector2)h.transform.position - c;
                float along = Vector2.Dot(to, dir);
                if (along < -h.Radius || along > length + h.Radius) continue;
                float side = Mathf.Abs(to.x * dir.y - to.y * dir.x);
                if (side > halfWidth + h.Radius) continue;
                Tmp.Add(h);
            }
            foreach (var h in Tmp)
            {
                PlayerAttack.ApplyHit(_player, h, c, ratio, false);
                if (slow > 0f && !h.IsDying) h.Slow(slow, slowSeconds);
            }
            if (sprite != null)
            {
                var r = SintongFx.Get(sprite, 24, 1f);
                float w = SintongFx.SpriteWidth(sprite);
                r.transform.position = c + dir * (length * 0.5f);
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                r.transform.rotation = Quaternion.Euler(0f, 0f, ang - 180f);
                r.transform.localScale = new Vector3(length / w, scale, 1f);
                SintongFxRunner.Instance.Fade(r, 0.3f, 1f, true);
            }
            CameraFollow.Shake(0.03f, 0.08f);
        }

        void HitAround(Vector2 c, float radius, float ratio, List<Hittable> collect = null)
        {
            var list = collect ?? new List<Hittable>();
            if (collect == null) list.Clear();
            var all = Hittable.All;
            int start = list.Count;
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i];
                if (h == null || !h.CanBeHit) continue;
                float r = radius + h.Radius;
                if (((Vector2)h.transform.position - c).sqrMagnitude <= r * r) list.Add(h);
            }
            for (int i = start; i < list.Count; i++) PlayerAttack.ApplyHit(_player, list[i], c, ratio, false);
        }

        void Blast(float radius, float ratio, Sprite sprite, float scale, List<Hittable> collect = null)
        {
            Vector2 c = _player.transform.position;
            HitAround(c, radius, ratio, collect);
            Pulse(sprite, c, radius, scale);
        }

        static void Pulse(Sprite sprite, Vector2 at, float radius, float scale)
        {
            if (sprite == null) return;
            float s = radius > 0f ? radius * 2f / SintongFx.SpriteWidth(sprite) : scale;
            SintongFx.Pulse(sprite, at, s, 0.3f, 20);
        }
    }
}
