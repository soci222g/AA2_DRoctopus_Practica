public class BallAndSocket
{
    private float coneAngle;
    private float minTwist;
    private float maxTwist;

    public BallAndSocket(float coneAngle, float minTwist, float maxTwist)
    {
        this.coneAngle = coneAngle;
        this.minTwist = minTwist;
        this.maxTwist = maxTwist;
    }

    public MyQuaternion Constrain(MyQuaternion requested) {

        MyQuaternion q_twist, q_swing;
        SwingTwist.Decompose(requested, out q_swing, out q_twist);

        MyVector2 swing = SwingTwist.GetAxisSwing(q_swing);
        float swingAngle = swing.Magnitude();

        if (swingAngle > coneAngle && swingAngle > 0f) {

            float scale = coneAngle / swingAngle;
            swing = swing * scale;
        }

        float twistAngle = SwingTwist.GetTwistAngle(q_twist);
        twistAngle = SwingTwist.Clamp(twistAngle, minTwist, maxTwist);

        q_swing = SwingTwist.FromSwingCoordinates(swing);
        q_twist = new MyQuaternion(MyVector3.UnitZ, twistAngle);

        MyQuaternion q = MyQuaternion.Multiply(q_swing, q_twist);
        q = q.Normalize();

        return q;

    }
}
