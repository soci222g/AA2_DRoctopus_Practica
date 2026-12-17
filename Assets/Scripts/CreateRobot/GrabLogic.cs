using UnityEngine;

public class GrabLogic : MonoBehaviour
{

    public bool Grab = false;

   [SerializeField] private GameObject _refGraber;
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    private void Update()
    {
        
    }
    public void ReleasObject()
    {
        Grab = false;
        if (_refGraber != null)
        {
            _refGraber.GetComponent<Rigidbody>().useGravity = true;
            _refGraber.transform.parent = null;
            _refGraber = null;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log(other.gameObject.layer);

        if(other.gameObject.layer == 6)
        {
            _refGraber = other.gameObject;

            _refGraber.transform.parent = this.gameObject.transform;
            _refGraber.GetComponent<Rigidbody>().useGravity = false;
            Debug.Log("Graaaaaaaaaaab");
        }
    }

   


}
