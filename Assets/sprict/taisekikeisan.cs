using System.Collections;
using System.Collections.Generic;
//using UnityEditor.Callbacks;
using UnityEngine;

public class taisekikeisan : MonoBehaviour
{
    Rigidbody rb;
    [SerializeField]float volume;
    [SerializeField] private float HP;
    float velocity;
    float _prevelcity;
    // Start is called before the first frame update
    void Start()
    {
        rb = gameObject.AddComponent(typeof(Rigidbody)) as Rigidbody;
        _prevelcity = rb.linearVelocity.magnitude;
        rb.SetDensity(1f);
        volume = rb.mass;
        print(rb.mass);
        HP = rb.mass * 10; 
    }

    // Update is called once per frame
    void Update()
    {
        velocity = rb.linearVelocity.magnitude;
        _prevelcity = velocity;
    }
    private void OnCollisionEnter(Collision collision)
    {
        print(_prevelcity);
        HP -= _prevelcity;
    }
    
}
