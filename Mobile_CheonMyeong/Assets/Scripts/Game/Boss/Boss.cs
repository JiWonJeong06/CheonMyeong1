using System;
using System.Collections;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 보스 공통: 체력·맞았을 때 깜빡임·애니메이션 재생·쫓아가기(콩콩 뛰기)·기본 공격·배지기.
    /// 스킬 순서는 각 보스(EorinEoksoeBoss, EoksoeBoss)의 Brain 코루틴이 정한다.
    /// 그림은 자식 Visual(SpriteRenderer + Animator)에 있고, 애니메이션은 상태 이름으로 바로 재생한다 (PC와 같은 방식).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public abstract class Boss : Hittable
    {
        [Header("그림")]
        [SerializeField] protected Transform visual;
        [SerializeField] protected SpriteRenderer body;
        [SerializeField] protected Animator animator;
        [Tooltip("Visual을 발밑에서 얼마나 올릴지 (유닛)")]
        [SerializeField] protected float visualBaseY = 1f;
        [Tooltip("걸을 때 콩콩 뛰는 높이 (유닛)")]
        [SerializeField] protected float hopHeight = 0.3f;
        [SerializeField] protected float hopsPerSecond = 3f;
        [SerializeField] protected Sprite[] slashFxFrames;
        [SerializeField] protected Sprite[] burstFxFrames;

        protected Rigidbody2D rb;
        CircleCollider2D _col;
        Vector2 _velocity;
        float _hopTime;
        float _flash;
        Material _bodyMaterial;
        bool _dying;
        bool _inRealm;
        float _airY;
        bool _airborne;

        public float Health { get; protected set; }
        public float MaxHealth { get; protected set; }
        /// <summary>체력 바 칸 수 (억쇠 3, 어린 억쇠 1)</summary>
        public virtual int Bars => 1;
        public abstract string DisplayName { get; }
        public override float Radius => _col.radius * Mathf.Abs(transform.lossyScale.x);
        public override bool IsDying => _dying;
        public override int TargetPriority => 2;
        public override bool InRealm => _inRealm;
        public bool IsDefeated => _dying;

        /// <summary>체력이 0이 되어 쓰러짐 (어린 억쇠는 도망)</summary>
        public event Action<Boss> Defeated;

        protected Player Target => Player.Instance;
        /// <summary>목소리(웃음) 피치. 어린 억쇠는 높게.</summary>
        protected virtual float VoicePitch => 1f;
        /// <summary>몸집 소리(휘두르기·내려치기) 피치</summary>
        protected virtual float BodyPitch => 1f;
        protected Vector2 Pos => rb.position;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<CircleCollider2D>();
            if (Player.Instance != null)
                Player.Instance.IgnoreCollisionWith(_col);
            GhostPassable.PassThrough(_col); // 물 위도 지나감
        }

        /// <summary>플레이어와 보스는 서로 밀지 않고 통과한다 (껐다 켜면 무시 설정이 풀려 다시 건다)</summary>
        protected override void OnEnable()
        {
            base.OnEnable();
            if (_col != null && Player.Instance != null)
                Player.Instance.IgnoreCollisionWith(_col);
            GhostPassable.PassThrough(_col);
        }

        /// <summary>맞은 순간 잠깐 하얗게 (번쩍임 재질로 바꿨다가 되돌림)</summary>
        void SetFlash(bool on)
        {
            if (body == null) return;
            if (_bodyMaterial == null) _bodyMaterial = body.sharedMaterial;
            Material m = on && HitFeedback.Instance != null ? HitFeedback.Instance.FlashMaterial : null;
            body.sharedMaterial = m != null ? m : _bodyMaterial;
        }

        protected virtual void Start()
        {
            Sound.Play(Sfx.BossLaugh, VoicePitch); // 등장
            StartCoroutine(Brain());
        }

        protected abstract IEnumerator Brain();

        protected virtual void Update()
        {
            if (_flash > 0f)
            {
                _flash -= Time.unscaledDeltaTime;
                if (_flash <= 0f) SetFlash(false);
            }
            if (visual != null)
            {
                float y = visualBaseY;
                if (_velocity.sqrMagnitude > 0.01f && !_dying && !_airborne)
                {
                    _hopTime += Time.deltaTime;
                    y += Mathf.Abs(Mathf.Sin(_hopTime * hopsPerSecond * Mathf.PI)) * hopHeight;
                }
                y += _airY;
                visual.localPosition = new Vector3(0f, y, 0f);
            }
        }

        void FixedUpdate()
        {
            rb.linearVelocity = _dying ? Vector2.zero : _velocity * (1f - (Time.time < _slowUntil ? _slowRatio : 0f));
            if (MapArea.Instance != null && !MapArea.Instance.Contains(rb.position))
                rb.position = MapArea.Instance.ClampInside(rb.position);
            if (_inRealm)
            {
                Vector2 d = rb.position - RealmCenter;
                float max = Mathf.Max(0f, RealmRadius - Radius);
                if (d.magnitude > max)
                    rb.position = RealmCenter + d.normalized * max;
            }
        }

        protected Vector2 RealmCenter;
        protected float RealmRadius;

        protected void EnterRealm(Vector2 center, float radius)
        {
            _inRealm = true;
            RealmCenter = center;
            RealmRadius = radius;
        }

        protected void LeaveRealm() { _inRealm = false; }

        // ───── 체력 ─────

        protected void SetHealth(float max)
        {
            MaxHealth = max;
            Health = max;
        }

        /// <summary>난이도 체력 배수 (등장시킨 뒤 GameManager가 부름)</summary>
        public void ScaleHealth(float multiplier)
        {
            if (multiplier > 0f && !Mathf.Approximately(multiplier, 1f)) SetHealth(MaxHealth * multiplier);
        }

        public override float HealthRatio => MaxHealth > 0f ? Mathf.Clamp01(Health / MaxHealth) : 0f;
        public override float CurrentHealth => Health;

        // 보스는 기절·묶기가 걸리지 않고 잠깐 느려지기만 한다
        float _slowUntil, _slowRatio;
        public override void Stun(float seconds) { Slow(BossControlSlow, seconds); }
        public override void Root(float seconds) { Slow(BossControlSlow, seconds); }
        public override void Slow(float ratio, float seconds)
        {
            if (ratio <= 0f || seconds <= 0f) return;
            if (Time.time >= _slowUntil || ratio >= _slowRatio) _slowRatio = Mathf.Clamp01(ratio);
            _slowUntil = Mathf.Max(_slowUntil, Time.time + seconds);
        }

        public override void SetTint(bool on, Color tint)
        {
            if (body != null) body.color = on ? tint : Color.white;
        }

        public override void TakeDamage(float amount)
        {
            if (_dying || amount <= 0f)
                return;
            Health = Mathf.Max(0f, Health - amount);
            _flash = HitFeedback.Instance != null ? HitFeedback.Instance.FlashSeconds : 0f;
            if (_flash > 0f) SetFlash(true);
            if (Health <= 0f)
            {
                _dying = true;
                _velocity = Vector2.zero;
                StopAllCoroutines();
                StartCoroutine(DieRoutine(true));
            }
        }

        /// <summary>시간이 다 되어 사라짐 (쓰러뜨린 것이 아님)</summary>
        public void Vanish()
        {
            if (_dying) return;
            _dying = true;
            _velocity = Vector2.zero;
            StopAllCoroutines();
            StartCoroutine(DieRoutine(false));
        }

        IEnumerator DieRoutine(bool defeated)
        {
            OnDying();
            _col.enabled = false;
            if (body != null) body.color = Color.white;
            PlayEndSound(defeated);
            if (defeated)
                Defeated?.Invoke(this);
            float len = Play("DIE");
            yield return new WaitForSeconds(Mathf.Max(0.5f, len));
            Destroy(gameObject);
        }

        /// <summary>쓰러지거나 사라질 때 소리 (어린 억쇠는 웃으며 도망, 억쇠는 봉인)</summary>
        protected virtual void PlayEndSound(bool defeated)
        {
            Sound.Play(Sfx.BossLaugh, VoicePitch);
        }

        /// <summary>쓰러지기 시작할 때 (잡은 플레이어 놓기, 결계 닫기 등)</summary>
        protected virtual void OnDying()
        {
            _airY = 0f;
            _airborne = false;
            if (Target != null && Target.HeldBy == transform)
                Target.Release();
        }

        // ───── 움직임·그림 ─────

        protected void Stop() { _velocity = Vector2.zero; }

        /// <summary>to 쪽으로 간다. 플레이어를 쫓는데 건물에 막혀 있으면 원귀 길찾기(흐름장)를 따른다.</summary>
        protected void MoveToward(Vector2 to, float speed)
        {
            Vector2 d = to - rb.position;
            if (d.sqrMagnitude <= 0.0004f) { _velocity = Vector2.zero; return; }
            var nav = EnemyNavigator.Instance;
            bool chasingPlayer = Target != null && ((Vector2)Target.transform.position - to).sqrMagnitude < 0.01f;
            if (nav != null && chasingPlayer && !nav.HasOpenPath(rb.position))
                _velocity = nav.FlowDirection(rb.position) * speed;
            else
                _velocity = d.normalized * speed;
        }

        protected void SetVelocity(Vector2 v) { _velocity = v; }

        /// <summary>그림은 왼쪽을 보고 그려져 있다 → 대상이 오른쪽이면 뒤집는다</summary>
        protected void Face(Vector2 toward)
        {
            if (body != null && Mathf.Abs(toward.x - rb.position.x) > 0.05f)
                body.flipX = toward.x > rb.position.x;
        }

        protected Vector2 FacingDir => body != null && body.flipX ? Vector2.right : Vector2.left;

        /// <summary>상태 이름으로 바로 재생. 클립 길이(초)를 돌려준다.</summary>
        protected float Play(string state, float speed = 1f)
        {
            if (animator == null)
                return 0f;
            animator.speed = speed;
            animator.Play(state, 0, 0f);
            animator.Update(0f);
            var info = animator.GetCurrentAnimatorStateInfo(0);
            return info.length / Mathf.Max(0.01f, speed);
        }

        /// <summary>플레이어 둘레 radius 안의 원귀 수</summary>
        protected static int EnemiesNear(Vector2 center, float radius)
        {
            int n = 0;
            float r2 = radius * radius;
            foreach (var e in Enemy.Active)
                if (e != null && !e.IsDying && ((Vector2)e.transform.position - center).sqrMagnitude <= r2) n++;
            return n;
        }

        protected float PlayerHealthRatio => Target != null && Target.MaxHealth > 0f ? Target.Health / Target.MaxHealth : 1f;

        protected float DistanceToPlayer => Target != null ? Vector2.Distance(rb.position, Target.transform.position) : float.MaxValue;

        // ───── 공통 스킬 ─────

        /// <summary>쫓아가다 사거리에 들어오면 부채꼴로 휘두른다</summary>
        protected IEnumerator BasicAttack(float range, float arc, float damage, float windup, float recovery,
                                          float knockback, float chaseSpeed, float giveUpSeconds)
        {
            Player p = Target;
            if (p == null) yield break;

            float chase = giveUpSeconds;
            Play("WALK");
            while (chase > 0f && Vector2.Distance(rb.position, p.transform.position) > range + p.Radius * 0.5f)
            {
                if (p.IsDead) { Stop(); yield break; }
                Face(p.transform.position);
                MoveToward(p.transform.position, chaseSpeed);
                chase -= Time.deltaTime;
                yield return null;
            }
            Stop();
            if (chase <= 0f) yield break;

            Vector2 dir = ((Vector2)p.transform.position - rb.position).normalized;
            Face(p.transform.position);
            GroundMarker.Sector(rb.position, dir, range, arc, windup);
            Sound.Play(Sfx.BossWarn, 1.2f, 0.35f);
            float len = Play("ATK");
            yield return new WaitForSeconds(windup);
            Sound.Play(Sfx.BossWhoosh, BodyPitch);

            FxPlayer.Play(slashFxFrames, rb.position + dir * range * 0.5f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 180f,
                          FxScale(slashFxFrames, range), 0.06f, 20, dir.x > 0f);
            if (!p.IsDead && InSector(p.transform.position, rb.position, dir, range + p.Radius, arc))
            {
                p.TakeDamage(damage);
                if (knockback > 0f) p.Knockback(rb.position, knockback);
            }
            yield return new WaitForSeconds(Mathf.Max(recovery, len - windup));
            Play("IDLE");
        }

        /// <summary>
        /// 배지기: 붉은 원 예고 → 안에 있으면 잡아 돌린 뒤 내던진다 (제압).
        /// </summary>
        protected IEnumerator Grab(float windup, float range, float holdRadius, float rotations, float secondsPerTurn,
                                   float throwDistance, float damage, float suppressSeconds)
        {
            Player p = Target;
            if (p == null || p.IsDead) yield break;

            Stop();
            Face(p.transform.position);
            GroundMarker.Circle(rb.position, range, windup);
            Sound.Play(Sfx.BossWarn);
            Play("GRAB", 1f);
            yield return new WaitForSeconds(windup);

            if (p.IsDead || Vector2.Distance(rb.position, p.transform.position) > range + p.Radius)
            {
                Play("IDLE");
                yield return new WaitForSeconds(0.4f);
                yield break;
            }

            // 잡기: 배 앞에 붙이고 시계 방향으로 돈다
            p.Suppress(suppressSeconds);
            Sound.Play(Sfx.BossGrab, BodyPitch);
            Sound.Play(Sfx.BossWhoosh, BodyPitch * 0.9f);
            Play("HOLD");
            float angle = Mathf.Atan2(p.transform.position.y - rb.position.y, p.transform.position.x - rb.position.x);
            float total = Mathf.Max(0.1f, rotations * secondsPerTurn);
            float t = 0f;
            while (t < total)
            {
                if (p.IsDead) yield break;
                t += Time.deltaTime;
                float a = angle - rotations * Mathf.PI * 2f * Mathf.Clamp01(t / total); // 시계 방향
                Vector2 offset = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * holdRadius;
                p.Hold(transform, offset);
                body.flipX = offset.x > 0f;
                yield return null;
            }

            // 내려치기: 잡기 사거리 × 배수 거리로 던진다
            Play("SLAM");
            yield return new WaitForSeconds(0.3f);
            Vector2 dir = (Vector2)p.transform.position - rb.position;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : FacingDir;
            Vector2 land = rb.position + dir * throwDistance;
            if (MapArea.Instance != null) land = MapArea.Instance.ClampInside(land);
            p.ThrowTo(land);
            p.Suppress(Mathf.Max(0.5f, suppressSeconds - total));
            yield return new WaitForSeconds(0.2f);
            Sound.Play(Sfx.BossImpact, BodyPitch);
            p.TakeDamage(damage);
            FxPlayer.Play(burstFxFrames, land, 0f, FxScale(burstFxFrames, 2f), 0.08f, 20);
            yield return new WaitForSeconds(0.4f);
            Play("IDLE");
        }

        /// <summary>
        /// 높이 뛰기: 플레이어가 멀면 그 자리로 크게 뛰어올라 내려찍는다 (2026-12-05 사용자 요청).
        /// 뛰는 순간 플레이어가 있던 곳에 붉은 원 예고 → 공중에 있는 시간 동안 피하면 된다. 착지 원 안이면 피해 + 밀려남.
        /// 공중에서는 충돌을 꺼 건물 · 원귀를 넘는다 (그림자는 땅에 남는다).
        /// </summary>
        protected IEnumerator Leap(float crouchSeconds, float airSeconds, float height, float radius, float damage,
                                   float knockback, float shake, float recovery)
        {
            Player p = Target;
            if (p == null || p.IsDead) yield break;
            Stop();
            Face(p.transform.position);
            Play("GRAB");                       // 웅크림
            Sound.Play(Sfx.BossWarn, 1f, 0.6f);
            yield return new WaitForSeconds(crouchSeconds);
            if (p.IsDead) { Play("IDLE"); yield break; }

            Vector2 from = rb.position;
            Vector2 to = p.transform.position;
            if (MapArea.Instance != null) to = MapArea.Instance.ClampInside(to);
            GroundMarker.Circle(to, radius, airSeconds);
            Sound.Play(Sfx.BossWhoosh, BodyPitch * 0.8f);
            Play("IDLE");
            Face(to);

            _airborne = true;
            _col.enabled = false;
            float air = Mathf.Max(0.1f, airSeconds);
            float t = 0f;
            while (t < air)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / air);
                _airY = 4f * height * u * (1f - u);
                SetVelocity((to - from) / air);
                yield return null;
            }
            Stop();
            rb.position = to;
            transform.position = to;
            _airY = 0f;
            _airborne = false;
            _col.enabled = true;
            if (Player.Instance != null) Player.Instance.IgnoreCollisionWith(_col); // 콜라이더를 껐다 켜면 무시 설정이 풀린다
            GhostPassable.PassThrough(_col);

            // 착지
            Play("SLAM");
            Sound.Play(Sfx.BossImpact, BodyPitch * 0.9f);
            Sound.Play(Sfx.Drum);
            CameraFollow.Shake(shake, 0.3f);
            FxPlayer.Play(burstFxFrames, to, 0f, FxScale(burstFxFrames, radius * 2f), 0.07f, 20);
            p = Target;
            if (p != null && !p.IsDead && Vector2.Distance(p.transform.position, to) <= radius + p.Radius)
            {
                p.TakeDamage(damage);
                if (knockback > 0f) p.Knockback(to, knockback);
            }
            yield return new WaitForSeconds(recovery);
            Play("IDLE");
        }

        /// <summary>이펙트 그림 폭이 width(유닛)가 되게 하는 배율 (그림 PPU가 바뀌어도 크기 유지)</summary>
        protected static float FxScale(Sprite[] frames, float width)
        {
            if (frames == null || frames.Length == 0 || frames[0] == null) return 1f;
            return width / Mathf.Max(0.01f, frames[0].bounds.size.x);
        }

        protected static bool InSector(Vector2 point, Vector2 center, Vector2 dir, float radius, float arc)
        {
            Vector2 to = point - center;
            if (to.sqrMagnitude > radius * radius) return false;
            return arc >= 360f || to.sqrMagnitude < 0.0001f || Vector2.Angle(dir, to) <= arc * 0.5f;
        }
    }
}
