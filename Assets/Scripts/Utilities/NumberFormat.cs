using System.Globalization;

namespace MudRider.Utilities
{
    /// <summary>
    /// Culture-invariant number formatting for UI. Using the raw <c>ToString("N0")</c> picks up the device
    /// locale, which on some regions (e.g. India) groups digits as 1,00,00,000 instead of 10,000,000. All
    /// player-facing numbers go through here so they read the same on every device.
    /// </summary>
    public static class NumberFormat
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Exact value with thousands separators, e.g. 10,000,000. Use for prices and costs.</summary>
        public static string Grouped(int value) => value.ToString("N0", Inv);

        /// <summary>
        /// Compact value for tight spaces such as the coin counter: 1,234 then 12.3K, 1.2M, 3.4B.
        /// Keeps exact digits below 100,000 so normal balances read precisely.
        /// </summary>
        public static string Compact(long value)
        {
            if (value < 0) return "-" + Compact(-value);
            if (value >= 1_000_000_000L) return (value / 1_000_000_000d).ToString("0.#", Inv) + "B";
            if (value >= 1_000_000L) return (value / 1_000_000d).ToString("0.#", Inv) + "M";
            if (value >= 100_000L) return (value / 1_000d).ToString("0.#", Inv) + "K";
            return value.ToString("N0", Inv);
        }
    }
}
