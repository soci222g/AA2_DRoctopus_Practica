using System.Collections.Generic;
using UnityEngine;

public class IKTargetMover : MonoBehaviour
{
    public List<Transform> _targets = new List<Transform>();
    public List<RobotArmIKController> _arms = new List<RobotArmIKController>();

    public float moveSpeed = 3f;
    public Color idleColor = Color.yellow;
    public Color selectedColor = new Color(1f, 0.5f, 0f);
    public Color reachedColor = Color.green;

    [SerializeField] private int selected = 0;

    private List<Renderer> renderers = new List<Renderer>();


    void Start()
    {
        for (int i = 0; i < _targets.Count; i++)
        {
            renderers.Add(_targets[i].GetComponent<Renderer>());
        }
    }

    void Update()
    {
        HandleSelection();
        HandleToggle();
        HandleMovement();
        UpdateColors();
    }

    void HandleSelection()
    {
        if (_targets.Count == 0) return;

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            selected = (selected + 1) % _targets.Count;
        }
    }

    void HandleToggle()
    {
        if (_targets.Count == 0 || selected >= _arms.Count) return;

        if (Input.GetKeyDown(KeyCode.T))
        {
            RobotArmIKController arm = _arms[selected];

            if (arm.target == null) arm.SetTarget(_targets[selected]);
            else arm.ClearTarget();
        }
    }

    void HandleMovement()
    {
        if (_targets.Count == 0) return;

        float x = 0f;
        float y = 0f;
        float z = 0f;

        if (Input.GetKey(KeyCode.D)) x += 1f;
        if (Input.GetKey(KeyCode.A)) x -= 1f;
        if (Input.GetKey(KeyCode.W)) z += 1f;
        if (Input.GetKey(KeyCode.S)) z -= 1f;
        if (Input.GetKey(KeyCode.E)) y += 1f;
        if (Input.GetKey(KeyCode.Q)) y -= 1f;

        MyVector3 direction = new MyVector3(x, y, z).Normalized();
        MyVector3 position = _targets[selected].position.ToMyVector3();

        position = position + direction * (moveSpeed * Time.deltaTime);
        position.y = MyMath.Max(position.y, 0.1f);

        _targets[selected].position = position.ToUnity();
    }

    void UpdateColors()
    {
        for (int i = 0; i < renderers.Count; i++)
        {
            if (renderers[i] == null) continue;

            bool reached = i < _arms.Count && _arms[i].TargetReached;
            Color color = reached ? reachedColor : (i == selected ? selectedColor : idleColor);

            renderers[i].material.color = color;
        }
    }
}
