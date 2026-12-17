using System.Collections.Generic;
using UnityEngine;

public static class FK
{
    public static void ApplyFK(
        List<Transform> joints,
        MyVector3 axis,
        float angle,
        int joint = 0 // index del pivote
        )
    {

        MyVector3 pivot = joints[joint].position.ToMyVector3();

        for (int index = joint + 1; index < joints.Count; index++) {

            MyVector3 pseudoLink = joints[index].position.ToMyVector3() - pivot;
            MyVector3 newPseudoLink = Rotation3D.QuaternionRot(pseudoLink, angle, axis);

            joints[index].position = (pivot + newPseudoLink).ToUnity();

        }

    }

    public static void ApplyFK(
        List<Transform> joints,
        MyQuaternion rotation,
        int joint = 0 // index del pivote
        )
    {

        MyVector3 pivot = joints[joint].position.ToMyVector3();

        for (int index = joint + 1; index < joints.Count; index++)
        {

            MyVector3 pseudoLink = joints[index].position.ToMyVector3() - pivot;
            MyVector3 newPseudoLink = Rotation3D.QuaternionRot(pseudoLink, rotation);

            joints[index].position = (pivot + newPseudoLink).ToUnity();

        }

    }

}
