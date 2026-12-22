using UnityEngine;

[RequireComponent(typeof(Animator))]
public class ClawController : MonoBehaviour
{
    private Animator animator;

    void Awake()
    {
        animator = GetComponent<Animator>();
    }

    public void Close()
    {
        animator.SetBool("IsClosed", true);
    }

    public void Open()
    {
        animator.SetBool("IsClosed", false);
    }
}