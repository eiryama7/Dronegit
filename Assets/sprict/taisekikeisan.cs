using System.Collections;
using System.Collections.Generic;
//using UnityEditor.Callbacks;
using UnityEngine;

public class taisekikeisan : MonoBehaviour
{
    Rigidbody rb;
    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.SetDensity(1f);
        float volume = rb.mass;
        print(volume);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
