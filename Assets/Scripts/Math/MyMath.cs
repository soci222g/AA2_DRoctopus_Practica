public static class MyMath
{
    public const float PI = 3.14159265358979f;
    public const float TwoPI = 6.28318530717959f;
    public const float HalfPI = 1.57079632679490f;
    public const float Deg2Rad = PI / 180f;
    public const float Rad2Deg = 180f / PI;
    public const float Epsilon = 1e-6f;

    private const double PI_D = 3.14159265358979323846;
    private const double TWO_PI_D = 2.0 * PI_D;
    private const double HALF_PI_D = 0.5 * PI_D;

    public static float Abs(float a) { return a < 0f ? -a : a; }
    private static double AbsD(double a) { return a < 0.0 ? -a : a; }

    public static float Min(float a, float b) { return a < b ? a : b; }
    public static float Max(float a, float b) { return a > b ? a : b; }
    public static int Min(int a, int b) { return a < b ? a : b; }
    public static int Max(int a, int b) { return a > b ? a : b; }

    public static float Clamp(float value, float min, float max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }

    public static float Floor(float a) { return (float)FloorD(a); }

    private static double FloorD(double a)
    {
        double truncated = (double)(long)a;
        return (a < truncated) ? truncated - 1.0 : truncated;
    }

    public static float Sqrt(float a)
    {
        if (a < 0f) return float.NaN;
        return (float)SqrtD(a);
    }

    private static double SqrtD(double a)
    {
        if (a <= 0.0) return 0.0;

        double guess = a > 1.0 ? a : 1.0;
        for (int i = 0; i < 200; i++)
        {
            double next = 0.5 * (guess + a / guess);
            if (AbsD(next - guess) <= 1e-15 * next) return next;
            guess = next;
        }
        return guess;
    }

    public static float WrapAngle(float angle) { return (float)WrapPiD(angle); }

    private static double WrapPiD(double x)
    {
        return x - TWO_PI_D * FloorD((x + PI_D) / TWO_PI_D);
    }

    public static float Sin(float angle) { return (float)SinD(angle); }

    public static float Cos(float angle) { return (float)SinD(angle + HALF_PI_D); }

    public static float Tan(float angle)
    {
        double c = SinD(angle + HALF_PI_D);
        return (float)(SinD(angle) / c);
    }

    private static double SinD(double x)
    {
        x = WrapPiD(x);
        if (x > HALF_PI_D) x = PI_D - x;
        else if (x < -HALF_PI_D) x = -PI_D - x;

        // serie de taylor: x - x^3/3! + x^5/5! - ...
        double x2 = x * x;
        double term = x;
        double sum = x;
        for (int n = 1; n < 12; n++)
        {
            term *= -x2 / ((2 * n) * (2 * n + 1));
            sum += term;
        }
        return sum;
    }

    public static float Atan(float x) { return (float)AtanD(x); }

    private static double AtanD(double x)
    {
        bool negative = x < 0.0;
        if (negative) x = -x;

        bool inverted = x > 1.0;
        if (inverted) x = 1.0 / x;

        // reduim l'argument: atan(x) = 2 * atan(x / (1 + sqrt(1 + x^2)))
        int halvings = 0;
        while (x > 0.1)
        {
            x = x / (1.0 + SqrtD(1.0 + x * x));
            halvings++;
        }

        double x2 = x * x;
        double power = x;
        double sum = x;
        for (int n = 1; n < 12; n++)
        {
            power *= -x2;
            sum += power / (2 * n + 1);
        }

        for (int i = 0; i < halvings; i++) sum *= 2.0;

        if (inverted) sum = HALF_PI_D - sum;
        return negative ? -sum : sum;
    }

    public static float Atan2(float y, float x) { return (float)Atan2D(y, x); }

    private static double Atan2D(double y, double x)
    {
        if (x > 0.0) return AtanD(y / x);
        if (x < 0.0) return (y >= 0.0) ? AtanD(y / x) + PI_D : AtanD(y / x) - PI_D;
        if (y > 0.0) return HALF_PI_D;
        if (y < 0.0) return -HALF_PI_D;
        return 0.0;
    }

    public static float Acos(float x)
    {
        double c = Clamp(x, -1f, 1f);
        return (float)Atan2D(SqrtD(1.0 - c * c), c);
    }

    public static float Asin(float x)
    {
        double s = Clamp(x, -1f, 1f);
        return (float)Atan2D(s, SqrtD(1.0 - s * s));
    }
}
