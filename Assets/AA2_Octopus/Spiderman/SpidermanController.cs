using UnityEngine;

[DefaultExecutionOrder(20)]
public class SpidermanController : MonoBehaviour
{
    public Transform pointA;
    public Transform pointB;
    public float speed = 2f;

    public float minJumpTime = 1f;
    public float maxJumpTime = 3f;
    public float jumpHeight = 1.2f;
    [Range(0f, 1f)] public float doubleJumpChance = 0.5f;
    public float gravity = 9.81f;

    // captura
    public float attachTime = 0.15f;
    public float escapeTime = 0.9f;
    public float escapeHeight = 1f;

    public bool IsCaptured { get { return holder != null; } }
    public bool IsEscaping { get; private set; }
    public bool CanBeCaptured { get { return !IsCaptured && !IsEscaping; } }

    public bool IsJumping { get; private set; }
    public bool IsDoubleJump { get; private set; }

    private System.Random rng = new System.Random();

    // recorrido completo: 0 = A, 1 = B, 2 = otra vez A
    private float pathPhase = 0f;

    private float waitTimer = 0f;
    private float height = 0f;
    private float verticalSpeed = 0f;
    private float takeOffSpeed = 0f;
    private float jumpGravity = 0f;
    private bool secondImpulsePending = false;

    private Transform holder;
    private float transition = 0f;
    private MyVector3 startPosition;
    private MyQuaternion startRotation;
    private MyQuaternion normalRotation;


    void Start()
    {
        normalRotation = transform.rotation.ToMyQuaternion();
        waitTimer = PickWaitTime();
    }

    void Update()
    {
        if (pointA == null || pointB == null) return;

        if (IsCaptured) return;

        float dt = Time.deltaTime;

        if (IsEscaping)
        {
            Escape(dt);
            return;
        }

        MyVector3 position = MoveAlongPath(dt);
        UpdateJump(dt);

        position.y += height;
        transform.position = position.ToUnity();
    }

    // en LateUpdate y con orden 20: el brazo que lo sujeta ya se ha movido este frame
    void LateUpdate()
    {
        if (!IsCaptured) return;

        transition = MyMath.Min(transition + Time.deltaTime / MyMath.Max(attachTime, 0.01f), 1f);
        float t = Smooth(transition);

        MyVector3 target = holder.position.ToMyVector3();
        transform.position = (startPosition + (target - startPosition) * t).ToUnity();
        transform.rotation = ShortSlerp(startRotation, holder.rotation.ToMyQuaternion(), t).ToUnity();
    }

    public bool Capture(Transform newHolder)
    {
        if (newHolder == null || !CanBeCaptured) return false;

        Land();
        holder = newHolder;
        BeginTransition();
        return true;
    }

    public void Release()
    {
        if (!IsCaptured) return;

        holder = null;
        IsEscaping = true;
        BeginTransition();
    }

    void BeginTransition()
    {
        transition = 0f;
        startPosition = transform.position.ToMyVector3();
        startRotation = transform.rotation.ToMyQuaternion();
    }

    // salto en arco desde la pinza hasta el camino, que sigue avanzando
    void Escape(float dt)
    {
        transition = MyMath.Min(transition + dt / MyMath.Max(escapeTime, 0.01f), 1f);

        MyVector3 target = MoveAlongPath(dt);
        MyVector3 position = startPosition + (target - startPosition) * transition;
        position.y += 4f * escapeHeight * transition * (1f - transition);

        transform.position = position.ToUnity();
        transform.rotation = ShortSlerp(startRotation, normalRotation, transition).ToUnity();

        if (transition >= 1f) IsEscaping = false;
    }

    static float Smooth(float t)
    {
        return t * t * (3f - 2f * t);
    }

    // q y -q son la misma rotacion: se cambia el signo para ir por el camino corto
    static MyQuaternion ShortSlerp(MyQuaternion from, MyQuaternion to, float t)
    {
        if (MyQuaternion.ScalarProduct(from, to) < 0f) to = MyQuaternion.ProductByScalar(to, -1f);
        return Interpolation.SLERP(from, to, t).Normalize();
    }

    MyVector3 MoveAlongPath(float dt)
    {
        MyVector3 a = pointA.position.ToMyVector3();
        MyVector3 b = pointB.position.ToMyVector3();
        float length = MyVector3.Distance(a, b);

        if (length < MyMath.Epsilon) return a;

        // el modulo conserva la distancia sobrante al dar la vuelta
        pathPhase += MyMath.Max(speed, 0f) * dt / length;
        pathPhase -= 2f * MyMath.Floor(pathPhase / 2f);

        float t = pathPhase <= 1f ? pathPhase : 2f - pathPhase;
        return a + (b - a) * t;
    }

    void UpdateJump(float dt)
    {
        if (!IsJumping)
        {
            waitTimer -= dt;
            if (waitTimer > 0f) return;

            // el salto aprovecha el tiempo que sobra del frame
            dt = -waitTimer;
            StartJump();
            if (!IsJumping) return;
        }

        if (secondImpulsePending)
        {
            float timeToApex = verticalSpeed / jumpGravity;

            if (dt >= timeToApex)
            {
                // partimos el frame justo en el punto mas alto (v = 0)
                Integrate(timeToApex);
                verticalSpeed = takeOffSpeed;
                secondImpulsePending = false;
                dt -= timeToApex;
            }
        }

        Integrate(dt);

        if (height <= 0f && verticalSpeed < 0f) Land();
    }

    void StartJump()
    {
        if (jumpHeight <= 0f || gravity <= 0f)
        {
            waitTimer = PickWaitTime();
            return;
        }

        // la gravedad se guarda para que cambiarla en Play no rompa un salto a medias
        jumpGravity = gravity;
        takeOffSpeed = MyMath.Sqrt(2f * jumpGravity * jumpHeight);
        verticalSpeed = takeOffSpeed;

        IsJumping = true;
        IsDoubleJump = rng.NextDouble() < doubleJumpChance;
        secondImpulsePending = IsDoubleJump;
    }

    void Integrate(float dt)
    {
        height += verticalSpeed * dt - 0.5f * jumpGravity * dt * dt;
        verticalSpeed -= jumpGravity * dt;
    }

    void Land()
    {
        height = 0f;
        verticalSpeed = 0f;
        IsJumping = false;
        IsDoubleJump = false;
        secondImpulsePending = false;
        waitTimer = PickWaitTime();
    }

    float PickWaitTime()
    {
        float min = MyMath.Max(MyMath.Min(minJumpTime, maxJumpTime), 0f);
        float max = MyMath.Max(MyMath.Max(minJumpTime, maxJumpTime), 0f);

        return min + (max - min) * (float)rng.NextDouble();
    }
}
