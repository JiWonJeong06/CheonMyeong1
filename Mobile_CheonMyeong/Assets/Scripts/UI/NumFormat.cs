using System.Globalization;

namespace CheonMyeong
{
    /// <summary>
    /// 큰 숫자 줄여 쓰기 (2026-12-05): 999 → 999, 1,500 → 1.5K, 22,500 → 22.5K, 220,000 → 220K, 1,500,000 → 1.5M.
    /// 100 단위 아래 소수 한 자리는 버린다 (늘 실제보다 크게 보이지 않게). 정확한 값은 말풍선으로.
    /// </summary>
    public static class NumFormat
    {
        public static string Short(long n)
        {
            if (n < 0) return "-" + Short(-n);
            if (n < 1000) return n.ToString(CultureInfo.InvariantCulture);
            if (n < 1000000) return Unit(n, 1000, "K");
            if (n < 1000000000) return Unit(n, 1000000, "M");
            return Unit(n, 1000000000, "B");
        }

        static string Unit(long n, long div, string suffix)
        {
            long whole = n / div;
            if (whole >= 100) return whole.ToString(CultureInfo.InvariantCulture) + suffix;
            long tenth = n * 10 / div % 10;
            return tenth == 0
                ? whole.ToString(CultureInfo.InvariantCulture) + suffix
                : whole.ToString(CultureInfo.InvariantCulture) + "." + tenth.ToString(CultureInfo.InvariantCulture) + suffix;
        }

        /// <summary>정확한 값 (천 단위 쉼표)</summary>
        public static string Full(long n) => n.ToString("N0", CultureInfo.InvariantCulture);
    }
}
