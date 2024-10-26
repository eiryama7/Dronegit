using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Tamacontller : MonoBehaviour
{
    public GameObject Tama;
    Rigidbody Rigidbody;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            Rigidbody = Instantiate(Tama, this.transform.position, Quaternion.Euler(transform.parent.rotation.x,transform.parent.rotation.y,0)).GetComponent<Rigidbody>();
            Rigidbody.AddForce(Vector3.forward * 1000);
        }
    }
}
