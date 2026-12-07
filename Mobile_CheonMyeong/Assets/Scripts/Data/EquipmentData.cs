using System;
using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>부 스탯 한 줄 (강화로 오른 횟수 포함)</summary>
    [Serializable]
    public class EquipSubLine
    {
        public EquipStat stat;
        public int ups;
    }

    /// <summary>가방 안 장비 하나 (save.json). 값은 EquipmentConfig 표 + 강화 횟수로 계산한다.</summary>
    [Serializable]
    public class EquipItem
    {
        public int id;
        /// <summary>EquipSlot 번호</summary>
        public int slot;
        /// <summary>0 일반 · 1 희귀 · 2 영웅 · 3 전설 · 4 초월</summary>
        public int grade;
        public int enhance;
        /// <summary>주 스탯이 강화로 오른 횟수</summary>
        public int mainUps;
        public List<EquipSubLine> subs = new List<EquipSubLine>();
        public bool locked;
        /// <summary>장착한 캐릭터 id (없으면 빈 글)</summary>
        public string owner = "";
        /// <summary>강화에 쓴 엽전 (분해 때 일부 돌려줌)</summary>
        public int spent;

        public bool IsEquipped => !string.IsNullOrEmpty(owner);
    }

    /// <summary>장착한 장비 스탯 합</summary>
    public struct EquipTotals
    {
        public float health, attack, defense, attackSpeed, moveSpeed, critChance, critDamage, regen;

        public void Add(EquipStat s, float v)
        {
            switch (s)
            {
                case EquipStat.Health: health += v; break;
                case EquipStat.Attack: attack += v; break;
                case EquipStat.Defense: defense += v; break;
                case EquipStat.AttackSpeed: attackSpeed += v; break;
                case EquipStat.MoveSpeed: moveSpeed += v; break;
                case EquipStat.CritChance: critChance += v; break;
                case EquipStat.CritDamage: critDamage += v; break;
                case EquipStat.Regen: regen += v; break;
            }
        }
    }

    /// <summary>
    /// 장비 규칙: 만들기 · 장착 · 강화 · 합성 · 분해 · 잠금 · 스탯 합. 값은 EquipmentConfig, 기록은 SaveData.
    /// </summary>
    public static class EquipmentRules
    {
        static SaveData Save => SaveData.Current;

        public static float MainValue(EquipmentConfig cfg, EquipItem item)
        {
            var s = cfg.SlotOf(item.slot);
            if (s == null) return 0f;
            int g = Mathf.Clamp(item.grade, 0, 4);
            float v = s.mainValues != null && g < s.mainValues.Length ? s.mainValues[g] : 0f;
            float step = s.mainSteps != null && g < s.mainSteps.Length ? s.mainSteps[g] : 0f;
            return v + step * item.mainUps;
        }

        public static float SubValue(EquipmentConfig cfg, EquipItem item, EquipSubLine line)
        {
            var d = cfg.SubOf(line.stat);
            if (d == null) return 0f;
            int g = Mathf.Clamp(item.grade, 0, 4);
            float v = d.values != null && g < d.values.Length ? d.values[g] : 0f;
            float step = d.steps != null && g < d.steps.Length ? d.steps[g] : 0f;
            return v + step * line.ups;
        }

        /// <summary>강화로 주 스탯에 오른 양 (0이면 안 오름)</summary>
        public static float MainGain(EquipmentConfig cfg, EquipItem item)
        {
            var s = cfg.SlotOf(item.slot);
            if (s == null || item.mainUps <= 0) return 0f;
            int g = Mathf.Clamp(item.grade, 0, 4);
            return (s.mainSteps != null && g < s.mainSteps.Length ? s.mainSteps[g] : 0f) * item.mainUps;
        }

        /// <summary>강화로 이 부 스탯 줄에 오른 양 (0이면 안 오름)</summary>
        public static float SubGain(EquipmentConfig cfg, EquipItem item, EquipSubLine line)
        {
            var d = cfg.SubOf(line.stat);
            if (d == null || line.ups <= 0) return 0f;
            int g = Mathf.Clamp(item.grade, 0, 4);
            return (d.steps != null && g < d.steps.Length ? d.steps[g] : 0f) * line.ups;
        }

        /// <summary>장비 점수 = 주 스탯 + 부 스탯 각각 (값 × 스탯별 가중치) 합 ÷ 10, 정수 반올림. 영웅 전투력과는 따로 (장비끼리 비교용, 2026-12-05)</summary>
        public static int Score(EquipmentConfig cfg, EquipItem item)
        {
            if (cfg == null || item == null) return 0;
            float p = MainValue(cfg, item) * cfg.PowerWeight(MainStat(cfg, item));
            if (item.subs != null)
                foreach (var l in item.subs)
                    p += SubValue(cfg, item, l) * cfg.PowerWeight(l.stat);
            return Mathf.RoundToInt(p / 10f);
        }

        public static EquipStat MainStat(EquipmentConfig cfg, EquipItem item)
        {
            var s = cfg.SlotOf(item.slot);
            return s != null ? s.mainStat : EquipStat.Health;
        }

        /// <summary>그 캐릭터가 낀 장비 스탯 합</summary>
        public static EquipTotals TotalsOf(EquipmentConfig cfg, string characterId)
        {
            var t = new EquipTotals();
            if (cfg == null || string.IsNullOrEmpty(characterId)) return t;
            foreach (var it in Save.equipment)
            {
                if (it == null || it.owner != characterId) continue;
                t.Add(MainStat(cfg, it), MainValue(cfg, it));
                foreach (var l in it.subs) t.Add(l.stat, SubValue(cfg, it, l));
            }
            return t;
        }

        public static EquipItem Equipped(string characterId, int slot)
        {
            foreach (var it in Save.equipment)
                if (it != null && it.owner == characterId && it.slot == slot) return it;
            return null;
        }

        public static EquipItem Find(int id)
        {
            foreach (var it in Save.equipment)
                if (it != null && it.id == id) return it;
            return null;
        }

        public static bool BagFull(EquipmentConfig cfg, int extra = 0) => cfg != null && Save.equipment.Count + extra >= cfg.bagSize;

        /// <summary>새 장비 (0강, 부 스탯은 후보에서 서로 다르게 뽑음). 가방에 넣지는 않는다.</summary>
        public static EquipItem Create(EquipmentConfig cfg, int slot, int grade)
        {
            var item = new EquipItem { slot = slot, grade = Mathf.Clamp(grade, 0, Mathf.Max(0, cfg.GradeCount - 1)) };
            RollSubs(cfg, item);
            return item;
        }

        static void RollSubs(EquipmentConfig cfg, EquipItem item)
        {
            item.subs.Clear();
            var g = cfg.GradeOf(item.grade);
            int n = g != null ? g.subCount : 0;
            var pool = new List<EquipStat>();
            foreach (var d in cfg.subStats)
                if (d != null && !pool.Contains(d.stat)) pool.Add(d.stat);
            for (int i = 0; i < n && pool.Count > 0; i++)
            {
                int k = UnityEngine.Random.Range(0, pool.Count);
                item.subs.Add(new EquipSubLine { stat = pool[k] });
                pool.RemoveAt(k);
            }
        }

        /// <summary>가방에 넣는다 (가득 차면 false)</summary>
        public static bool Add(EquipmentConfig cfg, EquipItem item, bool save = true)
        {
            if (BagFull(cfg)) return false;
            item.id = ++Save.nextEquipId;
            Save.equipment.Add(item);
            if (save) Save.Save();
            return true;
        }

        /// <summary>칸 · 등급 무작위 장비를 만들어 가방에 넣는다</summary>
        public static EquipItem AddRandom(EquipmentConfig cfg, int grade, bool save = true)
        {
            int slot = UnityEngine.Random.Range(0, Mathf.Max(1, cfg.slots.Length));
            var item = Create(cfg, slot, grade);
            return Add(cfg, item, save) ? item : null;
        }

        /// <summary>그 캐릭터에게 낀다 (같은 칸에 있던 장비는 가방으로, 다른 캐릭터가 끼고 있었으면 뺀다)</summary>
        public static void Equip(EquipItem item, string characterId)
        {
            if (item == null || string.IsNullOrEmpty(characterId)) return;
            var old = Equipped(characterId, item.slot);
            if (old != null && old != item) old.owner = "";
            item.owner = characterId;
            Save.Save();
        }

        public static void Unequip(EquipItem item)
        {
            if (item == null) return;
            item.owner = "";
            Save.Save();
        }

        public static void ToggleLock(EquipItem item)
        {
            if (item == null) return;
            item.locked = !item.locked;
            Save.Save();
        }

        /// <summary>
        /// 부 스탯 줄이 등급 줄 수보다 많은 장비를 맞춘다 (2026-12-05: 초월 5줄 → 4줄, 이미 가진 것도).
        /// 넘치는 줄은 뒤에서부터 지우고, 그 줄에 쌓인 강화는 남은 줄에 무작위로 옮겨 강화 수를 지킨다. 바뀌면 저장.
        /// </summary>
        public static void FixSubCounts(EquipmentConfig cfg)
        {
            if (cfg == null || Save == null || Save.equipment == null) return;
            bool changed = false;
            foreach (var it in Save.equipment)
            {
                if (it == null || it.subs == null) continue;
                var g = cfg.GradeOf(it.grade);
                int max = g != null ? g.subCount : it.subs.Count;
                while (it.subs.Count > max)
                {
                    var last = it.subs[it.subs.Count - 1];
                    it.subs.RemoveAt(it.subs.Count - 1);
                    for (int k = 0; k < last.ups && it.subs.Count > 0; k++)
                        it.subs[UnityEngine.Random.Range(0, it.subs.Count)].ups++;
                    changed = true;
                }
            }
            if (changed) Save.Save();
        }

        /// <summary>
        /// 강화 1번: 엽전을 쓰고 주 스탯은 항상 오르고, 부 스탯 줄 중 하나가 무작위로 오른다 (2026-12-05 사용자 결정).
        /// 오른 부 스탯 줄 번호를 돌려준다 (부 스탯이 없으면 -1). 못 하면 null.
        /// </summary>
        public static int? Enhance(EquipmentConfig cfg, EquipItem item)
        {
            if (item == null || item.enhance >= cfg.maxEnhance) return null;
            int cost = cfg.EnhanceCost(item.enhance + 1);
            if (!Save.TrySpend(cost)) return null;
            item.enhance++;
            item.spent += cost;
            item.mainUps++;
            int line = item.subs.Count > 0 ? UnityEngine.Random.Range(0, item.subs.Count) : -1;
            if (line >= 0) item.subs[line].ups++;
            Save.Save();
            return line;
        }

        public static int DismantleValue(EquipmentConfig cfg, EquipItem item)
        {
            var g = cfg.GradeOf(item.grade);
            return (g != null ? g.dismantleYeopjeon : 0) + Mathf.FloorToInt(item.spent * cfg.dismantleRefund);
        }

        public static bool CanDismantle(EquipItem item) => item != null && !item.locked && !item.IsEquipped;

        /// <summary>분해: 엽전을 받고 가방에서 뺀다</summary>
        public static int Dismantle(EquipmentConfig cfg, EquipItem item)
        {
            if (!CanDismantle(item)) return 0;
            int value = DismantleValue(cfg, item);
            Save.equipment.Remove(item);
            Save.yeopjeon += value;
            Save.Save();
            return value;
        }

        // ───── 합성 ─────

        /// <summary>합성 재료가 될 수 있나 (잠금 · 장착 중이면 안 됨, 마지막 등급 안 됨)</summary>
        public static bool CanBeMaterial(EquipmentConfig cfg, EquipItem item) =>
            item != null && !item.locked && !item.IsEquipped && item.enhance >= cfg.synthMinEnhance && item.grade < cfg.GradeCount - 1;

        /// <summary>그 등급 합성의 실패 보너스 (확률)</summary>
        public static float FailBonus(EquipmentConfig cfg, int grade) => Save.SynthFails(grade) * cfg.synthFailBonus;

        public static float SuccessRate(EquipmentConfig cfg, int grade)
        {
            var g = cfg.GradeOf(grade);
            return Mathf.Clamp01((g != null ? g.synthRate : 0f) + FailBonus(cfg, grade));
        }

        public enum SynthResult { NotAllowed, NoMoney, Failed, Success }

        /// <summary>합성: 성공하면 재료 3개가 사라지고 한 등급 위 장비(0강, 부 스탯 새로) 1개. 실패하면 엽전만 잃고 보너스 +.</summary>
        public static SynthResult Synthesize(EquipmentConfig cfg, IList<EquipItem> mats, out EquipItem result)
        {
            result = null;
            if (mats == null || mats.Count != cfg.synthCount) return SynthResult.NotAllowed;
            var first = mats[0];
            for (int i = 0; i < mats.Count; i++)
            {
                var m = mats[i];
                if (!CanBeMaterial(cfg, m) || m.slot != first.slot || m.grade != first.grade) return SynthResult.NotAllowed;
                for (int j = 0; j < i; j++) if (mats[j] == m) return SynthResult.NotAllowed;
            }
            int grade = first.grade;
            var g = cfg.GradeOf(grade);
            int cost = g != null ? g.synthCost : 0;
            if (Save.yeopjeon < cost) return SynthResult.NoMoney;
            float rate = SuccessRate(cfg, grade);
            Save.yeopjeon -= cost;
            if (UnityEngine.Random.value >= rate)
            {
                Save.SetSynthFails(grade, Save.SynthFails(grade) + 1);
                Save.Save();
                return SynthResult.Failed;
            }
            foreach (var m in mats) Save.equipment.Remove(m);
            Save.SetSynthFails(grade, 0);
            result = Create(cfg, first.slot, grade + 1);
            result.id = ++Save.nextEquipId;
            Save.equipment.Add(result);
            Save.Save();
            return SynthResult.Success;
        }

        /// <summary>가방 정렬: 등급 높은 순 → 칸 → 강화 높은 순 → 먼저 얻은 순</summary>
        public static int Compare(EquipItem a, EquipItem b)
        {
            int c = b.grade.CompareTo(a.grade);
            if (c != 0) return c;
            c = a.slot.CompareTo(b.slot);
            if (c != 0) return c;
            c = b.enhance.CompareTo(a.enhance);
            return c != 0 ? c : a.id.CompareTo(b.id);
        }
    }
}
