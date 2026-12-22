using UnityEngine;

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


    void Start()
    {
        waitTimer = PickWaitTime();
    }

    void Update()
    {
        if (pointA == null || pointB == null) return;

        float dt = Time.deltaTime;

        MyVector3 position = MoveAlongPath(dt);
        UpdateJump(dt);

        position.y += height;
        transform.position = position.ToUnity();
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
