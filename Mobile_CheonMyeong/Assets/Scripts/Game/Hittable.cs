using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 플레이어가 노리고 때릴 수 있는 것 (원귀·보스) 의 공통 부분.
    /// </summary>
    public abstract class Hittable : MonoBehaviour
    {
        public static readonly List<Hittable> All = new List<Hittable>();

        /// <summary>정신병 결계 중: 결계 밖 원귀를 멈추고 맞지 않게 한다</summary>
        public static bool RealmActive;

        public abstract float Radius { get; }
        public abstract bool IsDying { get; }
        /// <summary>원거리 공격이 노리지 못함 (물귀신 잠김)</summary>
        public virtual bool HiddenFromRanged => false;
        /// <summary>결계 안에 있어 결계가 열려 있어도 싸울 수 있음</summary>
        public virtual bool InRealm => false;
        public abstract void TakeDamage(float amount);

        /// <summary>남은 체력 비율 (0~1)</summary>
        public abstract float HealthRatio { get; }

        /// <summary>플레이어 고유 패시브가 쓰는 기록 (한주원: 맞힌 횟수 · 낙인 끝나는 시각). 다시 나올 때 지운다.</summary>
        [System.NonSerialized] public int passiveHits;
        [System.NonSerialized] public float passiveMarkUntil = -1f;
        /// <summary>신통력이 건 「받는 피해 +비율」 (한주원 결박부 각성)과 끝나는 시각</summary>
        [System.NonSerialized] public float damageTakenBonus;
        [System.NonSerialized] public float damageTakenBonusUntil = -1f;

        protected void ResetPassiveMarks()
        {
            passiveHits = 0;
            passiveMarkUntil = -1f;
            damageTakenBonus = 0f;
            damageTakenBonusUntil = -1f;
        }

        /// <summary>지금 받는 피해 배율 (신통력 표식)</summary>
        public float DamageTakenMultiplier => Time.time < damageTakenBonusUntil ? 1f + damageTakenBonus : 1f;

        /// <summary>지금 체력 (적장 사냥이 가장 센 원귀를 고를 때)</summary>
        public abstract float CurrentHealth { get; }

        /// <summary>표시용 색 (한주원 낙인 등). on = false면 원래 색으로.</summary>
        public virtual void SetTint(bool on, Color tint) { }

        /// <summary>보스는 기절·묶기·멈춤 대신 같은 시간 동안 이만큼 느려진다 (SintongCatalog에서 정함)</summary>
        public static float BossControlSlow = 0.3f;

        /// <summary>기절: 움직이지도 공격하지도 못함</summary>
        public virtual void Stun(float seconds) { }
        /// <summary>묶기·멈춤: 움직이지 못함</summary>
        public virtual void Root(float seconds) { }
        /// <summary>느려짐: 이동 속도 -ratio (여러 개면 센 것)</summary>
        public virtual void Slow(float ratio, float seconds) { }

        /// <summary>지금 맞을 수 있는지</summary>
        public bool CanBeHit => !IsDying && (!RealmActive || InRealm);

        protected virtual void OnEnable() { All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }

        /// <summary>노림 우선 등급: 보스 2 · 중형 1 · 일반 0 (높을수록 먼저 노림)</summary>
        public virtual int TargetPriority => 0;

        /// <summary>
        /// center에서 maxDistance 안에서 노릴 대상: 우선 등급이 높은 것, 같으면 가장 가까운 것. 없으면 null.
        /// </summary>
        public static Hittable FindBest(Vector2 center, float maxDistance, bool ranged = false)
        {
            Hittable best = null;
            int bestPri = int.MinValue;
            float bestSq = float.MaxValue;
            for (int i = 0; i < All.Count; i++)
            {
                Hittable h = All[i];
                if (!h.CanBeHit || (ranged && h.HiddenFromRanged))
                    continue;
                float reach = maxDistance + h.Radius;
                float sq = ((Vector2)h.transform.position - center).sqrMagnitude;
                if (sq > reach * reach)
                    continue;
                int pri = h.TargetPriority;
                if (pri > bestPri || (pri == bestPri && sq < bestSq))
                {
                    bestPri = pri;
                    bestSq = sq;
                    best = h;
                }
            }
            return best;
        }

        /// <summary>center에서 maxDistance 안의 가장 가까운 대상. 없으면 null.</summary>
        public static Hittable FindNearest(Vector2 center, float maxDistance, bool ranged = false)
        {
            Hittable best = null;
            float bestSq = float.MaxValue;
            for (int i = 0; i < All.Count; i++)
            {
                Hittable h = All[i];
                if (!h.CanBeHit || (ranged && h.HiddenFromRanged))
                    continue;
                float reach = maxDistance + h.Radius;
                float sq = ((Vector2)h.transform.position - center).sqrMagnitude;
                if (sq <= reach * reach && sq < bestSq)
                {
                    bestSq = sq;
                    best = h;
                }
            }
            return best;
        }
    }
}
