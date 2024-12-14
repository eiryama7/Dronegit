using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class Boomgame : MonoBehaviour
{
    Rigidbody rb;
    MeshCollider col;
    float volume;

    public int HP;
    private int HPMax;

    private int kakaku;
    // Start is called before the first frame update
    void Start()
    {
        rb = gameObject.AddComponent(typeof(Rigidbody)) as Rigidbody;
        col = gameObject.GetComponent<MeshCollider>();
        col.convex = true;
        rb.SetDensity(1f);
        volume = rb.mass;
        HP = (int)(volume * 0.5f);
        HPMax = (int)(volume * 0.5f);
        kakaku = (int)volume * 10000;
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
            HP -= (int)collision.relativeVelocity.magnitude * 10;
            if(HP <= 0)
            {
                rb = gameObject.AddComponent<Rigidbody>();
                rb.useGravity = true;
                Destroy(gameObject,5f);
                TestLuggega.higaigakuint += kakaku;
            }
        }
    }
}
