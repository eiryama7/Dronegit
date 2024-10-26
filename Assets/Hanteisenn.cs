using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class Hanteisenn : MonoBehaviour
{
    Transform dodai;
    dodaiContller dodaiContller;
    Rigidbody rb;
    // Start is called before the first frame update
    void Start()
    {
        dodai = this.transform.parent;
        dodaiContller = dodai.gameObject.GetComponent<dodaiContller>();
        //rb = gameObject.GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        this.transform.localPosition -= new Vector3(transform.localPosition.x,0.05f,transform.localPosition.z); 
        if(this.transform.localPosition.y <= 0)
        {
            dodaiContller.longest = 0;
            transform.localPosition = new Vector3(transform.localPosition.x , 20 , transform.localPosition.z);
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.tag != "Player")
        {
            //print("OK");
            dodaiContller.longest = this.transform.localPosition.y;
            this.transform.localPosition = new Vector3(this.transform.localPosition.x,dodaiContller.longest + 2,transform.localPosition.x);
        }

    }
}
