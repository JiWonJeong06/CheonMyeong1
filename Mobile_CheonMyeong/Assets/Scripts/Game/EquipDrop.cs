using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 바닥에 떨어진 장비. 플레이어가 닿으면 줍는다. 줍은 장비는 판이 끝날 때(결과 창) 가방에 들어간다.
    /// 그림 = 칸 아이콘, 뒤 빛 = 등급 색.
    /// </summary>
    public class EquipDrop : MonoBehaviour
    {
        [SerializeField] SpriteRenderer spriteRenderer;
        [Tooltip("뒤 빛 (등급 색으로 칠함)")]
        [SerializeField] SpriteRenderer glow;
        [Tooltip("이 거리 안에 들어오면 줍는다 (유닛)")]
        [SerializeField, Min(0)] float pickupRadius = 0.6f;
        [Tooltip("떨어질 때 튀어 오르는 시간 (초)")]
        [SerializeField, Min(0)] float popSeconds = 0.4f;

        Vector2 _home;
        float _pop;

        public int Slot { get; private set; }
        public int Grade { get; private set; }

        public event Action<EquipDrop> Collected;

        public void Spawn(Vector2 at, int slot, int grade, Sprite icon, Color gradeColor)
        {
            Slot = slot;
            Grade = grade;
            _home = at;
            _pop = 0f;
            transform.position = at;
            if (spriteRenderer != null && icon != null) spriteRenderer.sprite = icon;
            if (glow != null)
            {
                var dg = glow.GetComponent<DropGlow>();
                if (dg != null) dg.SetColor(gradeColor);
                else glow.color = gradeColor;
            }
            gameObject.SetActive(true);
        }

        void Update()
        {
            if (_pop < popSeconds)
            {
                _pop += Time.deltaTime;
                float t = Mathf.Clamp01(_pop / popSeconds);
                transform.position = _home + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 0.6f);
                return;
            }
            Player p = Player.Instance;
            if (p == null || p.IsDead || p.HasConfine)
                return;
            float r = pickupRadius + p.Radius;
            if (((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude <= r * r)
                Collected?.Invoke(this);
        }
    }
}
