using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class Boomgame : MonoBehaviour
{
    Rigidbody rb;
    MeshCollider col;
    float volume;

    private int HP;
    private int HPMax;
    // Start is called before the first frame update
    void Start()
    {
        rb = gameObject.AddComponent(typeof(Rigidbody)) as Rigidbody;
        col = gameObject.GetComponent<MeshCollider>();
        col.convex = true;
        rb.SetDensity(1f);
        volume = rb.mass;
        HP = (int)volume;
        HPMax = (int)volume;
        rb.useGravity = false;
        print(volume);
        col.convex = false;
        Destroy(rb);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    void OnCollisionEnter(Collision collision)
    {
        if (PlayerConllermix.timeattack == true)
        {
            print(collision.relativeVelocity.magnitude);
            HP -= (int)collision.relativeVelocity.magnitude;
            if(HP <= 0)
            {
                gameObject.AddComponent<Rigidbody>();
                Destroy(gameObject,5f);
            }
        }
    }
}
