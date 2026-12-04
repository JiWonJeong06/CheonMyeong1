using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 원귀·보스는 통과하고 플레이어만 막는 충돌체 (물 웅덩이 등). 충돌체와 같은 오브젝트에 붙인다.
    /// 달밤 맵에서는 Collision 타일맵(연못 + 맵 테두리)에 붙어 있다. 맵 밖으로는 MapArea 범위가 막는다.
    /// 원귀 길찾기(EnemyNavigator)도 이 칸을 막힌 곳으로 보지 않는다.
    /// </summary>
    public class GhostPassable : MonoBehaviour
    {
        static readonly List<Collider2D> All = new List<Collider2D>();
        readonly List<Collider2D> _mine = new List<Collider2D>();

        void OnEnable()
        {
            GetComponents(_mine);
            foreach (var c in _mine)
            {
                if (!All.Contains(c)) All.Add(c);
                // 이미 나와 있는 원귀·보스도 통과하게
                foreach (var h in Hittable.All)
                    if (h != null) IgnoreWith(h.GetComponent<Collider2D>(), c);
            }
        }

        void OnDisable()
        {
            foreach (var c in _mine) All.Remove(c);
        }

        static void IgnoreWith(Collider2D ghost, Collider2D c)
        {
            if (ghost != null && c != null) Physics2D.IgnoreCollision(ghost, c, true);
        }

        /// <summary>원귀·보스가 나올 때 부른다 (껐다 켜면 무시 설정이 풀리므로 매번)</summary>
        public static void PassThrough(Collider2D ghost)
        {
            if (ghost == null) return;
            for (int i = 0; i < All.Count; i++) IgnoreWith(ghost, All[i]);
        }

        public static bool Contains(Collider2D c) => All.Contains(c);
    }
}
