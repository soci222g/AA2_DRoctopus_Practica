[System.Serializable]
public struct MyVector3
{
    public float x, y, z;

    public MyVector3(float x, float y, float z)
    {
        this.x = x;
        this.y = y;
        this.z = z;
    }

    public static MyVector3 Zero { get { return new MyVector3(0f, 0f, 0f); } }
    public static MyVector3 One { get { return new MyVector3(1f, 1f, 1f); } }
    public static MyVector3 UnitX { get { return new MyVector3(1f, 0f, 0f); } }
    public static MyVector3 UnitY { get { return new MyVector3(0f, 1f, 0f); } }
    public static MyVector3 UnitZ { get { return new MyVector3(0f, 0f, 1f); } }

    public static MyVector3 operator +(MyVector3 a, MyVector3 b) { return new MyVector3(a.x + b.x, a.y + b.y, a.z + b.z); }
    public static MyVector3 operator -(MyVector3 a, MyVector3 b) { return new MyVector3(a.x - b.x, a.y - b.y, a.z - b.z); }
    public static MyVector3 operator -(MyVector3 a) { return new MyVector3(-a.x, -a.y, -a.z); }
    public static MyVector3 operator *(MyVector3 a, float s) { return new MyVector3(a.x * s, a.y * s, a.z * s); }
    public static MyVector3 operator *(float s, MyVector3 a) { return new MyVector3(a.x * s, a.y * s, a.z * s); }
    public static MyVector3 operator /(MyVector3 a, float s) { return new MyVector3(a.x / s, a.y / s, a.z / s); }

    public static float Dot(MyVector3 a, MyVector3 b)
    {
        return a.x * b.x + a.y * b.y + a.z * b.z;
    }

    public static MyVector3 Cross(MyVector3 a, MyVector3 b)
    {
        return new MyVector3(
            a.y * b.z - a.z * b.y,
            a.z * b.x - a.x * b.z,
            a.x * b.y - a.y * b.x);
    }

    public float SqrMagnitude() { return x * x + y * y + z * z; }

    public float Magnitude() { return MyMath.Sqrt(SqrMagnitude()); }

    public MyVector3 Normalized()
    {
        float m = Magnitude();
        if (m < MyMath.Epsilon) return Zero;
        return new MyVector3(x / m, y / m, z / m);
    }

    public static float Distance(MyVector3 a, MyVector3 b) { return (a - b).Magnitude(); }

    public override string ToString() { return "(" + x + ", " + y + ", " + z + ")"; }
}
