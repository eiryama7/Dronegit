using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class Boomgame : MonoBehaviour
{
    Rigidbody rb;
    Collider col;
    float volume;

    public int HP;
    private int HPMax;

    private int kakaku;

    private const float hpMultiplier = 1.25f;
    // Start is called before the first frame update
void Start()
    {
        col = gameObject.GetComponentInChildren<Collider>();
        Bounds bounds = col.bounds;
        volume = bounds.size.x * bounds.size.y * bounds.size.z;
        HP = (int)(volume * 0.5f * hpMultiplier);
        HPMax = (int)(volume * 0.5f * hpMultiplier);
        kakaku = (int)volume * 10000;
        print(volume);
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
