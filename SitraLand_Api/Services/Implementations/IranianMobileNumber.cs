namespace SitraLand_Api.Services.Implementations
{
    internal static class IranianMobileNumber
    {
        public static string? Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;

            var input = value.Trim();
            var chars = input.Select(ch =>
            {
                var digit = ch switch
                {
                    >= '۰' and <= '۹' => '0' + ch - '۰',
                    >= '٠' and <= '٩' => '0' + ch - '٠',
                    _ => (int)ch
                };
                return (char)digit;
            }).ToArray();

            var normalized = new string(chars).Replace(" ", "").Replace("-", "")
                .Replace("(", "").Replace(")", "");
            if (normalized.StartsWith("+", StringComparison.Ordinal))
                normalized = normalized[1..];

            if (normalized.StartsWith("00989", StringComparison.Ordinal) && normalized.Length == 14)
                normalized = "0" + normalized[4..];
            else if (normalized.StartsWith("989", StringComparison.Ordinal) && normalized.Length == 12)
                normalized = "0" + normalized[2..];
            else if (normalized.Length == 10 && normalized.StartsWith("9", StringComparison.Ordinal))
                normalized = "0" + normalized;

            return normalized.Length == 11 &&
                   normalized.StartsWith("09", StringComparison.Ordinal) &&
                   normalized.All(char.IsAsciiDigit)
                ? normalized
                : null;
        }
    }
}
