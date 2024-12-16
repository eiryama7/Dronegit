using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Boomhani : MonoBehaviour
{
    TestLuggega testLuggega;

    private TestLuggega parentLuggge;
    // Start is called before the first frame update
    void Start()
    {
        parentLuggge = this.transform.parent.GetComponent<TestLuggega>();
        print(parentLuggge.HPMax);
        print("PlayOK");
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.GetComponent<Boomgame>() != null)
        {
            Boomgame boomgame = other.gameObject.GetComponent<Boomgame>();
            boomgame.HP -= Mathf.RoundToInt(parentLuggge.HPMax) * 10;
            if (transform.parent.tag == "Player")
            {
                boomgame.HP -= 1000;
            }
        }

        if (other.gameObject.GetComponent<TestLuggega>() != null)
        {
            TestLuggega testLuggega = other.gameObject.GetComponent<TestLuggega>();
            testLuggega.HP -= Mathf.RoundToInt(parentLuggge.HPMax);
            if(this.transform.parent.tag == "Player")
            {
                testLuggega.HP -= 100;
            }
            print(parentLuggge.HPMax);
        }
        if(other.tag == "Player")
        {
            testLuggega.HP -= 100;
        }
    }
}
