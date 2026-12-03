using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 캐릭터 그림을 프레임으로 직접 넘긴다 (PC 천명 PlayerAnimator와 같은 방식, Animator 없이).
    /// 대기·걷기는 반복, 공격은 정한 시간 동안 한 번, 쓰러짐은 마지막 그림에서 멈춤.
    /// 그림은 캐릭터 목록(CharacterCatalog)에서 받아 온다. 게임의 플레이어와 로비 캐릭터가 같이 쓴다.
    /// </summary>
    public class CharacterFrames : MonoBehaviour
    {
        [SerializeField] SpriteRenderer target;
        [Tooltip("대기 재생 속도 배율 (PC: 0.6)")]
        [SerializeField, Min(0.05f)] float idleSpeedScale = 0.6f;

        Sprite[] _idle, _walk, _atk, _die;
        float _idleFps = 10f, _walkFps = 10f;
        float _time;
        float _attackLeft, _attackLength;
        bool _moving, _dead;

        public SpriteRenderer Target => target;

        public void SetCharacter(CharacterCatalog.CharacterEntry c)
        {
            if (c == null) return;
            _idle = c.lobbyIdleFrames;
            _walk = c.lobbyWalkFrames != null && c.lobbyWalkFrames.Length > 0 ? c.lobbyWalkFrames : c.lobbyIdleFrames;
            _atk = c.atkFrames;
            _die = c.dieFrames;
            _idleFps = c.lobbyIdleFps * idleSpeedScale;
            _walkFps = c.lobbyWalkFps;
            _time = 0f;
            _attackLeft = 0f;
            _dead = false;
            Show(_idle, 0);
        }

        public void SetMoving(bool moving) => _moving = moving;

        /// <summary>공격 그림을 seconds 동안 한 번 재생</summary>
        public void PlayAttack(float seconds)
        {
            if (_atk == null || _atk.Length == 0) return;
            _attackLength = Mathf.Max(0.05f, seconds);
            _attackLeft = _attackLength;
        }

        public void SetDead()
        {
            _dead = true;
            _time = 0f;
        }

        void Update()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            _time += dt;
            if (_dead)
            {
                if (_die != null && _die.Length > 0)
                    Show(_die, Mathf.Min(_die.Length - 1, Mathf.FloorToInt(_time * 6f)));
                return;
            }
            if (_attackLeft > 0f)
            {
                _attackLeft -= dt;
                float t = 1f - Mathf.Clamp01(_attackLeft / _attackLength);
                Show(_atk, Mathf.Min(_atk.Length - 1, Mathf.FloorToInt(t * _atk.Length)));
                return;
            }
            if (_moving) Show(_walk, Mathf.FloorToInt(_time * _walkFps));
            else Show(_idle, Mathf.FloorToInt(_time * _idleFps));
        }

        void Show(Sprite[] frames, int i)
        {
            if (frames == null || frames.Length == 0 || target == null) return;
            target.sprite = frames[((i % frames.Length) + frames.Length) % frames.Length];
        }
    }
}
