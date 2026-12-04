using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 5웨이브 중간 보스 어린 억쇠 (기획서 9-1). 스킬 4종: 빗자루 후려치기 · 배지기(작게) · 빗자루 비행 · 빗자루 회오리.
    /// 75초 안에 체력 0 → 웃으며 도망(쫓아냄). 시간이 다 되면 GameManager가 Vanish로 사라지게 한다.
    /// </summary>
    public class EorinEoksoeBoss : Boss
    {
        [SerializeField] KidBossStats stats;
        [Tooltip("회오리 그림 (EORIN_EOKSOE 45~50)")]
        [SerializeField] Sprite[] tornadoFrames;

        float _grabCd, _flyCd, _tornadoCd, _basicCd, _leapCd;
        readonly List<Vector3> _dust = new List<Vector3>(); // x, y, 남은 시간

        public KidBossStats Stats => stats;
        protected override float VoicePitch => Sfx.Semitones(5f);
        protected override float BodyPitch => Sfx.Semitones(3f);
        public override string DisplayName => stats.displayName;

        protected override void Awake()
        {
            base.Awake();
            SetHealth(stats.maxHealth);
        }

        protected override void Update()
        {
            base.Update();
            float dt = Time.deltaTime;
            _grabCd -= dt; _flyCd -= dt; _tornadoCd -= dt; _basicCd -= dt; _leapCd -= dt;
            UpdateDust(dt);
        }

        protected override IEnumerator Brain()
        {
            _grabCd = stats.grabFirstCooldown;
            _flyCd = stats.flyFirstCooldown;
            _tornadoCd = stats.tornadoFirstCooldown;
            _leapCd = stats.leapFirstCooldown;
            Play("IDLE");
            yield return new WaitForSeconds(1f);

            while (true)
            {
                Player p = Target;
                if (p == null || p.IsDead) { Stop(); Play("IDLE"); yield return null; continue; }

                // 상황 판단 (2026-12-05): 붙으면 후려치기 · 배지기, 떨어지면 회오리 · 비행, 너무 멀면 뛰어온다
                float d = DistanceToPlayer;
                float over = -stats.skillOverdueSeconds;
                bool far = d >= stats.rangedSkillMinDistance;
                bool inGrab = d <= stats.grabRange + p.Radius * 0.5f;

                if (_leapCd <= 0f && d > stats.leapTriggerDistance)
                {
                    yield return Leap(stats.leapCrouchSeconds, stats.leapAirSeconds, stats.leapHeight, stats.leapRadius,
                                      stats.leapDamage, stats.leapKnockback, stats.leapShake, stats.leapRecovery);
                    _leapCd = stats.leapCooldown;
                }
                else if (_grabCd <= 0f && inGrab)
                {
                    yield return Grab(stats.grabWindupSeconds, stats.grabRange, stats.grabHoldRadius, stats.grabRotations,
                                      stats.grabSecondsPerTurn, stats.grabRange * stats.grabThrowMultiplier,
                                      stats.grabThrowDamage, stats.grabSuppressSeconds);
                    _grabCd = stats.grabCooldown;
                }
                else if (_tornadoCd <= 0f && ((far && d <= stats.tornadoDistance) || p.IsSuppressed || _tornadoCd <= over))
                {
                    // 회오리가 닿는 거리일 때 (던진 직후 제압 중이면 바로 연계)
                    yield return Tornado();
                    _tornadoCd = stats.tornadoCooldown;
                }
                else if (_flyCd <= 0f && (far || _flyCd <= over))
                {
                    yield return Fly();
                    _flyCd = stats.flyCooldown;
                }
                else if (_basicCd <= 0f && d <= stats.basicRange * 1.6f)
                {
                    yield return BasicAttack(stats.basicRange, stats.basicArcDegrees, stats.basicDamage, stats.basicWindup,
                                             stats.basicRecovery, stats.basicKnockback, stats.moveSpeed, 2f);
                    _basicCd = stats.basicCooldown;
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

        // 빗자루 비행: 지그재그로 날아다닌다. 꺾기 전마다 바닥 화살표 예고, 지나간 길에 먼지 (밟으면 느려짐)
        IEnumerator Fly()
        {
            Stop();
            float len = Play("FLY");
            yield return new WaitForSeconds(len);
            Play("RIDE");

            int segments = Mathf.Max(1, stats.flyTurns + 1);
            float segSeconds = stats.flySeconds / segments;
            float speed = stats.flyArrowLength / Mathf.Max(0.1f, segSeconds);
            Vector2 dir = Target != null ? ((Vector2)Target.transform.position - Pos).normalized : Vector2.down;
            bool hitThisFlight = false;
            for (int s = 0; s < segments; s++)
            {
                if (s > 0)
                {
                    Vector2 toP = Target != null ? ((Vector2)Target.transform.position - Pos).normalized : dir;
                    float side = (s % 2 == 0 ? 1f : -1f) * stats.flyZigzagDegrees;
                    dir = Quaternion.Euler(0f, 0f, side) * toP;
                }
                Stop();
                GroundMarker.Line(Pos, dir, stats.flyArrowLength, stats.flyArrowWidth, stats.flyWarnSeconds);
                Sound.Play(Sfx.BossWarn, 1.2f, 0.6f);
                yield return new WaitForSeconds(stats.flyWarnSeconds);
                Sound.Play(Sfx.BossWhoosh, BodyPitch);

                Face(Pos + dir);
                float t = 0f, dustTimer = 0f;
                while (t < segSeconds)
                {
                    t += Time.deltaTime;
                    dustTimer -= Time.deltaTime;
                    SetVelocity(dir * speed);
                    if (dustTimer <= 0f)
                    {
                        dustTimer = 0.2f;
                        _dust.Add(new Vector3(Pos.x, Pos.y, stats.dustSeconds));
                        GroundMarker.Circle(Pos, stats.dustRadius, stats.dustSeconds, new Color(0.55f, 0.4f, 0.25f, 0.45f));
                    }
                    Player p = Target;
                    if (!hitThisFlight && p != null && !p.IsDead)
                    {
                        float r = stats.flyHitRadius + p.Radius;
                        if (((Vector2)p.transform.position - Pos).sqrMagnitude <= r * r)
                        {
                            hitThisFlight = true;
                            p.TakeDamage(stats.flyContactDamage);
                            p.Knockback(Pos, stats.flyKnockback);
                        }
                    }
                    yield return null;
                }
            }
            Stop();
            Play("IDLE");
            yield return new WaitForSeconds(stats.flyRestSeconds);
        }

        void UpdateDust(float dt)
        {
            Player p = Target;
            for (int i = _dust.Count - 1; i >= 0; i--)
            {
                Vector3 d = _dust[i];
                d.z -= dt;
                if (d.z <= 0f) { _dust.RemoveAt(i); continue; }
                _dust[i] = d;
                if (p != null && !p.IsDead)
                {
                    float r = stats.dustRadius + p.Radius;
                    if (((Vector2)p.transform.position - new Vector2(d.x, d.y)).sqrMagnitude <= r * r)
                        p.ApplyDustSlow(stats.dustSlow, 0.2f);
                }
            }
        }

        // 빗자루 회오리: 부채꼴로 회오리 3개 (화살표 예고 후 직진)
        IEnumerator Tornado()
        {
            Player p = Target;
            if (p == null) yield break;
            Stop();
            Face(p.transform.position);
            Vector2 aim = ((Vector2)p.transform.position - Pos).normalized;
            int n = Mathf.Max(1, stats.tornadoCount);
            var dirs = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float a = n == 1 ? 0f : Mathf.Lerp(-stats.tornadoSpreadDegrees, stats.tornadoSpreadDegrees, i / (float)(n - 1));
                dirs[i] = Quaternion.Euler(0f, 0f, a) * aim;
                GroundMarker.Line(Pos, dirs[i], stats.tornadoDistance, stats.tornadoHitRadius * 2f, stats.tornadoWarnSeconds);
            }
            Play("SPIN");
            Sound.Play(Sfx.BossWarn, 1.2f);
            yield return new WaitForSeconds(stats.tornadoWarnSeconds);
            Sound.Repeat(Sfx.BossWhoosh, 3, 0.08f, BodyPitch);
            foreach (var d in dirs)
                TornadoProjectile.Launch(tornadoFrames, Pos, d, stats.tornadoSpeed, stats.tornadoDistance,
                                         stats.tornadoHitRadius, stats.tornadoDamage, stats.tornadoKnockback);
            yield return new WaitForSeconds(0.5f);
            Play("IDLE");
        }
    }
}
