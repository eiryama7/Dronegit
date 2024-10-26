using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TamaDestroy : MonoBehaviour
{
    public GameObject Player2;

    public static  float Player1HitOK;
    public static float Player2HitOK;
    // Start is called before the first frame update
    void Start()
    {
        Destroy(this.gameObject, 15);
    }

    // Update is called once per frame
    void Update()
    {
    }
    private void OnCollisionEnter(Collision collision)
    {
        Destroy(this.gameObject);
        //print(collision.gameObject.name);
        if(collision.gameObject.name == "Player1")
        {
            
            PlayerControllerstick.Playerscore2 += 10;
            Player2HitOK++;
        }
        if (collision.gameObject.name == "Player2")
        {
            PlayerContllerKeyboard.Playerscore1 += 10;
            Player1HitOK++;
        }
    }
}
