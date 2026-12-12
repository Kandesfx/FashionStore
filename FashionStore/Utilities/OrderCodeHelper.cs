using System;
using System.Configuration;
using System.Globalization;
using System.Text;

namespace FashionStore.Utilities
{
    public static class OrderCodeHelper
    {
        private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        private static readonly int[] CharToVal = new int[128];

        private const uint K1 = 0x5A3C96E7u;
        private const uint K2 = 0xC47B2D19u;
        private const uint M1 = 0x9E3779B1u;
        private const uint M2 = 0x85EBCA6Bu;
        private static readonly uint M1Inv;
        private static readonly uint M2Inv;

        static OrderCodeHelper()
        {
            for (int i = 0; i < CharToVal.Length; i++)
            {
                CharToVal[i] = -1;
            }
            for (int i = 0; i < Alphabet.Length; i++)
            {
                CharToVal[Alphabet[i]] = i;
            }

            M1Inv = ModInverse32(M1);
            M2Inv = ModInverse32(M2);
        }

        public static string GetDefaultPrefix()
        {
            var prefix = (ConfigurationManager.AppSettings["SePay:OrderPrefix"] ?? "FS").Trim().ToUpperInvariant();
            return string.IsNullOrEmpty(prefix) ? "FS" : prefix;
        }

        public static string FormatOrderCode(int orderId, string prefix = null)
        {
            var p = NormalizePrefix(prefix);
            if (orderId <= 0)
            {
                return $"{p}00000000";
            }

            uint mixed = Encode32((uint)orderId);
            byte chk = ComputeChecksum8(mixed);
            ulong packed = ((ulong)mixed << 8) | chk;
            return p + EncodeBase32(packed, 8);
        }

        public static string GenerateSePayTransferContent(int orderId, decimal amount, string prefix = null)
        {
            var p = NormalizePrefix(prefix);
            var baseCode = FormatOrderCode(orderId, p);
            var amountVnd = (long)Math.Round(Math.Max(0m, amount), MidpointRounding.AwayFromZero);

            ulong h = 0xCBF29CE484222325UL;
            h = Mix64(h ^ (ulong)(uint)orderId);
            h = Mix64(h ^ (ulong)amountVnd);
            h = Mix64(h ^ 0x46535F5345504159UL);
            uint tag30 = (uint)(h & 0x3FFFFFFFUL);
            string tag = EncodeBase32(tag30, 6);

            return baseCode + tag;
        }

        public static bool TryDecodeOrderId(string rawCode, out int orderId, string prefix = null)
        {
            orderId = 0;
            if (string.IsNullOrWhiteSpace(rawCode))
            {
                return false;
            }

            var cleaned = rawCode.Trim().ToUpperInvariant().Replace("#", "").Replace(" ", "");
            var p = NormalizePrefix(prefix);

            string suffix = cleaned;
            bool hasPrefix = false;
            if (!string.IsNullOrEmpty(p) && cleaned.StartsWith(p, StringComparison.Ordinal))
            {
                suffix = cleaned.Substring(p.Length);
                hasPrefix = true;
            }

            if (suffix.Length >= 8 && (hasPrefix || suffix.Length == 8 || suffix.Length == 14))
            {
                var body = suffix.Substring(0, 8);
                if (TryDecodeBase32(body, out ulong packed))
                {
                    uint mixed = (uint)(packed >> 8);
                    byte chk = (byte)(packed & 0xFFUL);
                    if (chk == ComputeChecksum8(mixed))
                    {
                        uint decoded = Decode32(mixed);
                        if (decoded > 0 && decoded <= 100_000_000u)
                        {
                            orderId = (int)decoded;
                            return true;
                        }
                    }
                }
            }

            // Backward compatibility for legacy numeric order codes (e.g. FS000012 or 12)
            if (suffix.Length > 0 && suffix.Length <= 10 && IsAllDigits(suffix) &&
                int.TryParse(suffix, NumberStyles.None, CultureInfo.InvariantCulture, out int legacyId) &&
                legacyId > 0)
            {
                orderId = legacyId;
                return true;
            }

            return false;
        }

        private static string NormalizePrefix(string prefix)
        {
            if (string.IsNullOrWhiteSpace(prefix))
            {
                return GetDefaultPrefix();
            }
            return prefix.Trim().ToUpperInvariant();
        }

        private static uint Encode32(uint id)
        {
            uint x = id ^ K1;
            x = unchecked(x * M1);
            x ^= x >> 16;
            x = unchecked(x * M2);
            x ^= x >> 15;
            x ^= K2;
            return x;
        }

        private static uint Decode32(uint mixed)
        {
            uint x = mixed ^ K2;
            x ^= x >> 15;
            x ^= x >> 30;
            x = unchecked(x * M2Inv);
            x ^= x >> 16;
            x = unchecked(x * M1Inv);
            x ^= K1;
            return x;
        }

        private static byte ComputeChecksum8(uint x)
        {
            uint folded = x ^ (x >> 8) ^ (x >> 16) ^ (x >> 24);
            return (byte)(unchecked((folded * 0x5Du) + 0xA7u) & 0xFFu);
        }

        private static uint ModInverse32(uint a)
        {
            uint inv = a;
            for (int i = 0; i < 5; i++)
            {
                inv = unchecked(inv * (2u - (a * inv)));
            }
            return inv;
        }

        private static ulong Mix64(ulong z)
        {
            z = unchecked((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL);
            z = unchecked((z ^ (z >> 27)) * 0x94D049BB133111EBUL);
            return z ^ (z >> 31);
        }

        private static string EncodeBase32(ulong value, int length)
        {
            var chars = new char[length];
            for (int i = length - 1; i >= 0; i--)
            {
                chars[i] = Alphabet[(int)(value & 31UL)];
                value >>= 5;
            }
            return new string(chars);
        }

        private static bool TryDecodeBase32(string text, out ulong value)
        {
            value = 0;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= CharToVal.Length || CharToVal[c] < 0)
                {
                    return false;
                }
                value = (value << 5) | (uint)CharToVal[c];
            }
            return true;
        }

        private static bool IsAllDigits(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] < '0' || s[i] > '9')
                {
                    return false;
                }
            }
            return true;
        }
    }
}
