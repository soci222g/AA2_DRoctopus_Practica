using UnityEngine;

// Decide que hace cada brazo: esperar, perseguir a Spider-Man, sujetarlo o descansar
// Orden 10: su LateUpdate va despues de la IK (0) y antes de Spider-Man (20)
[DefaultExecutionOrder(10)]
public class OctopusArm : MonoBehaviour
{
    public enum ArmState { Idle, Chasing, Guarding, Holding, Resting }

    public RobotArmIKController ik;
    public ClawController claw;
    public SpidermanController spiderman;

    public Transform root;
    public Transform grabPoint;
    public Transform holdPoint;
    public Transform guardPoint;
    public Transform aimPoint;

    // se deja de perseguir un poco mas lejos de donde se empieza para que el brazo no dude en el limite
    public float detectionRange = 5.5f;
    public float loseRange = 6f;
    public float captureRadius = 0.3f;

    // el brazo va con retraso, asi que apunta a donde estara Spider-Man dentro de este tiempo
    public float leadTime = 0.25f;
    public float velocityFilter = 15f;

    public float holdTime = 3f;
    public float restTime = 2.5f;

    public ArmState State { get; private set; } = ArmState.Idle;

    private float timer = 0f;
    private MyVector3 lastPosition;
    private MyVector3 velocity;


    void Start()
    {
        if (spiderman != null) lastPosition = spiderman.transform.position.ToMyVector3();
    }

    void Update()
    {
        if (spiderman == null || ik == null) return;

        timer -= Time.deltaTime;
        UpdateAim();

        switch (State)
        {
            case ArmState.Idle:
                if (spiderman.IsCaptured) EnterState(ArmState.Guarding);
                else if (spiderman.CanBeCaptured && DistanceFromRoot() <= detectionRange) EnterState(ArmState.Chasing);
                break;

            case ArmState.Chasing:
                if (spiderman.IsCaptured) EnterState(ArmState.Guarding);
                else if (!spiderman.CanBeCaptured || DistanceFromRoot() > loseRange) EnterState(ArmState.Idle);
                break;

            case ArmState.Guarding:
                if (!spiderman.IsCaptured) EnterRest();
                break;

            case ArmState.Holding:
                if (timer <= 0f) ReleaseSpiderman();
                break;

            case ArmState.Resting:
                if (timer <= 0f) EnterState(ArmState.Idle);
                break;
        }
    }

    // velocidad medida a partir de las posiciones y suavizada
    void UpdateAim()
    {
        if (Time.deltaTime <= 0f) return;

        MyVector3 position = spiderman.transform.position.ToMyVector3();
        MyVector3 measured = (position - lastPosition) / Time.deltaTime;
        lastPosition = position;

        float t = MyMath.Clamp(velocityFilter * Time.deltaTime, 0f, 1f);
        velocity = velocity + (measured - velocity) * t;

        MyVector3 aim = position + velocity * leadTime;
        aim.y = MyMath.Max(aim.y, 0.3f);
        aimPoint.position = aim.ToUnity();
    }

    // la captura se comprueba con la pinza ya colocada en su sitio de este frame
    void LateUpdate()
    {
        if (State != ArmState.Chasing || spiderman == null) return;

        MyVector3 claws = grabPoint.position.ToMyVector3();
        MyVector3 target = spiderman.transform.position.ToMyVector3();

        if (MyVector3.Distance(claws, target) > captureRadius) return;
        if (!spiderman.Capture(grabPoint)) return;

        claw.Close();
        timer = holdTime;
        EnterState(ArmState.Holding);
    }

    void ReleaseSpiderman()
    {
        claw.Open();
        spiderman.Release();
        EnterRest();
    }

    void EnterRest()
    {
        timer = restTime;
        EnterState(ArmState.Resting);
    }

    void EnterState(ArmState newState)
    {
        State = newState;

        switch (newState)
        {
            case ArmState.Chasing: ik.SetTarget(aimPoint); break;
            case ArmState.Holding: ik.SetTarget(holdPoint); break;
            case ArmState.Guarding: ik.SetTarget(guardPoint); break;
            default: ik.ClearTarget(); break;
        }
    }

    float DistanceFromRoot()
    {
        return MyVector3.Distance(root.position.ToMyVector3(), spiderman.transform.position.ToMyVector3());
    }
}
