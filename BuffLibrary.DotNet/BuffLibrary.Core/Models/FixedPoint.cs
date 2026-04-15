using System;
using System.Globalization;
using System.Runtime.CompilerServices;

/// <summary>
/// Very fast fixed point implementation for fast deterministic math
/// Range: Max 32767.99998474, Min -32768
/// Precision: 0.0000152587890625 (1 / 65536)
/// </summary>
public readonly struct Fix32 : IEquatable<Fix32>, IComparable<Fix32>
{
    public const int FRACTIONAL_BITS = 16;
    public const int ONE = 1 << FRACTIONAL_BITS;
    public const int FRACTION_MASK = ONE - 1;
    public int Raw { get; }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Fix32(int raw){Raw = raw;}
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fix32 FromRaw(int raw) => new Fix32(raw);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fix32 FromInt(int value) => new Fix32(value << FRACTIONAL_BITS);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fix32 FromDouble(double value)
        => new Fix32((int)Math.Round(value * ONE, MidpointRounding.AwayFromZero));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fix32 FromFloat(float value)
        => new Fix32((int)MathF.Round(value * ONE, MidpointRounding.AwayFromZero));

    // ------- Common constants -------

    public static readonly Fix32 Zero = new Fix32(0);
    public static readonly Fix32 One = new Fix32(ONE);
    public static readonly Fix32 Half = new Fix32(ONE >> 1);
    public static readonly Fix32 MinusOne = new Fix32(-ONE);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ToInt() => Raw >> FRACTIONAL_BITS;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double ToDouble() => (double)Raw / ONE;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float ToFloat() => (float)Raw / ONE;
    // Allow: Fix32 x = 1.5;  (from double)
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator Fix32(double value) => FromDouble(value);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator Fix32(int value) => FromInt(value);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator double(Fix32 value) => value.ToDouble();
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static explicit operator int(Fix32 value) => value.ToInt();
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator float(Fix32 value) => value.ToFloat();
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fix32 operator +(Fix32 a, Fix32 b)
        => new Fix32(a.Raw + b.Raw);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fix32 operator -(Fix32 a, Fix32 b)
        => new Fix32(a.Raw - b.Raw);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fix32 operator -(Fix32 a)
        => new Fix32(-a.Raw);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fix32 operator *(Fix32 a, Fix32 b)
    {
        // (a.Raw * b.Raw) >> FRACTIONAL_BITS, intermediate in 64 bits to avoid precision loss
        long result = ((long)a.Raw * b.Raw) >> FRACTIONAL_BITS;
        return new Fix32((int)result);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fix32 operator /(Fix32 a, Fix32 b)
    {
        long numerator = ((long)a.Raw << FRACTIONAL_BITS);
        long result = numerator / b.Raw;
        return new Fix32((int)result);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(Fix32 a, Fix32 b) => a.Raw == b.Raw;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(Fix32 a, Fix32 b) => a.Raw != b.Raw;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator <(Fix32 a, Fix32 b) => a.Raw < b.Raw;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator >(Fix32 a, Fix32 b) => a.Raw > b.Raw;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator <=(Fix32 a, Fix32 b) => a.Raw <= b.Raw;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator >=(Fix32 a, Fix32 b) => a.Raw >= b.Raw;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fix32 Min(Fix32 a, Fix32 b) => a.Raw < b.Raw ? a : b;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fix32 Max(Fix32 a, Fix32 b) => a.Raw > b.Raw ? a : b;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fix32 Abs(Fix32 v)
        => v.Raw >= 0 ? v : new Fix32(-v.Raw);

    public bool Equals(Fix32 other) => Raw == other.Raw;
    public override bool Equals(object obj) => obj is Fix32 other && Equals(other);
    public override int GetHashCode() => Raw.GetHashCode();
    public int CompareTo(Fix32 other) => Raw.CompareTo(other.Raw);
    public override string ToString()
        => ToDouble().ToString("R", CultureInfo.InvariantCulture);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
public static bool TryParse(string s, out Fix32 value)
{
    value = Zero;
    if (string.IsNullOrWhiteSpace(s))
        return false;

    s = s.Trim();

    int sign = 1;
    int index = 0;

    // --- Handle sign ---
    if (s[index] == '-')
    {
        sign = -1;
        index++;
    }
    else if (s[index] == '+')
    {
        index++;
    }

    // --- Parse integer part ---
    int intPart = 0;
    bool hasDigits = false;

    while (index < s.Length && char.IsDigit(s[index]))
    {
        hasDigits = true;

        int digit = s[index] - '0';
        // Overflow-safe integer accumulation
        intPart = intPart * 10 + digit;
        index++;
    }

    int raw = intPart << FRACTIONAL_BITS;

    // --- Parse fractional part ---
    if (index < s.Length && s[index] == '.')
    {
        index++;

        int frac = 0;
        int scale = 1;

        while (index < s.Length && char.IsDigit(s[index]))
        {
            hasDigits = true;

            int digit = s[index] - '0';
            frac = frac * 10 + digit;
            scale *= 10;

            index++;
        }

        if (scale > 1)
        {
            // Convert fractional base-10 → Q16.16
            // Example: ".25" → 0.25 * 65536
            long fracRaw = ((long)frac * ONE) / scale;
            raw += (int)fracRaw;
        }
    }

    // If we never saw any digits, fail
    if (!hasDigits)
        return false;

    value = new Fix32(raw * sign);
    return true;
}

}
