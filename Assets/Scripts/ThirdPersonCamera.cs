using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;

    public float distance = 13f;
    public float height = 4f;
    public float yaw = 90f;
    public float pitch = 20f;

    public bool lockCursor = true;
    public float mouseSensitivity = 3f;
    public float minPitch = 5f;
    public float maxPitch = 60f;

    public float smoothSpeed = 8f;

    private MyVector3 pivot;

    void Start()
    {
        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (target == null) return;
        pivot = DesiredPivot();
        UpdateCamera();
    }

    void LateUpdate()
    {
        if (target == null) return;

        yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        pitch = MyMath.Clamp(pitch, minPitch, maxPitch);

        if (lockCursor && Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        float t = MyMath.Clamp(smoothSpeed * Time.deltaTime, 0f, 1f);
        pivot = pivot + (DesiredPivot() - pivot) * t;

        UpdateCamera();
    }

    MyVector3 DesiredPivot()
    {
        return target.position.ToMyVector3() + MyVector3.UnitY * height;
    }

    void UpdateCamera()
    {
        MyQuaternion qYaw = new MyQuaternion(MyVector3.UnitY, yaw * MyMath.Deg2Rad);
        MyQuaternion qPitch = new MyQuaternion(MyVector3.UnitX, pitch * MyMath.Deg2Rad);
        MyQuaternion rotation = MyQuaternion.Multiply(qYaw, qPitch).Normalize();

        MyVector3 forward = Rotation3D.QuaternionRot(MyVector3.UnitZ, rotation);
        MyVector3 position = pivot - forward * distance;

        transform.position = position.ToUnity();
        transform.rotation = rotation.ToUnity();
    }
}
