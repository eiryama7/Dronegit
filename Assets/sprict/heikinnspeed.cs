using System.Collections;
using System.Collections.Generic;
//using UnityEditor.Purchasing;
using UnityEngine;

public class heikinnspeed : MonoBehaviour
{
    private Vector3 _prevPosition;
    Rigidbody rb;
    float velocity;
    float _prevelcity;
    // Start is called before the first frame update
    void Start()
    {
        rb = this.gameObject.GetComponent<Rigidbody>();
        _prevelcity = rb.velocity.magnitude;
    }

    // Update is called once per frame
    void Update()
    {
        velocity = rb.velocity.magnitude;
        //print(velocity);
        _prevelcity = velocity;
        if (Input.GetKeyDown(KeyCode.T))
        {
            print("OK");
        }
    }
    private void OnCollisionEnter()
    {
        //print(_prevelcity);
    }
}
