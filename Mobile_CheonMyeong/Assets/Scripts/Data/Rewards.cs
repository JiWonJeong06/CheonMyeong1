using System.Collections.Generic;

namespace CheonMyeong
{
    /// <summary>보상 주기 (클리어 보상 · 출석). 영옥은 모두 무료 영옥으로 들어간다.</summary>
    public static class Rewards
    {
        static SaveData Save => SaveData.Current;

        // ───── 아이콘 말풍선 (2026-12-05, 설명 글은 Claude가 씀) ─────
        public static string NameOf(RewardKind k) =>
            k == RewardKind.Yeopjeon ? "엽전" : k == RewardKind.Diamond ? "영옥" : k == RewardKind.Ohsaekcheon ? "오색천" : "장비";

        public static string DescriptionOf(RewardKind k)
        {
            switch (k)
            {
                case RewardKind.Yeopjeon: return "영웅 해금 · 영력 레벨업 · 신내림 · 장비 강화에 쓰는 돈.";
                case RewardKind.Diamond: return "신령한 옥. 상점에서 오색천을 살 때 쓴다.";
                case RewardKind.Ohsaekcheon: return "오방색 천. 영력 15 · 30레벨로 올릴 때 필요하다.";
                default: return "칸(갓 · 무복 · 부적 · 짚신 · 노리개)은 무작위.";
            }
        }

        /// <summary>재화 말풍선: 「엽전 ×1,000」 + 설명</summary>
        public static InfoTip.Content Tip(RewardKind k, int amount, string extra = null)
        {
            string body = DescriptionOf(k);
            if (!string.IsNullOrEmpty(extra)) body += "\n" + extra;
            return new InfoTip.Content { title = amount > 0 ? $"{NameOf(k)} ×{amount:N0}" : NameOf(k), body = body };
        }

        /// <summary>장비 말풍선: 등급 색 이름 + 주 · 부 스탯 + 점수</summary>
        public static InfoTip.Content Tip(EquipmentConfig cfg, EquipItem item)
        {
            if (cfg == null || item == null) return null;
            var lines = new List<string>();
            var st = EquipmentRules.MainStat(cfg, item);
            lines.Add($"주  {cfg.Label(st)} {cfg.Format(st, EquipmentRules.MainValue(cfg, item))}");
            if (item.subs != null)
                foreach (var l in item.subs)
                    lines.Add($"부  {cfg.Label(l.stat)} {cfg.Format(l.stat, EquipmentRules.SubValue(cfg, item, l))}");
            lines.Add($"점수 {EquipmentRules.Score(cfg, item):N0}");
            return new InfoTip.Content
            {
                title = cfg.ItemName(item) + (item.enhance > 0 ? $" +{item.enhance}" : ""),
                titleColor = cfg.GradeColor(item.grade),
                body = string.Join("\n", lines)
            };
        }

        /// <summary>장비 n개 등급 확률 글: 「일반 60% · 희귀 30% · 영웅 10%」</summary>
        public static string GradeOdds(float[] weights, EquipmentConfig cfg)
        {
            var odds = new List<string>();
            float sum = 0f;
            if (weights != null) foreach (float w in weights) sum += UnityEngine.Mathf.Max(0f, w);
            for (int i = 0; sum > 0f && weights != null && i < weights.Length; i++)
            {
                if (weights[i] <= 0f) continue;
                var g = cfg != null ? cfg.GradeOf(i) : null;
                odds.Add($"{(g != null ? g.gradeName : i.ToString())} {weights[i] / sum * 100f:0.#}%");
            }
            return string.Join(" · ", odds);
        }

        /// <summary>짧은 이름: 「엽전 200」, 「희귀 장비」</summary>
        public static string Label(RewardItem r, EquipmentConfig cfg)
        {
            if (r == null) return "";
            switch (r.kind)
            {
                case RewardKind.Yeopjeon: return $"엽전 {r.amount:N0}";
                case RewardKind.Diamond: return $"영옥 {r.amount:N0}";
                case RewardKind.Ohsaekcheon: return $"오색천 {r.amount}";
                default:
                    var g = cfg != null ? cfg.GradeOf(r.grade) : null;
                    string name = $"{(g != null ? g.gradeName + " " : "")}장비";
                    return r.amount > 1 ? $"{name} {r.amount}" : name;
            }
        }

        /// <summary>보상 하나를 준다 (저장은 save가 참일 때). 받은 것을 글로 돌려준다.</summary>
        public static string Grant(RewardItem r, EquipmentConfig cfg, bool save = true)
        {
            if (r == null) return "";
            string text;
            switch (r.kind)
            {
                case RewardKind.Yeopjeon: Save.yeopjeon += r.amount; text = Label(r, cfg); break;
                case RewardKind.Diamond: Save.diamondFree += r.amount; text = Label(r, cfg); break;
                case RewardKind.Ohsaekcheon: Save.ohsaekcheon += r.amount; text = Label(r, cfg); break;
                default:
                    var grades = new int[r.amount];
                    for (int i = 0; i < grades.Length; i++) grades[i] = r.grade;
                    text = GiveEquipment(cfg, grades);
                    break;
            }
            if (save) Save.Save();
            return text;
        }

        /// <summary>장비를 칸 무작위로 만들어 가방에 넣는다. 가방이 차면 못 받은 수를 글에 붙인다.</summary>
        public static string GiveEquipment(EquipmentConfig cfg, IList<int> grades, List<EquipItem> got = null)
        {
            if (cfg == null || grades == null || grades.Count == 0) return "";
            var names = new List<string>();
            int missed = 0;
            foreach (int g in grades)
            {
                var item = EquipmentRules.AddRandom(cfg, g, false);
                if (item != null) { names.Add(cfg.ItemName(item)); got?.Add(item); }
                else missed++;
            }
            string text = names.Count > 0 ? string.Join(", ", names) : "";
            if (missed > 0) text += (text.Length > 0 ? " · " : "") + $"가방이 가득 차 장비 {missed}개를 못 받음 (분해하세요)";
            return text;
        }

        /// <summary>클리어 보상 (엽전 제외: 엽전은 결과 창 「획득 엽전」에 합쳐 부르는 쪽에서 준다). 저장은 부르는 쪽에서.</summary>
        public static string GrantClear(ClearReward r, EquipmentConfig cfg, List<EquipItem> got = null)
        {
            if (r == null) return "";
            var parts = new List<string>();
            if (r.ohsaekcheon > 0) { Save.ohsaekcheon += r.ohsaekcheon; parts.Add($"오색천 +{r.ohsaekcheon}"); }
            if (r.diamond > 0) { Save.diamondFree += r.diamond; parts.Add($"영옥 +{r.diamond}"); }
            string line = string.Join(" · ", parts);
            if (r.equipCount > 0 && cfg != null)
            {
                var grades = new int[r.equipCount];
                for (int i = 0; i < grades.Length; i++) grades[i] = EquipmentConfig.RollWeighted(r.equipGradeWeights);
                string eq = GiveEquipment(cfg, grades, got);
                if (eq.Length > 0) line += (line.Length > 0 ? "\n" : "") + "장비: " + eq;
            }
            return line;
        }

        /// <summary>클리어 보상 설명 (출전 확인 창): 「오색천 5 · 엽전 1,000 · 영옥 100 · 장비 4 (일반 60% · 희귀 30% · 영웅 10%)」</summary>
        public static string Describe(ClearReward r, EquipmentConfig cfg)
        {
            if (r == null) return "";
            var parts = new List<string>();
            if (r.ohsaekcheon > 0) parts.Add($"오색천 {r.ohsaekcheon}");
            if (r.yeopjeon > 0) parts.Add($"엽전 {r.yeopjeon:N0}");
            if (r.diamond > 0) parts.Add($"영옥 {r.diamond}");
            if (r.equipCount > 0)
            {
                var odds = new List<string>();
                float sum = 0f;
                if (r.equipGradeWeights != null) foreach (float w in r.equipGradeWeights) sum += UnityEngine.Mathf.Max(0f, w);
                for (int i = 0; sum > 0f && r.equipGradeWeights != null && i < r.equipGradeWeights.Length; i++)
                {
                    if (r.equipGradeWeights[i] <= 0f) continue;
                    var g = cfg != null ? cfg.GradeOf(i) : null;
                    odds.Add($"{(g != null ? g.gradeName : i.ToString())} {r.equipGradeWeights[i] / sum * 100f:0.#}%");
                }
                parts.Add($"장비 {r.equipCount}" + (odds.Count > 0 ? $" ({string.Join(" · ", odds)})" : ""));
            }
            return string.Join(" · ", parts);
        }
    }
}
