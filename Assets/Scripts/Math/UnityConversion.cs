using UnityEngine;

public static class UnityConversion
{
    public static MyVector3 ToMyVector3(this Vector3 v)
    {
        return new MyVector3(v.x, v.y, v.z);
    }

    public static Vector3 ToUnity(this MyVector3 v)
    {
        return new Vector3(v.x, v.y, v.z);
    }

    public static MyQuaternion ToMyQuaternion(this Quaternion q)
    {
        return new MyQuaternion(q.w, q.x, q.y, q.z);
    }

    public static Quaternion ToUnity(this MyQuaternion q)
    {
        return new Quaternion(q.x, q.y, q.z, q.w);
    }
}
