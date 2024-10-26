using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class fall : MonoBehaviour
{
    public bool kai;
    // Start is called before the first frame update
    void Start()
    {
        kai= true;
    }

    // Update is called once per frame
    void Update()
    {
        if (PlayerConller.miss == true && kai == true)
        {
            kai = false;
            gameObject.AddComponent<Rigidbody>();
        }
    }
}
