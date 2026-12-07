using System.Text;

namespace CheonMyeong
{
    /// <summary>
    /// 영웅 상세 수치 말풍선 (2026-12-05). 영력 레벨 + 장착 장비까지 반영한, 판을 시작할 때의 값.
    /// 신통력 · 신내림 · 패시브는 판 안에서 붙으므로 여기에는 없다.
    /// </summary>
    public static class HeroDetail
    {
        public static InfoTip.Content PowerTip(int power) => new InfoTip.Content
        {
            title = $"전투력 {NumFormat.Full(power)}",
            body = "영력 레벨과 장착한 장비로 오른다.\n(1레벨 · 장비 없음 = 1,500)"
        };

        public static InfoTip.Content Tip(CharacterCatalog catalog, CharacterCatalog.CharacterEntry c)
        {
            if (catalog == null || c == null || c.stats == null) return null;
            var s = c.stats;
            var v = catalog.StatsOf(c);
            var eq = catalog.EquipOf(c);
            float reduce = 1f - 100f / (100f + v.defense);
            var b = new StringBuilder();
            b.Append($"체력  {v.maxHealth:N0}\n");
            b.Append($"공격력  {v.attackPower:N0}\n");
            b.Append($"초당 공격  {v.attacksPerSecond:0.##}회\n");
            b.Append($"방어력  {v.defense:0.#}  (받는 피해 -{reduce * 100f:0.#}%)\n");
            b.Append($"이동 속도  {s.moveSpeed * (1f + eq.moveSpeed):0.##}\n");
            b.Append($"사거리  {s.attackRange:0.##}칸\n");
            b.Append($"치명타 확률  {UnityEngine.Mathf.Clamp01(s.critChance + eq.critChance) * 100f:0.#}%\n");
            b.Append($"치명타 피해  {(s.critMultiplier + eq.critDamage) * 100f:0.#}%\n");
            b.Append($"체력 재생  초당 {eq.regen:0.##}\n");
            b.Append($"줍는 거리  {s.pickupRadius:0.##}칸");
            return new InfoTip.Content { title = $"{c.displayName} 상세 수치 · 영력 Lv.{v.level}", body = b.ToString() };
        }
    }
}
