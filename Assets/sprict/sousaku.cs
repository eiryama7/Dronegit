using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.SceneManagement;

public class sousaku : MonoBehaviour
{
    public Transform Luggage;
    public  List<Transform> Luggages = new List<Transform>(5);
    public float Shortest;
    int Tentative;
    Renderer Renderer;
    Renderer Renderer1;
    Renderer Renderer2;
    Renderer Renderer3;
    bool PlayerOne = false;
    bool PlayerTwo = false;
    // Start is called before the first frame update
    void Start()
    {
        //Luggages = new List<Transform>(5);
        if(SceneManager.GetActiveScene().name == "1-1")
        {
            PlayerOne = true;
        }
        if(SceneManager.GetActiveScene().name == "1-1Player2")
        {
            PlayerTwo =true;
        }
        Renderer1 = transform.GetChild(0).gameObject.GetComponent<Renderer>();
        Renderer2 = transform.GetChild(1).gameObject.GetComponent<Renderer>();
        Renderer3 = transform.GetChild(2).gameObject.GetComponent<Renderer>();
    }

    // Update is called once per frame
    void Update()
    {
        Luggages.RemoveAll(item => item == null);
        for (int miz = 0; miz < Luggages.Count; miz++)
        {   

            if (miz == 0)
            {
               //Shortest = Vector3.Distance(this.transform.position, Luggages[miz].position);
               Shortest = 10000;
            }
            if (Shortest > Vector3.Distance(this.transform.position, Luggages[miz].position))
            {
                Shortest = Vector3.Distance(this.transform.position, Luggages[miz].position);
                this.transform.LookAt(Luggages[miz]);

            }
        }
        /*if (Shortest <= 9 && TestLuggega.catchOK == false)
        {
            Renderer1.enabled = false;
            Renderer2.enabled = false;
            Renderer3.enabled = false;
            
        }
        if (Input.GetKey(KeyCode.R) || Input.GetKey("joystick button 0"))
        {
            Renderer1.enabled = true;
            Renderer2.enabled = true;
            Renderer3.enabled = true;
        }*/
        if(GoalYazirusi.Goalsarch == true && PlayerOne == true)
        {
            //print("yazirusiok");
            Renderer1.enabled = false;
            Renderer2.enabled = false;
            Renderer3.enabled = false;
        }
        if(GoalYazirusi.Goalsarch == false && PlayerOne == true)
        {
            Renderer1.enabled = true;
            Renderer2.enabled = true;
            Renderer3.enabled = true;
        }
    }
}
