using System.Collections.Generic;
using UnityEngine;

public class MyRobotController : MonoBehaviour
{
    public List<Transform> _joints;

    public List<LineRenderer> bones = new List<LineRenderer>();

    public List<MyVector3> localAxes = new List<MyVector3>();
    public List<float> minDegrees = new List<float>();
    public List<float> maxDegrees = new List<float>();
    public float speedDegrees = 60f;
    public float wheelStepDegrees = 10f;

    private List<Hinge2d> hinges = new List<Hinge2d>();
    private List<MyVector3> restPositions = new List<MyVector3>();
    private List<float> targetAngles = new List<float>();
    private List<float> currentAngles = new List<float>();
   [SerializeField] private int selected = 0;
    private const float DegToRad = MyMath.Deg2Rad;



   [SerializeField] private GameObject Hand;

    public float floorHeight = 0f;
    public float jointRadius = 0.5f;

    public float moveSpeed = 3f;
    public Transform cameraTransform;

    public List<Transform> obstacles = new List<Transform>();
    public float linkRadius = 0.15f;
    public float sampleStep = 0.2f;

    [SerializeField] private Material _baseMaterial;
    [SerializeField] private Material _selectedMaterial;


    private List<float> previousAngles = new List<float>();
    private MyVector3 baseOffset = MyVector3.Zero;
    private MyVector3 baseRestPosition;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        CreateLinks(bones, _joints);
        InitializeLineRenderer(bones, _joints);
        InitializeJoints();
        baseRestPosition = transform.position.ToMyVector3();
    }

    // Update is called once per frame
    void Update()
    {
        HandleInput();
        GrabInput();

        float clearanceBefore = MinClearance();
        MyVector3 previousOffset = baseOffset;

        HandleBaseMovement();
        ApplyChain();

        float clearanceAfter = MinClearance();
        if (clearanceAfter < 0f && clearanceAfter < clearanceBefore)
        {
            baseOffset = previousOffset;
            ApplyChain();
        }

        clearanceBefore = MinClearance();
        previousAngles.Clear();
        previousAngles.AddRange(currentAngles);

        MoveAngles();
        ApplyChain();

        clearanceAfter = MinClearance();
        if (clearanceAfter < 0f && clearanceAfter < clearanceBefore)
        {
            for (int i = 0; i < currentAngles.Count; i++)
            {
                currentAngles[i] = previousAngles[i];
                targetAngles[i] = previousAngles[i];
            }
            ApplyChain();
        }

        UpdateVisualLinks(bones, _joints);
    }

    float MinClearance()
    {
        return MyMath.Min(MinFloorClearance(), MinObstacleClearance());
    }

    // distancia con signo a una caja orientada: > 0 fuera, < 0 dentro
    float SignedDistanceToBox(MyVector3 point, Transform box)
    {
        MyVector3 center = box.position.ToMyVector3();
        MyQuaternion rotation = box.rotation.ToMyQuaternion();
        MyVector3 scale = box.lossyScale.ToMyVector3();
        MyVector3 halfSize = scale * 0.5f;

        MyVector3 local = Rotation3D.QuaternionRot(point - center, rotation.Conjugate());

        float qx = MyMath.Abs(local.x) - halfSize.x;
        float qy = MyMath.Abs(local.y) - halfSize.y;
        float qz = MyMath.Abs(local.z) - halfSize.z;

        MyVector3 outside = new MyVector3(MyMath.Max(qx, 0f), MyMath.Max(qy, 0f), MyMath.Max(qz, 0f));
        float inside = MyMath.Min(MyMath.Max(qx, MyMath.Max(qy, qz)), 0f);

        return outside.Magnitude() + inside;
    }

    float SphereClearance(MyVector3 point, float radius)
    {
        float minClearance = float.MaxValue;
        for (int o = 0; o < obstacles.Count; o++)
        {
            if (obstacles[o] == null) continue;
            float d = SignedDistanceToBox(point, obstacles[o]) - radius;
            minClearance = MyMath.Min(minClearance, d);
        }
        return minClearance;
    }

    float MinObstacleClearance()
    {
        float minClearance = float.MaxValue;
        if (obstacles.Count == 0) return minClearance;

        minClearance = MyMath.Min(minClearance, SphereClearance(transform.position.ToMyVector3(), jointRadius));

        for (int i = 0; i < _joints.Count; i++)
        {
            MyVector3 p = _joints[i].position.ToMyVector3();
            minClearance = MyMath.Min(minClearance, SphereClearance(p, jointRadius));
        }

        for (int i = 0; i < _joints.Count - 1; i++)
        {
            MyVector3 a = _joints[i].position.ToMyVector3();
            MyVector3 b = _joints[i + 1].position.ToMyVector3();
            float length = MyVector3.Distance(a, b);
            int samples = (int)(length / sampleStep) + 1;

            for (int s = 1; s < samples; s++)
            {
                float t = (float)s / samples;
                MyVector3 p = a + (b - a) * t;
                minClearance = MyMath.Min(minClearance, SphereClearance(p, linkRadius));
            }
        }

        if (Hand != null)
        {
            Transform hand = Hand.transform;
            for (int c = 0; c < hand.childCount; c++)
            {
                Transform carried = hand.GetChild(c);
                MyVector3 s = carried.lossyScale.ToMyVector3();
                float radius = 0.5f * MyMath.Max(s.x, MyMath.Max(s.y, s.z));
                minClearance = MyMath.Min(minClearance, SphereClearance(carried.position.ToMyVector3(), radius));
            }
        }

        return minClearance;
    }

    float MinFloorClearance()
    {
        float minClearance = float.MaxValue;

        for (int i = 1; i < _joints.Count; i++)
        {
            MyVector3 p = _joints[i].position.ToMyVector3();
            float clearance = p.y - (floorHeight + jointRadius);
            minClearance = MyMath.Min(minClearance, clearance);
        }

        return minClearance;
    }


    void InitializeJoints()
    {
        for (int i = 0; i < _joints.Count; i++)
        {
            restPositions.Add(_joints[i].position.ToMyVector3());
            targetAngles.Add(0f);
            currentAngles.Add(0f);

            if (localAxes.Count <= i) localAxes.Add(MyVector3.UnitZ);
            if (minDegrees.Count <= i) minDegrees.Add(-90f);
            if (maxDegrees.Count <= i) maxDegrees.Add(90f);

            hinges.Add(new Hinge2d(maxDegrees[i] * DegToRad, minDegrees[i] * DegToRad));
        }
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
        for (int index = 0; index < joints.Count; index++)
        {
            GameObject obj = new GameObject("Link_" + index);
            LineRenderer line = obj.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.startWidth = 0.05f;
            line.endWidth = 0.05f;

            links.Add(line);
        }
    }

    void GrabInput()
    {
        if (Input.GetKeyDown(KeyCode.Space) && !Hand.GetComponent<BoxCollider>().enabled)
        {
            Hand.GetComponent<BoxCollider>().enabled = true;
        }
        else if(Input.GetKeyDown(KeyCode.Space) && Hand.GetComponent<BoxCollider>().enabled)
        {
            Hand.GetComponent<BoxCollider>().enabled = false;
            Hand.GetComponent<GrabLogic>().ReleasObject();
        }


    }
    void HandleInput()
    {


        bool previousJoint = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetMouseButtonDown(0);
        bool nextJoint = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetMouseButtonDown(1);

        if (previousJoint && selected > 0)
        {
            _joints[selected].GetComponent<MeshRenderer>().material = _baseMaterial;

            selected--;
            _joints[selected].GetComponent<MeshRenderer>().material = _selectedMaterial;
        }
        else if (nextJoint && selected < _joints.Count - 1) {
            _joints[selected].GetComponent<MeshRenderer>().material = _baseMaterial;
            selected++;
            _joints[selected].GetComponent<MeshRenderer>().material = _selectedMaterial;

        }
       

        float direction = 0f;
        if (Input.GetKey(KeyCode.UpArrow)) direction += 1f;
        if (Input.GetKey(KeyCode.DownArrow)) direction -= 1f;

        float deltaAngle = direction * speedDegrees * DegToRad * Time.deltaTime;

        float wheel = Input.mouseScrollDelta.y;
        deltaAngle += wheel * wheelStepDegrees * DegToRad;

        if (deltaAngle != 0f)
        {
            float newTarget = targetAngles[selected] + deltaAngle;
            targetAngles[selected] = hinges[selected].AngleConstraint(newTarget);
        }
    }


    void HandleBaseMovement()
    {
        float inputForward = 0f;
        float inputRight = 0f;
        if (Input.GetKey(KeyCode.W)) inputForward += 1f;
        if (Input.GetKey(KeyCode.S)) inputForward -= 1f;
        if (Input.GetKey(KeyCode.D)) inputRight += 1f;
        if (Input.GetKey(KeyCode.A)) inputRight -= 1f;

        MyVector3 forward = MyVector3.UnitZ;
        MyVector3 right = MyVector3.UnitX;

        Transform cam = cameraTransform;
        if (cam == null && Camera.main != null) cam = Camera.main.transform;

        if (cam != null)
        {
            MyQuaternion camRotation = cam.rotation.ToMyQuaternion();

            forward = Rotation3D.QuaternionRot(MyVector3.UnitZ, camRotation);
            forward.y = 0f;
            forward = forward.Normalized();

            right = Rotation3D.QuaternionRot(MyVector3.UnitX, camRotation);
            right.y = 0f;
            right = right.Normalized();
        }

        MyVector3 direction = forward * inputForward + right * inputRight;

        direction = direction.Normalized();
        baseOffset = baseOffset + direction * (moveSpeed * Time.deltaTime);
    }


    //Update Things
    void MoveAngles()
    {
        float step = speedDegrees * DegToRad * Time.deltaTime;

        for (int i = 0; i < currentAngles.Count; i++)
        {
            float diff = targetAngles[i] - currentAngles[i];

            if (diff > step) currentAngles[i] += step;
            else if (diff < -step) currentAngles[i] -= step;
            else currentAngles[i] = targetAngles[i];
        }
    }

    void ApplyChain()
    {
        for (int i = 0; i < _joints.Count; i++)
        {
            _joints[i].position = (restPositions[i] + baseOffset).ToUnity();
        }

        transform.position = (baseRestPosition + baseOffset).ToUnity();

        MyQuaternion accumulated = MyQuaternion.IdentityQuaternion();

        for (int i = 0; i < _joints.Count - 1; i++)
        {
            MyVector3 worldAxis = Rotation3D.QuaternionRot(localAxes[i].Normalized(), accumulated);
            MyQuaternion q = new MyQuaternion(worldAxis, currentAngles[i]);

            FK.ApplyFK(_joints, q, i);

            accumulated = MyQuaternion.Multiply(q, accumulated).Normalize();
        }
    }

    void UpdateVisualLinks(List<LineRenderer> links, List<Transform> joints)
    {
        for (int index = 0; index < links.Count - 1; index++)
        {
            links[index].SetPosition(0, joints[index].position);
            links[index].SetPosition(1, joints[index + 1].position);
        }
    }
}
