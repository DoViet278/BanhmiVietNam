using System.Globalization;

namespace BanhMi
{
    public static class MoneyFormat
    {
        /// <summary>Formats an amount as Vietnamese dong, e.g. 25.000đ.</summary>
        public static string Vnd(int amount)
        {
            // Swapping the separator avoids relying on a vi-VN culture being present on the device.
            return amount.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.') + "đ";
        }

        /// <summary>With a leading plus or minus, e.g. -8.000đ. Zero has no sign.</summary>
        public static string Signed(int amount) => (amount > 0 ? "+" : string.Empty) + Vnd(amount);
    }
}
