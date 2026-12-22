using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class RobotArmIKController : MonoBehaviour
{
    public enum SmoothingMode { MaxAngularSpeed, Slerp, Spring }

    public List<Transform> _joints;

    public List<LineRenderer> bones = new List<LineRenderer>();

    public List<MyVector3> localAxes = new List<MyVector3>();
    public List<float> minDegrees = new List<float>();
    public List<float> maxDegrees = new List<float>();
    public List<float> restDegrees = new List<float>();

    public Transform target;
    public Transform armBase;
    public bool rotateJointTransforms = true;
    public bool drawBones = true;

    // con un modelo animado la IK tiene que escribir despues del Animator
    public bool runInLateUpdate = false;

    public float learningRate = 0.01f;
    public int iterationsPerFrame = 50;
    public float tolerance = 0.05f;
    public float finiteDifferenceDelta = 0.001f;
    public float maxStepDegrees = 5f;

    public SmoothingMode smoothing = SmoothingMode.MaxAngularSpeed;
    public float speedDegrees = 90f;
    public float slerpSpeed = 5f;
    public float springFrequency = 12f;

    public float idleSwayDegrees = 0f;
    public float idleSwaySpeed = 1f;
    public float idleSwayPhase = 0f;

    public float releaseFactor = 1.5f;
    public UnityEvent onTargetReached = new UnityEvent();
    public UnityEvent onTargetLost = new UnityEvent();

    public bool TargetReached { get; private set; }
    public float DistanceToTarget { get; private set; } = float.PositiveInfinity;

    private List<Hinge2d> hinges = new List<Hinge2d>();
    private List<MyVector3> restLinks = new List<MyVector3>();
    private List<MyQuaternion> restRotations = new List<MyQuaternion>();
    private List<float> restAngles = new List<float>();
    private List<float> targetAngles = new List<float>();
    private List<float> currentAngles = new List<float>();
    private List<float> angularSpeeds = new List<float>();
    private List<float> backupAngles = new List<float>();
    private List<float> gradient = new List<float>();
    private List<MyVector3> positions = new List<MyVector3>();
    private List<MyQuaternion> rotations = new List<MyQuaternion>();
    private const float DegToRad = MyMath.Deg2Rad;

    private MyVector3 rootRestPosition;
    private MyVector3 baseRestPosition;
    private MyQuaternion baseRestRotation;
    private bool initialized = false;


    void Start()
    {
        if (_joints == null || _joints.Count < 2) return;
        if (armBase != null && _joints.Contains(armBase)) armBase = null;

        if (drawBones)
        {
            CreateLinks(bones, _joints);
            InitializeLineRenderer(bones, _joints);
        }
        else
        {
            bones.Clear();
        }

        InitializeJoints();
        ApplyChain();
        UpdateVisualLinks(bones, _joints);
    }

    void Update()
    {
        if (!runInLateUpdate) Step();
    }

    void LateUpdate()
    {
        if (runInLateUpdate) Step();
    }

    void Step()
    {
        if (!initialized) return;

        SolveIK();
        MoveAngles();
        ApplyChain();
        UpdateReachState();
        UpdateVisualLinks(bones, _joints);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void ClearTarget()
    {
        target = null;
    }

    void InitializeJoints()
    {
        for (int i = 0; i < _joints.Count; i++)
        {
            restRotations.Add(_joints[i].rotation.ToMyQuaternion());
            positions.Add(_joints[i].position.ToMyVector3());
            rotations.Add(MyQuaternion.IdentityQuaternion());
        }

        for (int i = 0; i < _joints.Count - 1; i++)
        {
            restLinks.Add(_joints[i + 1].position.ToMyVector3() - _joints[i].position.ToMyVector3());

            if (localAxes.Count <= i) localAxes.Add(MyVector3.UnitZ);
            if (minDegrees.Count <= i) minDegrees.Add(-90f);
            if (maxDegrees.Count <= i) maxDegrees.Add(90f);
            if (restDegrees.Count <= i) restDegrees.Add(0f);

            localAxes[i] = localAxes[i].Normalized();
            if (localAxes[i].SqrMagnitude() < MyMath.Epsilon) localAxes[i] = MyVector3.UnitZ;

            hinges.Add(new Hinge2d(maxDegrees[i] * DegToRad, minDegrees[i] * DegToRad));

            float rest = hinges[i].AngleConstraint(restDegrees[i] * DegToRad);
            restAngles.Add(rest);
            targetAngles.Add(rest);
            currentAngles.Add(rest);
            angularSpeeds.Add(0f);
            backupAngles.Add(rest);
            gradient.Add(0f);
        }

        rootRestPosition = _joints[0].position.ToMyVector3();
        baseRestPosition = armBase != null ? armBase.position.ToMyVector3() : MyVector3.Zero;
        baseRestRotation = armBase != null ? armBase.rotation.ToMyQuaternion() : MyQuaternion.IdentityQuaternion();

        initialized = true;
    }

    void InitializeLineRenderer(List<LineRenderer> links, List<Transform> joints)
    {
        for (int index = 0; index < joints.Count - 1; index++)
        {
            links[index].positionCount = 2;
            links[index].SetPosition(0, joints[index].position);
            links[index].SetPosition(1, joints[index + 1].position);

            links[index].startWidth = 0.1f;
            links[index].endWidth = 0.1f;

            links[index].material = new Material(Shader.Find("Sprites/Default"));

            links[index].startColor = Color.red;
            links[index].endColor = Color.red;
        }
    }

    void CreateLinks(List<LineRenderer> links, List<Transform> joints)
    {
        links.Clear();
        for (int index = 0; index < joints.Count - 1; index++)
        {
            GameObject obj = new GameObject("IKLink_" + index);
            LineRenderer line = obj.AddComponent<LineRenderer>();
            line.positionCount = 2;

            links.Add(line);
        }
    }


    //IK
    void SolveIK()
    {
        if (!HasTarget())
        {
            for (int i = 0; i < targetAngles.Count; i++) targetAngles[i] = IdleAngle(i);
            return;
        }

        MyVector3 goal = target.position.ToMyVector3();
        float toleranceSqr = tolerance * tolerance;
        float maxStep = maxStepDegrees * DegToRad;
        float alpha = learningRate;
        float cost = Cost(targetAngles, goal);

        for (int iteration = 0; iteration < iterationsPerFrame; iteration++)
        {
            if (cost < toleranceSqr) break;

            ComputeGradient(goal);

            for (int i = 0; i < targetAngles.Count; i++)
            {
                backupAngles[i] = targetAngles[i];
                float step = MyMath.Clamp(alpha * gradient[i], -maxStep, maxStep);
                targetAngles[i] = hinges[i].AngleConstraint(targetAngles[i] - step);
            }

            float newCost = Cost(targetAngles, goal);

            if (newCost > cost)
            {
                for (int i = 0; i < targetAngles.Count; i++) targetAngles[i] = backupAngles[i];
                alpha *= 0.5f;
                if (alpha < 1e-7f) break;
            }
            else
            {
                cost = newCost;
            }
        }
    }

    // reposo con un balanceo suave: cada articulacion va desfasada de la anterior
    float IdleAngle(int i)
    {
        if (idleSwayDegrees == 0f) return restAngles[i];

        float wave = MyMath.Sin(Time.time * idleSwaySpeed + idleSwayPhase + i * 0.9f);
        return hinges[i].AngleConstraint(restAngles[i] + wave * idleSwayDegrees * DegToRad);
    }

    float Cost(List<float> angles, MyVector3 goal)
    {
        MyVector3 tip = ForwardKinematics(angles, null, null);
        return (tip - goal).SqrMagnitude();
    }

    void ComputeGradient(MyVector3 goal)
    {
        float h = MyMath.Max(finiteDifferenceDelta, 1e-5f);

        for (int i = 0; i < targetAngles.Count; i++)
        {
            float original = targetAngles[i];

            targetAngles[i] = original + h;
            float costPlus = Cost(targetAngles, goal);

            targetAngles[i] = original - h;
            float costMinus = Cost(targetAngles, goal);

            targetAngles[i] = original;
            gradient[i] = (costPlus - costMinus) / (2f * h);
        }
    }

    MyVector3 ForwardKinematics(List<float> angles, List<MyVector3> outPositions, List<MyQuaternion> outRotations)
    {
        MyVector3 p = CurrentRootPosition();
        MyQuaternion accumulated = CurrentBaseRotation();

        if (outPositions != null) outPositions[0] = p;

        for (int i = 0; i < restLinks.Count; i++)
        {
            MyQuaternion q = new MyQuaternion(localAxes[i], angles[i]);
            accumulated = MyQuaternion.Multiply(accumulated, q).Normalize();
            if (outRotations != null) outRotations[i] = accumulated;

            p = p + Rotation3D.QuaternionRot(restLinks[i], accumulated);
            if (outPositions != null) outPositions[i + 1] = p;
        }

        if (outRotations != null) outRotations[outRotations.Count - 1] = accumulated;

        return p;
    }


    //Update Things
    void MoveAngles()
    {
        float step = speedDegrees * DegToRad * Time.deltaTime;
        float t = MyMath.Clamp(slerpSpeed * Time.deltaTime, 0f, 1f);

        for (int i = 0; i < currentAngles.Count; i++)
        {
            if (smoothing == SmoothingMode.Slerp)
            {
                currentAngles[i] = SlerpAngle(localAxes[i], currentAngles[i], targetAngles[i], t);
            }
            else if (smoothing == SmoothingMode.Spring)
            {
                SpringAngle(i);
            }
            else
            {
                float diff = targetAngles[i] - currentAngles[i];

                if (diff > step) currentAngles[i] += step;
                else if (diff < -step) currentAngles[i] -= step;
                else currentAngles[i] = targetAngles[i];
            }

            currentAngles[i] = hinges[i].AngleConstraint(currentAngles[i]);
        }
    }

    // muelle con amortiguamiento critico: acelera y frena sin pasarse del angulo
    void SpringAngle(int i)
    {
        // pasos cortos para que el muelle sea estable aunque bajen los FPS
        float remaining = MyMath.Min(Time.deltaTime, 0.1f);
        float maxSpeed = speedDegrees * DegToRad;

        while (remaining > 0f)
        {
            float dt = MyMath.Min(remaining, 0.01f);
            remaining -= 0.01f;

            float acceleration = springFrequency * springFrequency * (targetAngles[i] - currentAngles[i])
                               - 2f * springFrequency * angularSpeeds[i];

            angularSpeeds[i] = MyMath.Clamp(angularSpeeds[i] + acceleration * dt, -maxSpeed, maxSpeed);
            currentAngles[i] += angularSpeeds[i] * dt;
        }
    }

    float SlerpAngle(MyVector3 axis, float from, float to, float t)
    {
        if (MyMath.Abs(to - from) < MyMath.Epsilon) return to;

        MyQuaternion q0 = new MyQuaternion(axis, from);
        MyQuaternion q1 = new MyQuaternion(axis, to);
        MyQuaternion qt = Interpolation.SLERP(q0, q1, t).Normalize();

        float sinHalf = MyVector3.Dot(new MyVector3(qt.x, qt.y, qt.z), axis);
        return 2f * MyMath.Atan2(sinHalf, qt.w);
    }

    void ApplyChain()
    {
        ForwardKinematics(currentAngles, positions, rotations);

        for (int i = 0; i < _joints.Count; i++)
        {
            _joints[i].position = positions[i].ToUnity();

            if (rotateJointTransforms)
            {
                _joints[i].rotation = MyQuaternion.Multiply(rotations[i], restRotations[i]).Normalize().ToUnity();
            }
        }
    }

    void UpdateReachState()
    {
        if (!HasTarget())
        {
            DistanceToTarget = float.PositiveInfinity;
            SetReached(false);
            return;
        }

        DistanceToTarget = MyVector3.Distance(positions[positions.Count - 1], target.position.ToMyVector3());

        if (!TargetReached && DistanceToTarget <= tolerance) SetReached(true);
        else if (TargetReached && DistanceToTarget > tolerance * MyMath.Max(releaseFactor, 1f)) SetReached(false);
    }

    void SetReached(bool reached)
    {
        if (reached == TargetReached) return;
        TargetReached = reached;

        if (reached) onTargetReached.Invoke();
        else onTargetLost.Invoke();
    }

    bool HasTarget()
    {
        return target != null && target.gameObject.activeInHierarchy;
    }

    MyVector3 CurrentRootPosition()
    {
        if (armBase == null) return rootRestPosition;

        MyVector3 offset = rootRestPosition - baseRestPosition;
        return armBase.position.ToMyVector3() + Rotation3D.QuaternionRot(offset, CurrentBaseRotation());
    }

    MyQuaternion CurrentBaseRotation()
    {
        if (armBase == null) return MyQuaternion.IdentityQuaternion();

        MyQuaternion now = armBase.rotation.ToMyQuaternion();
        return MyQuaternion.Multiply(now, baseRestRotation.Conjugate()).Normalize();
    }

    void UpdateVisualLinks(List<LineRenderer> links, List<Transform> joints)
    {
        for (int index = 0; index < links.Count; index++)
        {
            links[index].SetPosition(0, joints[index].position);
            links[index].SetPosition(1, joints[index + 1].position);
        }
    }
}
