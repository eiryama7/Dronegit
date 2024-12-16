using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player2HPup : MonoBehaviour
{
    [SerializeField] private int wating;

    private ParticleSystem PT;
    // Start is called before the first frame update
    void Start()
    {
        PT = this.gameObject.GetComponent<ParticleSystem>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void FixedUpdate()
    {
        wating++;
        if(wating > 1000 )//|| gameObject.GetComponent<CapsuleCollider>().enabled == false)
        {
            if(wating == 1001)
            {
                PT.Play();
                this.gameObject.GetComponent<CapsuleCollider>().enabled = true;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.tag == "Player")
        {
            if(other.gameObject.GetComponent<PlayerControllerstick>() != null)
            {
                PlayerControllerstick.PlayerHP = 3;
                this.gameObject.GetComponent<CapsuleCollider>().enabled = false;
                //this.gameObject.GetComponent<MeshRenderer>().enabled = false;
                PT.Stop();
                //PT.Clear();
                wating = 0;
            }
            if(other.gameObject.GetComponent<PlayerContllerKeyboard>() != null)
            {
                PlayerContllerKeyboard.PlayerHP = 3;
                this.gameObject.GetComponent<CapsuleCollider>().enabled = false;
                PT.Stop();
                //PT.Clear();
                //this.gameObject.GetComponent<MeshRenderer>().enabled = false;
                wating = 0;
            }
        }
    }
}
