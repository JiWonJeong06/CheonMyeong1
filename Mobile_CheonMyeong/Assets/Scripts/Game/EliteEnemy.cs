using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 중형 원귀 3종 (기획서 8-4 ~ 8-6). 그림은 Animator 없이 프레임을 직접 넘긴다 (10fps).
    /// - 아귀(돌진): 가까우면 0.8초 멈춰 바닥 직선 예고 → 돌진 (피해 + 밀침), 벽에 부딪히면 기절.
    /// - 물귀신(은신): 웅덩이에 잠긴 동안 원거리에 안 맞고 공격도 안 함. 가까우면 솟아오르고, 멀어지면 다시 잠김.
    /// - 역귀(호리병): 가까우면 멈춰 호리병을 던짐 → 맞으면 중독 (쌓이지 않고 시간만 갱신).
    /// 수치는 EnemyStats(PC 천명 데이터).
    /// </summary>
    public class EliteEnemy : Enemy
    {
        const float FrameSeconds = 0.1f;

        [Header("그림 (10fps)")]
        [SerializeField] Sprite[] walkFrames;
        [SerializeField] Sprite[] attackFrames;
        [SerializeField] Sprite[] dieFrames;
        [Tooltip("물귀신: 잠긴 채 이동")]
        [SerializeField] Sprite[] swimFrames;
        [Tooltip("물귀신: 솟아오름 (거꾸로 재생하면 잠김)")]
        [SerializeField] Sprite[] riseFrames;
        [Tooltip("역귀: 날아가는 호리병")]
        [SerializeField] Sprite jarSprite;
        [Tooltip("역귀: 호리병 보이는 크기 배율 (맞는 판정은 그대로). 2026-12-05 잘 안 보여서 3배")]
        [SerializeField, Min(0.1f)] float jarScale = 3f;
        [Tooltip("역귀: 호리병 · 빛 재질 (Sprite-Unlit, 달빛에 어두워지지 않게)")]
        [SerializeField] Material jarMaterial;
        [Tooltip("역귀: 호리병 뒤 빛 그림 (Art/FX/DropGlow)")]
        [SerializeField] Sprite jarGlowSprite;
        [SerializeField] Color jarGlowColor = new Color(0.35f, 1f, 0.4f, 1f);
        [Tooltip("빛 크기 (배율, DropGlow 40px = 0.4칸 기준, 0 = 빛 없음). 2026-12-05 사용자 요청으로 끔")]
        [SerializeField, Min(0f)] float jarGlowSize = 0f;

        enum State { Walk, ChargeWindup, Charging, Stunned, Submerged, Rising, Surfaced, Sinking, Throwing }

        State _state;
        float _stateTimer;
        float _skillCooldown;
        float _animTime;
        Vector2 _chargeDir;
        Vector2 _chargeStart;
        bool _chargeHit;
        GroundMarker _marker;

        public override bool HiddenFromRanged => _state == State.Submerged || _state == State.Sinking;
        public override bool UsesSlots => stats == null || stats.skill != EliteSkill.Throw;
        protected override bool CanContact => _state != State.Submerged && _state != State.Rising && _state != State.Sinking;

        protected override void OnSpawned()
        {
            _animTime = 0f;
            _skillCooldown = stats.skill == EliteSkill.Charge ? stats.chargeFirstCooldown : 0f;
            _state = stats.skill == EliteSkill.Submerge ? State.Submerged : State.Walk;
            ClearMarker();
        }

        protected override void OnDeathBegin()
        {
            _animTime = 0f;
            ClearMarker();
        }

        protected override void TickDying()
        {
            _animTime += Time.deltaTime;
            SetFrame(dieFrames, _animTime, false);
        }

        protected override void TickAlive(Player p, Vector2 toPlayer)
        {
            float dt = Time.deltaTime;
            _animTime += dt;
            _stateTimer -= dt;
            if (_skillCooldown > 0f) _skillCooldown -= dt;
            float dist = toPlayer.magnitude;

            switch (_state)
            {
                case State.Walk:
                    SetFrame(walkFrames, _animTime, true);
                    if (stats.skill == EliteSkill.Charge && _skillCooldown <= 0f && dist <= stats.chargeDetectRange)
                    {
                        _state = State.ChargeWindup;
                        _stateTimer = stats.chargeWindup;
                        _chargeDir = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector2.down;
                        ClearMarker();
                        _marker = GroundMarker.Line(rb.position, _chargeDir, stats.chargeDistance, 1f, stats.chargeWindup);
                        Sound.Play(Sfx.BossWarn, Sfx.Semitones(5f), 0.5f); // 아귀 돌진 예고
                    }
                    else if (stats.skill == EliteSkill.Throw && _skillCooldown <= 0f && dist <= stats.throwRange)
                    {
                        _state = State.Throwing;
                        _stateTimer = stats.throwWindup;
                        _animTime = 0f;
                    }
                    break;

                case State.ChargeWindup:
                    SetFrame(walkFrames, _animTime * 2f, true);
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Charging;
                        _stateTimer = stats.chargeSeconds;
                        _chargeStart = rb.position;
                        _chargeHit = false;
                    }
                    break;

                case State.Charging:
                    SetFrame(walkFrames, _animTime * 2f, true);
                    if (!_chargeHit)
                    {
                        float touch = Radius + p.Radius + 0.1f;
                        if (toPlayer.sqrMagnitude <= touch * touch)
                        {
                            _chargeHit = true;
                            Sound.Play(Sfx.Hit, 0.8f);
                            p.TakeDamage(stats.chargeDamage * damageMultiplier);
                            p.Knockback(rb.position, stats.chargeKnockback);
                        }
                    }
                    if (_stateTimer <= 0f)
                    {
                        // 계획한 거리의 절반도 못 갔으면 벽에 막힌 것 → 기절
                        float moved = Vector2.Distance(_chargeStart, rb.position);
                        bool blocked = moved < stats.chargeDistance * 0.5f && !_chargeHit;
                        _skillCooldown = stats.chargeCooldown;
                        _state = blocked ? State.Stunned : State.Walk;
                        _stateTimer = blocked ? stats.chargeWallStun : 0f;
                    }
                    break;

                case State.Stunned:
                    SetFrame(walkFrames, 0f, false);
                    if (_stateTimer <= 0f) _state = State.Walk;
                    break;

                case State.Submerged:
                    SetFrame(swimFrames, _animTime, true);
                    if (dist <= stats.surfaceRange)
                    {
                        _state = State.Rising;
                        _stateTimer = Count(riseFrames) * FrameSeconds;
                        _animTime = 0f;
                    }
                    break;

                case State.Rising:
                    SetFrame(riseFrames, _animTime, false);
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Surfaced;
                        _animTime = 0f;
                    }
                    break;

                case State.Surfaced:
                    SetFrame(walkFrames, _animTime, true);
                    if (dist > stats.submergeRange)
                    {
                        _state = State.Sinking;
                        _stateTimer = Count(riseFrames) * FrameSeconds;
                        _animTime = 0f;
                    }
                    break;

                case State.Sinking:
                    SetFrameReverse(riseFrames, _animTime);
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Submerged;
                        _animTime = 0f;
                    }
                    break;

                case State.Throwing:
                    SetFrame(attackFrames, _animTime / Mathf.Max(0.01f, stats.throwWindup) * Count(attackFrames) * FrameSeconds, false);
                    if (_stateTimer <= 0f)
                    {
                        Sound.Play(Sfx.ThrowHanjuwon, 0.8f, 0.7f); // 역귀 호리병
                        JarProjectile.Launch(new JarProjectile.Look
                        {
                            sprite = jarSprite, scale = jarScale, material = jarMaterial,
                            glowSprite = jarGlowSprite, glowColor = jarGlowColor, glowSize = jarGlowSize
                        }, rb.position, p.transform.position, stats.throwSpeed, stats.throwRange + 1f,
                                             stats.poisonDamage, stats.poisonTicks);
                        _skillCooldown = stats.throwCooldown;
                        _state = State.Walk;
                        _animTime = 0f;
                    }
                    break;
            }
        }

        protected override Vector2 DesiredVelocity(Player p)
        {
            switch (_state)
            {
                case State.ChargeWindup:
                case State.Stunned:
                case State.Rising:
                case State.Sinking:
                case State.Throwing:
                    return Vector2.zero;
                case State.Charging:
                    return _chargeDir * (stats.chargeDistance / Mathf.Max(0.05f, stats.chargeSeconds));
                default:
                    // 역귀는 호리병 사거리 조금 안쪽에서 멈춰 던진다
                    return stats.skill == EliteSkill.Throw
                        ? Navigate(stats.moveSpeed, stats.throwRange * 0.85f)
                        : base.DesiredVelocity(p);
            }
        }

        void ClearMarker()
        {
            if (_marker != null && _marker.isActiveAndEnabled)
                _marker.Hide();
            _marker = null;
        }

        static int Count(Sprite[] frames) => frames != null ? frames.Length : 0;

        void SetFrame(Sprite[] frames, float time, bool loop)
        {
            if (spriteRenderer == null || frames == null || frames.Length == 0)
                return;
            int i = Mathf.FloorToInt(time / FrameSeconds);
            i = loop ? i % frames.Length : Mathf.Clamp(i, 0, frames.Length - 1);
            spriteRenderer.sprite = frames[i];
        }

        void SetFrameReverse(Sprite[] frames, float time)
        {
            if (spriteRenderer == null || frames == null || frames.Length == 0)
                return;
            int i = Mathf.Clamp(frames.Length - 1 - Mathf.FloorToInt(time / FrameSeconds), 0, frames.Length - 1);
            spriteRenderer.sprite = frames[i];
        }
    }
}
