using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class resporn : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    private void OnTriggerEnter(Collider collider)
    {
        if(collider.gameObject.tag == "Luggage" && collider.gameObject.GetComponent<SpringJoint>() == null)
        {
            collider.gameObject.transform.position = new Vector3(Random.Range(637f, 792f), 63, Random.Range(23f, 154f));
        }
    }
}
