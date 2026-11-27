using System;
using System.Globalization;
using UnityEngine;

namespace AstroCore.Core
{
    /// <summary>
    /// Idle oyunlar için sıfır çöp bellek (GC-free) üreten büyük sayı yapısı.
    /// Sayıları (Mantissa * 10^Exponent) biçiminde tutar; int/double taşma sınırına takılmaz
    /// ve 1.25K, 4.80M, 2.10B, 15.4aa gibi okunaklı biçimlere dönüştürür.
    /// </summary>
    [Serializable]
    public struct BigNumber : IEquatable<BigNumber>, IComparable<BigNumber>, IComparable
    {
        private static readonly string[] StandardSuffixes =
        {
            "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc"
        };

        private const double Epsilon = 1e-12;
        private const int MaxExponentDelta = 16;

        [SerializeField] private double mantissa;
        [SerializeField] private int exponent;

        public double Mantissa => mantissa;
        public int Exponent => exponent;

        public static readonly BigNumber Zero = new BigNumber(0d, 0);
        public static readonly BigNumber One = new BigNumber(1d, 0);

        public bool IsZero => Math.Abs(mantissa) < Epsilon;

        public BigNumber(double value)
        {
            mantissa = value;
            exponent = 0;
            Normalize();
        }

        public BigNumber(double mantissa, int exponent)
        {
            this.mantissa = mantissa;
            this.exponent = exponent;
            Normalize();
        }

        private void Normalize()
        {
            if (double.IsNaN(mantissa) || double.IsInfinity(mantissa) || Math.Abs(mantissa) < Epsilon)
            {
                mantissa = 0d;
                exponent = 0;
                return;
            }

            double abs = Math.Abs(mantissa);
            if (abs >= 1d && abs < 10d)
            {
                return;
            }

            int shift = (int)Math.Floor(Math.Log10(abs));
            mantissa /= Math.Pow(10d, shift);
            exponent += shift;

            // Kayan nokta yuvarlama sınırlarını temizle (örn: 9.999999999999999 -> 10)
            abs = Math.Abs(mantissa);
            if (abs >= 10d)
            {
                mantissa /= 10d;
                exponent += 1;
            }
            else if (abs < 1d && abs > 0d)
            {
                mantissa *= 10d;
                exponent -= 1;
            }
        }

        public double ToDouble()
        {
            if (IsZero) return 0d;
            if (exponent > 307) return mantissa > 0 ? double.PositiveInfinity : double.NegativeInfinity;
            if (exponent < -307) return 0d;
            return mantissa * Math.Pow(10d, exponent);
        }

        public static BigNumber Pow(BigNumber value, int power)
        {
            if (power == 0) return One;
            if (value.IsZero) return Zero;
            if (power < 0) return One / Pow(value, -power);

            double log10 = Math.Log10(Math.Abs(value.mantissa)) + value.exponent;
            double totalLog = log10 * power;
            int newExp = (int)Math.Floor(totalLog);
            double newMantissa = Math.Pow(10d, totalLog - newExp);
            if (value.mantissa < 0 && (power % 2 != 0))
            {
                newMantissa = -newMantissa;
            }
            return new BigNumber(newMantissa, newExp);
        }

        public static BigNumber Pow(double baseValue, int power)
        {
            return Pow(new BigNumber(baseValue), power);
        }

        public static BigNumber Min(BigNumber a, BigNumber b) => a <= b ? a : b;
        public static BigNumber Max(BigNumber a, BigNumber b) => a >= b ? a : b;

        public BigNumber Floor()
        {
            if (IsZero || exponent < 0) return mantissa < 0 ? new BigNumber(-1d) : Zero;
            if (exponent >= 15) return this;
            return new BigNumber(Math.Floor(ToDouble() + 1e-9d));
        }

        /// <summary>
        /// Mobil HUD üzerinde gösterilecek kısa metin formatı (Örn: "850", "1.25K", "34.2M", "1.05aa").
        /// </summary>
        public string ToShortString(int decimals = 2)
        {
            if (IsZero) return "0";

            string sign = mantissa < 0 ? "-" : string.Empty;
            double absMantissa = Math.Abs(mantissa);

            if (exponent < 0)
            {
                double smallVal = absMantissa * Math.Pow(10d, exponent);
                return sign + smallVal.ToString($"F{decimals}", CultureInfo.InvariantCulture);
            }

            if (exponent < 3)
            {
                double val = absMantissa * Math.Pow(10d, exponent);
                bool isWhole = Math.Abs(val - Math.Round(val)) < 0.005d;
                if (isWhole || exponent >= 2)
                {
                    return sign + Math.Round(val).ToString("0", CultureInfo.InvariantCulture);
                }
                return sign + val.ToString("0.#", CultureInfo.InvariantCulture);
            }

            int groupIndex = exponent / 3;
            int remainder = exponent % 3;
            double displayValue = absMantissa * Math.Pow(10d, remainder);

            // Yuvarlama sonrası 1000.00 olma sınırını bir üst basamağa taşı
            double roundingCheck = Math.Round(displayValue, decimals);
            if (roundingCheck >= 1000d)
            {
                displayValue = 1d;
                groupIndex += 1;
            }

            string suffix = GetGroupSuffix(groupIndex);
            string format = displayValue >= 100d ? "F1" : $"F{decimals}";
            return string.Concat(sign, displayValue.ToString(format, CultureInfo.InvariantCulture), suffix);
        }

        private static string GetGroupSuffix(int groupIndex)
        {
            if (groupIndex < StandardSuffixes.Length)
            {
                return StandardSuffixes[groupIndex];
            }

            // 10^36 (groupIndex 12) ve sonrası için aa, ab, ac ... zz alfabetik gösterimi
            int alphaIndex = groupIndex - StandardSuffixes.Length;
            char first = (char)('a' + ((alphaIndex / 26) % 26));
            char second = (char)('a' + (alphaIndex % 26));
            return new string(new[] { first, second });
        }

        public override string ToString() => ToShortString(2);

        #region Operators & Comparisons

        public static implicit operator BigNumber(int value) => new BigNumber(value);
        public static implicit operator BigNumber(long value) => new BigNumber(value);
        public static implicit operator BigNumber(double value) => new BigNumber(value);

        public static BigNumber operator +(BigNumber a, BigNumber b)
        {
            if (a.IsZero) return b;
            if (b.IsZero) return a;

            int expDiff = a.exponent - b.exponent;
            if (expDiff > MaxExponentDelta) return a;
            if (expDiff < -MaxExponentDelta) return b;

            if (expDiff >= 0)
            {
                double scaledB = b.mantissa / Math.Pow(10d, expDiff);
                return new BigNumber(a.mantissa + scaledB, a.exponent);
            }
            else
            {
                double scaledA = a.mantissa / Math.Pow(10d, -expDiff);
                return new BigNumber(scaledA + b.mantissa, b.exponent);
            }
        }

        public static BigNumber operator -(BigNumber a, BigNumber b) => a + new BigNumber(-b.mantissa, b.exponent);

        public static BigNumber operator *(BigNumber a, BigNumber b)
        {
            if (a.IsZero || b.IsZero) return Zero;
            return new BigNumber(a.mantissa * b.mantissa, a.exponent + b.exponent);
        }

        public static BigNumber operator *(BigNumber a, double scalar) => a * new BigNumber(scalar);
        public static BigNumber operator *(double scalar, BigNumber a) => new BigNumber(scalar) * a;

        public static BigNumber operator /(BigNumber a, BigNumber b)
        {
            if (b.IsZero) throw new DivideByZeroException("BigNumber sıfıra bölünemez.");
            if (a.IsZero) return Zero;
            return new BigNumber(a.mantissa / b.mantissa, a.exponent - b.exponent);
        }

        public static BigNumber operator /(BigNumber a, double scalar) => a / new BigNumber(scalar);

        public int CompareTo(BigNumber other)
        {
            if (IsZero && other.IsZero) return 0;
            if (IsZero) return other.mantissa > 0 ? -1 : 1;
            if (other.IsZero) return mantissa > 0 ? 1 : -1;

            int signA = Math.Sign(mantissa);
            int signB = Math.Sign(other.mantissa);
            if (signA != signB) return signA.CompareTo(signB);

            if (exponent != other.exponent)
            {
                return signA > 0
                    ? exponent.CompareTo(other.exponent)
                    : other.exponent.CompareTo(exponent);
            }

            return mantissa.CompareTo(other.mantissa);
        }

        int IComparable.CompareTo(object obj)
        {
            if (obj is null) return 1;
            if (obj is BigNumber other) return CompareTo(other);
            throw new ArgumentException("Nesne BigNumber tipinde olmalıdır.", nameof(obj));
        }

        public bool Equals(BigNumber other)
        {
            if (IsZero && other.IsZero) return true;
            return exponent == other.exponent && Math.Abs(mantissa - other.mantissa) < 1e-9;
        }

        public override bool Equals(object obj) => obj is BigNumber other && Equals(other);

        public override int GetHashCode() => IsZero ? 0 : HashCode.Combine(Math.Round(mantissa, 8), exponent);

        public static bool operator ==(BigNumber a, BigNumber b) => a.Equals(b);
        public static bool operator !=(BigNumber a, BigNumber b) => !a.Equals(b);
        public static bool operator <(BigNumber a, BigNumber b) => a.CompareTo(b) < 0;
        public static bool operator >(BigNumber a, BigNumber b) => a.CompareTo(b) > 0;
        public static bool operator <=(BigNumber a, BigNumber b) => a.CompareTo(b) <= 0;
        public static bool operator >=(BigNumber a, BigNumber b) => a.CompareTo(b) >= 0;

        #endregion
    }
}
