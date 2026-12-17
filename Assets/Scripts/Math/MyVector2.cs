[System.Serializable]
public struct MyVector2
{
    public float x, y;

    public MyVector2(float x, float y)
    {
        this.x = x;
        this.y = y;
    }

    public static MyVector2 Zero { get { return new MyVector2(0f, 0f); } }

    public static MyVector2 operator +(MyVector2 a, MyVector2 b) { return new MyVector2(a.x + b.x, a.y + b.y); }
    public static MyVector2 operator -(MyVector2 a, MyVector2 b) { return new MyVector2(a.x - b.x, a.y - b.y); }
    public static MyVector2 operator -(MyVector2 a) { return new MyVector2(-a.x, -a.y); }
    public static MyVector2 operator *(MyVector2 a, float s) { return new MyVector2(a.x * s, a.y * s); }
    public static MyVector2 operator *(float s, MyVector2 a) { return new MyVector2(a.x * s, a.y * s); }
    public static MyVector2 operator /(MyVector2 a, float s) { return new MyVector2(a.x / s, a.y / s); }

    public static float Dot(MyVector2 a, MyVector2 b) { return a.x * b.x + a.y * b.y; }

    public float Magnitude() { return MyMath.Sqrt(x * x + y * y); }

    public MyVector2 Normalized()
    {
        float m = Magnitude();
        if (m < MyMath.Epsilon) return Zero;
        return new MyVector2(x / m, y / m);
    }

    public override string ToString() { return "(" + x + ", " + y + ")"; }
}
