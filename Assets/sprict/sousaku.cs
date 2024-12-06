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
    public List<Transform> Car = new List<Transform>(37);
    public List<Transform> Tree = new List<Transform>(11);
    public List<Transform> Bigthing = new List<Transform>(28);
    public List<Transform> Smallthing = new List<Transform>(86);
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
        Luggages.RemoveAll(item => item ==null);
        Car.RemoveAll(item => item ==null);
        Tree.RemoveAll(item => item ==null);
        Bigthing.RemoveAll(item => item ==null);
        Smallthing.RemoveAll(item => item ==null);
        if (Carryinformation.kakuteitag == null)
        {
            Renderer1.enabled = false;
            Renderer2.enabled = false;
            Renderer3.enabled = false;
        }
        if(Carryinformation.kakuteitag == "Luggage")
        {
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
        }
        if(Carryinformation.kakuteitag == "Car")
        {
            for (int miz = 0; miz < Car.Count; miz++)
            {   

                if (miz == 0)
                {
                    //Shortest = Vector3.Distance(this.transform.position, Luggages[miz].position);
                    Shortest = 10000;
                }
                if (Shortest > Vector3.Distance(this.transform.position, Car[miz].position))
                {
                    Shortest = Vector3.Distance(this.transform.position, Car[miz].position);
                    this.transform.LookAt(Car[miz]);

                }
            } 
        }
        if(Carryinformation.kakuteitag == "Tree")
        {
            for (int miz = 0; miz < Tree.Count; miz++)
            {   

                if (miz == 0)
                {
                    //Shortest = Vector3.Distance(this.transform.position, Luggages[miz].position);
                    Shortest = 10000;
                }
                if (Shortest > Vector3.Distance(this.transform.position, Tree[miz].position))
                {
                    Shortest = Vector3.Distance(this.transform.position, Tree[miz].position);
                    this.transform.LookAt(Tree[miz]);

                }
            } 
        }
        if(Carryinformation.kakuteitag == "Bigthings")
        {
            for (int miz = 0; miz < Bigthing.Count; miz++)
            {   

                if (miz == 0)
                {
                    //Shortest = Vector3.Distance(this.transform.position, Luggages[miz].position);
                    Shortest = 10000;
                }
                if (Shortest > Vector3.Distance(this.transform.position, Bigthing[miz].position))
                {
                    Shortest = Vector3.Distance(this.transform.position, Bigthing[miz].position);
                    this.transform.LookAt(Bigthing[miz]);

                }
            } 
        }
        if(Carryinformation.kakuteitag == "Smallthings")
        {
            for (int miz = 0; miz < Smallthing.Count; miz++)
            {   

                if (miz == 0)
                {
                    //Shortest = Vector3.Distance(this.transform.position, Luggages[miz].position);
                    Shortest = 10000;
                }
                if (Shortest > Vector3.Distance(this.transform.position, Smallthing[miz].position))
                {
                    Shortest = Vector3.Distance(this.transform.position, Smallthing[miz].position);
                    this.transform.LookAt(Smallthing[miz]);

                }
            } 
        }
        if(GoalYazirusi.Goalsarch == true && PlayerOne == true)
        {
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
