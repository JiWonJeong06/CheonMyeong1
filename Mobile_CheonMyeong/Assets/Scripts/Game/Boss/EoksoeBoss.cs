using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 최종전 보스 억쇠 (기획서 9장). 스킬 6종: 기본 공격 · 금 나와라 뚝딱 · 배지기 · 정신병(결계) · 원귀 부르기 · 땅 꺼짐.
    /// 원한 단계(0 맑음 ~ 3 폭주)에 따라 수치가 바뀐다. 체력 0 → 봉인(클리어).
    /// 정신병(2026-12-03 변경): 억쇠 본체가 플레이어와 함께 반지름 4칸 결계에 들어가 8초 동안 둘만 싸운다.
    /// </summary>
    public class EoksoeBoss : Boss
    {
        [SerializeField] EoksoeStats stats;
        [Tooltip("엽전 그림 [동, 은, 금]")]
        [SerializeField] Sprite[] coinSprites;
        [Tooltip("땅 꺼짐 구덩이 그림 (Eoksoe_FX QUAKE_PIT)")]
        [SerializeField] Sprite pitSprite;
        [Tooltip("결계 밖을 덮는 어둠의 진하기")]
        [SerializeField, Range(0, 1)] float realmDarkness = 0.7f;

        int _stage;
        float _basicCd, _goldCd, _grabCd, _mentalCd, _summonCd, _quakeCd, _leapCd;
        bool _justSummoned;
        readonly List<GameObject> _pits = new List<GameObject>();
        GameObject _realmView;

        public override int Bars => Mathf.Max(1, stats.bars);
        public override string DisplayName => stats.displayName;
        public EoksoeStats Stats => stats;
        public int Stage => _stage;

        /// <summary>GameManager가 등장시킬 때 원한 단계(0~3)를 정해 준다</summary>
        public void Init(int stage)
        {
            _stage = Mathf.Clamp(stage, 0, 3);
            float mult = At(stats.healthByStage, _stage, 1f);
            SetHealth(stats.healthPerBar * stats.bars * mult);
        }

        protected override void Awake()
        {
            base.Awake();
            SetHealth(stats.healthPerBar * stats.bars);
        }

        protected override void Update()
        {
            base.Update();
            float dt = Time.deltaTime;
            _basicCd -= dt; _goldCd -= dt; _grabCd -= dt; _mentalCd -= dt; _summonCd -= dt; _quakeCd -= dt; _leapCd -= dt;
        }

        static float At(float[] a, int i, float fallback) => a != null && a.Length > 0 ? a[Mathf.Clamp(i, 0, a.Length - 1)] : fallback;
        static int At(int[] a, int i, int fallback) => a != null && a.Length > 0 ? a[Mathf.Clamp(i, 0, a.Length - 1)] : fallback;

        protected override IEnumerator Brain()
        {
            _goldCd = stats.goldFirstCooldown;
            _grabCd = stats.grabFirstCooldown;
            _mentalCd = stats.mentalFirstCooldown;
            _summonCd = stats.summonFirstCooldown;
            _quakeCd = stats.quakeFirstCooldown;
            _leapCd = stats.leapFirstCooldown;
            Play("IDLE");
            yield return new WaitForSeconds(1.2f);

            while (true)
            {
                Player p = Target;
                if (p == null || p.IsDead) { Stop(); Play("IDLE"); yield return null; continue; }

                // 상황 판단 (2026-12-05): 스킬마다 쓰기 좋은 때에 쓴다. 너무 오래 못 쓰면(overdue) 그냥 쓴다.
                float d = DistanceToPlayer;
                float over = -stats.skillOverdueSeconds;
                bool inBasic = d <= stats.basicRange + p.Radius * 0.5f;
                bool inGrab = d <= stats.grabRange + p.Radius * 0.5f;
                bool stuck = p.IsSuppressed; // 던져져 제압된 직후 = 땅 꺼짐 연계

                if (_leapCd <= 0f && d > stats.leapTriggerDistance)
                {
                    // 멀리 도망가면 뛰어와 내려찍는다
                    yield return Leap(stats.leapCrouchSeconds, stats.leapAirSeconds, stats.leapHeight, stats.leapRadius,
                                      At(stats.leapDamage, _stage, 225f), stats.leapKnockback, stats.leapShake, stats.leapRecovery);
                    _leapCd = stats.leapCooldown;
                }
                else if (_quakeCd <= 0f && (stuck || (_justSummoned && _quakeCd <= 3f) || d > stats.basicRange + 1f || _quakeCd <= over))
                {
                    // 제압됐거나, 막 원귀를 불렀거나, 방망이 밖에서 맴돌 때
                    _justSummoned = false;
                    yield return Quake();
                    _quakeCd = At(stats.quakeCooldown, _stage, 20f);
                }
                else if (_grabCd <= 0f && inGrab && !stuck)
                {
                    // 붙어 있을 때만 잡는다 (예고 안에 있어야 잡힘)
                    yield return Grab(stats.grabWindupSeconds, stats.grabRange, stats.grabHoldRadius,
                                      At(stats.grabRotations, _stage, 1f), stats.grabSecondsPerTurn,
                                      stats.grabRange * stats.grabThrowMultiplier, At(stats.grabSlamDamage, _stage, 100f),
                                      At(stats.grabSuppressSeconds, _stage, 3f));
                    _grabCd = stats.grabCooldown;
                }
                else if (_mentalCd <= 0f && !stuck && (d > stats.mentalWhenFartherThan || PlayerHealthRatio < stats.mentalWhenPlayerHealthBelow || _mentalCd <= over))
                {
                    // 멀리서 버티면 끌고 들어가고, 체력이 낮으면 끝장내러 들어간다
                    yield return Mental();
                    _mentalCd = At(stats.mentalCooldown, _stage, 60f);
                }
                else if (_summonCd <= 0f && (EnemiesNear(p.transform.position, 8f) < stats.summonWhenEnemiesBelow || _summonCd <= over))
                {
                    // 주변 원귀가 줄었을 때 다시 채운다
                    yield return Summon();
                    _summonCd = At(stats.summonCooldown, _stage, 30f);
                    _justSummoned = true;
                }
                else if (_goldCd <= 0f && (d <= stats.goldScatterRadius * 0.8f || _goldCd <= over))
                {
                    // 엽전은 억쇠 둘레에 떨어진다 → 플레이어가 가까이서 싸울 때
                    yield return Gold();
                    _goldCd = stats.goldCooldown;
                }
                else if (_basicCd <= 0f && (inBasic || d <= stats.basicRange * 1.5f))
                {
                    yield return Basic(1f);
                }
                else
                {
                    Face(p.transform.position);
                    Play("WALK");
                    MoveToward(p.transform.position, stats.moveSpeed);
                    yield return null;
                }
            }
        }

        IEnumerator Basic(float damageMultiplier)
        {
            yield return BasicAttack(stats.basicRange, stats.basicArcDegrees, At(stats.basicDamage, _stage, 100f) * damageMultiplier,
                                     stats.basicWindup, stats.basicRecovery, 0f, stats.moveSpeed, 3f);
            _basicCd = At(stats.basicCooldown, _stage, 2f);
        }

        // ───── 금 나와라 뚝딱: 엽전을 뿌린다 (주우면 엽전 + 체력 % 피해 + 느려짐) ─────
        IEnumerator Gold()
        {
            Stop();
            Sound.Play(Sfx.BossLaugh);
            float len = Play("SUMMON");
            yield return new WaitForSeconds(len * 0.9f);
            Sound.Play(Sfx.BossImpact, 1.15f, 0.7f); // 뚝딱
            int count = At(stats.goldCoinCount, _stage, 5);
            int total = 0;
            foreach (int w in stats.goldTypeWeights) total += Mathf.Max(0, w);
            for (int i = 0; i < count; i++)
            {
                int kind = 0;
                int r = Random.Range(0, Mathf.Max(1, total));
                for (int k = 0; k < stats.goldTypeWeights.Length; k++)
                {
                    r -= stats.goldTypeWeights[k];
                    if (r < 0) { kind = k; break; }
                }
                Vector2 to = Pos + Random.insideUnitCircle * stats.goldScatterRadius;
                if (MapArea.Instance != null) to = MapArea.Instance.ClampInside(to);
                GameManager.Instance?.SpawnBossCoin(Pos, to, stats.goldFlightSeconds, At(stats.goldCoinValue, kind, 1),
                    coinSprites != null && kind < coinSprites.Length ? coinSprites[kind] : null,
                    At(stats.goldCoinDamageRatio, kind, 0.01f), At(stats.goldCoinSlow, kind, 0.02f), stats.goldSlowCap);
            }
            yield return new WaitForSeconds(len * 0.1f + 0.3f);
            Play("IDLE");
        }

        // ───── 정신병: 결계에 둘만 들어가 싸운다 ─────
        IEnumerator Mental()
        {
            Player p = Target;
            if (p == null) yield break;
            Stop();
            Play("MENTAL");
            Sound.Play(Sfx.BossWarn);
            yield return new WaitForSeconds(stats.mentalWindupSeconds);
            Sound.Play(Sfx.BossWarp);
            SoundManager.SetDimension(true);

            Vector2 center = (Pos + (Vector2)p.transform.position) * 0.5f;
            float radius = stats.mentalRealmRadius;
            // 두 사람이 결계 안에 들어오게 붙인다
            Vector2 toP = (Vector2)p.transform.position - center;
            if (toP.magnitude > radius - 1f)
                p.Teleport(center + toP.normalized * (radius - 1f));
            p.SetConfine(center, radius);
            EnterRealm(center, radius);
            RealmActive = true;
            ShowRealm(center, radius, true);

            float bonus = At(stats.mentalDamageBonus, _stage, 0.5f);
            float end = Time.time + stats.mentalDuration;
            while (Time.time < end && !p.IsDead)
            {
                if (_basicCd <= 0f)
                    yield return Basic(1f + bonus);
                else
                {
                    Face(p.transform.position);
                    Play("WALK");
                    MoveToward(p.transform.position, stats.moveSpeed);
                    yield return null;
                }
            }
            CloseRealm();
            Play("IDLE");
        }

        void CloseRealm()
        {
            if (RealmActive && InRealm)
            {
                Sound.Play(Sfx.BossWarp, 0.8f); // 돌아옴
                SoundManager.SetDimension(false);
            }
            RealmActive = false;
            LeaveRealm();
            if (Target != null) Target.ClearConfine();
            ShowRealm(Vector2.zero, 0f, false);
        }

        void ShowRealm(Vector2 center, float radius, bool on)
        {
            if (!on)
            {
                if (_realmView != null) _realmView.SetActive(false);
                return;
            }
            if (_realmView == null)
            {
                _realmView = new GameObject("RealmView");
                var dark = _realmView.AddComponent<SpriteRenderer>();
                dark.sprite = RealmMaskSprite();
                dark.sortingOrder = 30;
                var ring = new GameObject("RealmRing").AddComponent<SpriteRenderer>();
                ring.transform.SetParent(_realmView.transform, false);
                ring.sortingOrder = 31;
                ring.color = new Color(0.6f, 0.2f, 0.9f, 0.9f);
            }
            _realmView.SetActive(true);
            _realmView.transform.position = center;
            var sr = _realmView.GetComponent<SpriteRenderer>();
            sr.color = new Color(0f, 0f, 0f, realmDarkness);
            // 마스크 그림의 구멍 반지름 = 그림 크기의 1/16 → radius에 맞게 키운다
            float scale = radius * 16f / (sr.sprite.bounds.size.x * 0.5f) * 0.5f;
            _realmView.transform.localScale = new Vector3(scale, scale, 1f);
            var ringSr = _realmView.transform.GetChild(0).GetComponent<SpriteRenderer>();
            ringSr.sprite = RingSprite.Create(radius, 2, 64);
            ringSr.transform.localScale = new Vector3(1f / scale, 1f / scale, 1f);
        }

        static Sprite _realmMask;

        /// <summary>가운데에 둥근 구멍이 뚫린 검은 판 (구멍 지름 = 그림의 1/8)</summary>
        static Sprite RealmMaskSprite()
        {
            if (_realmMask != null) return _realmMask;
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float hole = size / 16f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size * 0.5f, dy = y + 0.5f - size * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)(Mathf.Clamp01((d - hole) / 1.5f) * 255);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _realmMask = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 2f);
            return _realmMask;
        }

        // ───── 원귀 부르기 ─────
        IEnumerator Summon()
        {
            Stop();
            Sound.Play(Sfx.BossLaugh);
            float len = Play("MENTAL");
            yield return new WaitForSeconds(len);
            Sound.Play(Sfx.BossWarp, 1.1f);
            Play("MENTAL_IDLE");
            GameManager.Instance?.SpawnSummon(At(stats.summonCount, _stage, 10), At(stats.summonEliteRatio, _stage, 0f),
                                              Pos, stats.summonRadius);
            yield return new WaitForSeconds(stats.summonPoseSeconds);
            Play("IDLE");
        }

        // ───── 땅 꺼짐: 바깥 원 피해, 가운데 원 즉사, 구덩이(벽)가 남는다 ─────
        IEnumerator Quake()
        {
            int repeats = At(stats.quakeRepeats, _stage, 1);
            float warn = At(stats.quakeWarnSeconds, _stage, 1.5f);
            for (int i = 0; i < repeats; i++)
            {
                Player p = Target;
                if (p == null || p.IsDead) yield break;
                Stop();
                Face(p.transform.position);
                Vector2 center = p.transform.position;
                GroundMarker.Circle(center, stats.quakeOuterRadius, warn);
                GroundMarker.Circle(center, stats.quakeInnerRadius, warn, new Color(0.6f, 0f, 0f, 0.55f));
                // 내리치는 프레임(9장 중 7번째)이 예고 끝에 오게 재생 속도를 맞춘다
                Play("QUAKE", Mathf.Clamp(0.6f / Mathf.Max(0.1f, warn), 0.2f, 3f));
                Sound.Play(Sfx.BossWarn);
                yield return new WaitForSeconds(warn);
                Sound.Play(Sfx.BossImpact);
                Sound.Play(Sfx.Drum);
                Sound.Play(Sfx.Grudge, 0.7f, 0.6f); // 구덩이

                float d = Vector2.Distance(p.transform.position, center);
                if (!p.IsDead)
                {
                    if (d <= stats.quakeInnerRadius) p.Kill();
                    else if (d <= stats.quakeOuterRadius + p.Radius) p.TakeDamage(At(stats.quakeDamage, _stage, 150f));
                }
                FxPlayer.Play(burstFxFrames, center, 0f, FxScale(burstFxFrames, stats.quakeOuterRadius), 0.08f, 20);
                MakePit(center);
                yield return new WaitForSeconds(0.4f);
            }
            if (animator != null) animator.speed = 1f;
            Play("IDLE");
        }

        void MakePit(Vector2 center)
        {
            // 구덩이 안의 원귀는 같이 떨어져 사라진다
            GameManager.Instance?.DropEnemiesInto(center, stats.quakeInnerRadius);

            var pit = new GameObject("Pit");
            pit.transform.position = center;
            var sr = pit.AddComponent<SpriteRenderer>();
            sr.sprite = pitSprite;
            sr.sortingOrder = -50;
            if (pitSprite != null)
            {
                float s = stats.quakeInnerRadius * 2f / Mathf.Max(0.01f, pitSprite.bounds.size.x);
                pit.transform.localScale = new Vector3(s, s, 1f);
            }
            var col = pit.AddComponent<CircleCollider2D>();
            col.radius = pitSprite != null ? pitSprite.bounds.size.x * 0.5f : stats.quakeInnerRadius;
            _pits.Add(pit);
            while (_pits.Count > Mathf.Max(1, stats.maxPits))
            {
                Destroy(_pits[0]);
                _pits.RemoveAt(0);
            }
            EnemyNavigator.Instance?.RequestRebuild();

            // 플레이어가 구덩이 안에 살아 있으면(무적 등) 가장자리 밖으로 밀어낸다
            Player p = Target;
            if (p != null && !p.IsDead)
            {
                Vector2 to = (Vector2)p.transform.position - center;
                float need = stats.quakeInnerRadius + p.Radius + 0.05f;
                if (to.magnitude < need)
                    p.Teleport(center + (to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.down) * need);
            }
        }

        protected override void PlayEndSound(bool defeated)
        {
            if (defeated) Sound.Play(Sfx.BossSeal);
        }

        protected override void OnDying()
        {
            base.OnDying();
            CloseRealm();
            if (animator != null) animator.speed = 1f;
            foreach (var pit in _pits) if (pit != null) Destroy(pit);
            _pits.Clear();
            EnemyNavigator.Instance?.RequestRebuild();
        }

        void OnDestroy()
        {
            if (RealmActive && InRealm)
            {
                RealmActive = false;
                SoundManager.SetDimension(false);
            }
            if (_realmView != null) Destroy(_realmView);
            foreach (var pit in _pits) if (pit != null) Destroy(pit);
        }
    }
}
