using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class VictoryManager : MonoBehaviour
{
    public List<Transform> boxes = new List<Transform>();
    public List<Transform> platforms = new List<Transform>();

    public GameObject winPanel;
    public MyRobotController robot;
    public ThirdPersonCamera cameraController;

    public float heightTolerance = 0.3f;

    private bool won = false;

    void Start()
    {
        if (winPanel != null) winPanel.SetActive(false);
    }

    void Update()
    {
        if (won) return;
        if (boxes.Count == 0 || boxes.Count != platforms.Count) return;

        for (int i = 0; i < boxes.Count; i++)
        {
            if (!IsOnPlatform(boxes[i], platforms[i])) return;
        }

        Win();
    }

    bool IsOnPlatform(Transform box, Transform platform)
    {
        if (box == null || platform == null) return false;
        if (box.parent != null) return false;

        MyQuaternion rotation = platform.rotation.ToMyQuaternion();
        MyVector3 offset = box.position.ToMyVector3() - platform.position.ToMyVector3();
        MyVector3 local = Rotation3D.QuaternionRot(offset, rotation.Conjugate());

        MyVector3 platformHalf = platform.lossyScale.ToMyVector3() * 0.5f;
        MyVector3 boxHalf = box.lossyScale.ToMyVector3() * 0.5f;

        bool insideX = MyMath.Abs(local.x) <= platformHalf.x;
        bool insideZ = MyMath.Abs(local.z) <= platformHalf.z;

        float restingHeight = platformHalf.y + boxHalf.y;
        bool onTop = MyMath.Abs(local.y - restingHeight) <= heightTolerance;

        return insideX && insideZ && onTop;
    }

    void Win()
    {
        won = true;

        if (robot != null) robot.enabled = false;
        if (cameraController != null) cameraController.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (winPanel != null) winPanel.SetActive(true);
    }

    public void PlayAgain()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
