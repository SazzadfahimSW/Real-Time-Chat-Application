using System.Text;
using MongoDB.Bson;

namespace UserRegistration.Services
{
    public static class Cursor
    {
        private const string Version = "v1";

        public static string Encode(DateTime sentAt, string id) =>
            ToBase64Url(Encoding.UTF8.GetBytes($"{Version}|{sentAt.Ticks}|{id}"));

        public static bool TryDecode(string? cursor, out DateTime sentAt, out string id)
        {
            sentAt = default;
            id = string.Empty;

            if (string.IsNullOrWhiteSpace(cursor)) return false;

            string decoded;

            try
            {
                decoded = Encoding.UTF8.GetString(FromBase64Url(cursor));
            }
            catch (FormatException)
            {
                return false;
            }

            var parts = decoded.Split('|');

            if (parts.Length != 3) return false;
            if (parts[0] != Version) return false;
            if (!long.TryParse(parts[1], out var ticks)) return false;
            if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks) return false;
            if (!ObjectId.TryParse(parts[2], out _)) return false;

            sentAt = new DateTime(ticks, DateTimeKind.Utc);
            id = parts[2];

            return true;
        }

        private static string ToBase64Url(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static byte[] FromBase64Url(string value)
        {
            var s = value.Replace('-', '+').Replace('_', '/');

            return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
        }
    }
}