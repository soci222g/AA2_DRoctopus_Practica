using UnityEngine;
using System.Collections.Generic;

public class TestJoint : MonoBehaviour
{

    public Transform baseJoint;
    public Transform ballJoint;
    public Transform endEffector;

    public List<Transform> joints;

    public float targetSwingXDegrees;
    public float targetSwingYDegrees;
    public float targetTwistDegrees;

    public float coneAngleLimit = 60f;
    public float minTwist = -30f;
    public float maxTwist = 30f;

    private MyQuaternion initialJointPosition;
    private MyVector3 Link;

    private bool rotate = true;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        initialJointPosition = ballJoint.rotation.ToMyQuaternion();
        initialJointPosition = initialJointPosition.Normalize();

        Link = endEffector.position.ToMyVector3() - ballJoint.position.ToMyVector3();
        joints.Add(baseJoint);
        joints.Add(ballJoint);
        joints.Add(endEffector);

    }

    // Update is called once per frame
    void Update()
    {

        if (rotate)
        {
            float swingX = targetSwingXDegrees * MyMath.Deg2Rad;
            float swingY = targetSwingYDegrees * MyMath.Deg2Rad;
            float twist = targetTwistDegrees * MyMath.Deg2Rad;

            MyQuaternion requestedSwing = SwingTwist.FromSwingCoordinates(
                new MyVector2(swingX, swingY)
                );

            MyQuaternion requestedTwist = new MyQuaternion(MyVector3.UnitZ, twist);
            MyQuaternion requested = MyQuaternion.Multiply(requestedSwing, requestedTwist);


            float coneLimit = coneAngleLimit * MyMath.Deg2Rad;
            float lowerTwist = minTwist * MyMath.Deg2Rad;
            float upperTwist = maxTwist * MyMath.Deg2Rad;

            BallAndSocket constraint = new BallAndSocket(coneLimit, lowerTwist, upperTwist);

            MyQuaternion constrained = constraint.Constrain(requested);
            FK.ApplyFK(joints, constrained, 1);


            rotate = false;

        }

    }
}
