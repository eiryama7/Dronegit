using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GoalYazirusi : MonoBehaviour
{
    Renderer Renderer1;
    Renderer Renderer2;
    Renderer Renderer3;
     public static GameObject Goaltarget;
    public static bool Goalsarch = false;
    // Start is called before the first frame update
    void Start()
    {
        Goalsarch = false;
        Renderer1 = transform.GetChild(0).gameObject.GetComponent<Renderer>();
        Renderer2 = transform.GetChild(1).gameObject.GetComponent<Renderer>();
        Renderer3 = transform.GetChild(2).gameObject.GetComponent<Renderer>();
                    Renderer1.enabled = false;
            Renderer2.enabled = false;
            Renderer3.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        //print(Goalsarch);
                    
                    
        
            //print(Goaltarget);
            //print(Goalsarch);
            //this.transform.LookAt(Goaltarget.transform);
        if(Goalsarch == true)
        {
            if(Goaltarget == null)
            {
                Goaltarget = GameObject.Find(gameObject.tag = "Goal");
            }
            this.transform.LookAt(Goaltarget.transform);
            Renderer1.enabled = true;
            Renderer2.enabled = true;
            Renderer3.enabled = true;
        }
        if(Goalsarch == false)
        {
            Goaltarget = null;
            Renderer1.enabled = false;
            Renderer2.enabled = false;
            Renderer3.enabled = false;
        }
    }
}
