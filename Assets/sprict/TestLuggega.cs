using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestLuggega : MonoBehaviour
{
    Rigidbody rb;
    SpringJoint SpringJoint;
    Rigidbody rbPlayer;
    public bool JointOK = true;
    LineRenderer line;
    GameObject Player;
    static public bool catchOK = true;
    float maxDistancethings;
    public  bool thisbox = false;
    public bool Dodaithimg = false;
    AudioSource audioSource;
    [SerializeField]public float volume;
    [SerializeField]public float HP;
    public float HPMax;
    float velocity;
    float _prevelcity;
    public ParticleSystem Boom;

    private int particlecount;
    public bool liveing = true;
    AudioClip chachon;
    [SerializeField]bool death = false;

    private GameObject thisboomhani;

    public GameObject honboomhani;

    [SerializeField] private int thiskakau;

    [SerializeField] public static int higaigakuint;
    // Start is called before the first frame update
    void Start()
    {
        thisbox = false;
        Dodaithimg = false;
        liveing = true;
        death = false;
        higaigakuint = 0;
        audioSource = this.gameObject.AddComponent<AudioSource>().GetComponent<AudioSource>();
        if(this.gameObject.name == "Luggage(Clone)")
        {
            maxDistancethings = 1.5f;
            thisbox = true;
        }
        else
        {
            maxDistancethings = 4.0f;
        }
        this.gameObject.name = "Luggage(Clone)";
        //this.gameObject.tag = "Luggage";
        rb = this.gameObject.GetComponent<Rigidbody>();
        if(rb == null)
        {
            this.gameObject.AddComponent<Rigidbody>();
            rb = this.gameObject.GetComponent<Rigidbody>();
        }
        line = this.GetComponent<LineRenderer>();
        if(line == null)
        {
            this.gameObject.AddComponent<LineRenderer>();
            line = this.GetComponent<LineRenderer>();
        }
        line.startWidth = 0.125f;
        line.endWidth = 0.125f;
        line.positionCount = 0;
        Player = GameObject.Find("Player");
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = new Color(0.5333333333333333f,0.4f, 0.2666666666666667f);
        line.endColor = new Color(0.5333333333333333f,0.4f, 0.2666666666666667f);
        rb.mass = 1;
        rb.drag = 0;
        rb.angularDrag = 0.05f;
        _prevelcity = rb.velocity.magnitude;
        rb.SetDensity(1f);
        volume = rb.mass;
        //print(rb.mass);
        HP = rb.mass * 10;
        HPMax = rb.mass * 10;
        thiskakau = (int)HPMax * 10000;
        if(thisbox == true)
        {
            HP = 1000;
            HPMax = 1000;
        }

        SpringJoint = this.gameObject.AddComponent<SpringJoint>();
        Destroy(SpringJoint);
        //Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/BigExplosion.prefabをBoomに代入
        //Boom = Resources.Load<ParticleSystem>("BigExplosion");
    }

    // Update is called once per frame
    void Update()
    {
        velocity = rb.velocity.magnitude;
        if (line.positionCount == 2)
        {
            line.SetPosition(0, this.transform.position);
            line.SetPosition(1, Player.transform.position);
        }
        if (Input.GetKey(KeyCode.R) && JointOK == false || Input.GetKey("joystick button 0") && JointOK == false)
        {
            JointOK = true;
            //Destroy(SpringJoint);
            //line.positionCount = 0;
            // rb.mass = 1;
            // rb.drag = 0;
        }
        _prevelcity = velocity;
        if (HP <= 0)
        {
            line.positionCount = 0;
            rb.mass = 1;
            rb.drag = 0;
            JointOK = true;
            transform.parent = null;
            Destroy(SpringJoint);
            print("death");
            //PlayerのGoalyazirusiのGoalsarchをfalseにする
            if(thisbox == false)
            {
                Player.SendMessage("Goaldecide");
            }
            
            if(particlecount == 1)
            {
                thisboomhani = Instantiate(honboomhani, this.transform.position, this.transform.rotation, this.transform);
                higaigakuint += thiskakau;
            }
            if(particlecount >= 0 && particlecount <= 1)
            {
                ParticleSystem newParticle = Instantiate(Boom);
                newParticle.transform.position = this.transform.position;
                newParticle.transform.localScale = new Vector3(2, 2, 2);
                newParticle.Play();
                Destroy(newParticle.gameObject, 1.5f);
            }
            Destroy(this.gameObject, 3.0f);
            HP = 0;
            particlecount++;
        }

        if (thisbox == true)
        {
            HP = 1000;
        }
    }
    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.tag == "Player" && JointOK == true)
        {
            if(this.gameObject.GetComponent<SpringJoint>() == null)
            {
                SpringJoint = this.gameObject.AddComponent<SpringJoint>();
            }
            //SpringJoint = this.gameObject.AddComponent<SpringJoint>();
            rbPlayer = collision.gameObject.GetComponent<Rigidbody>();
            SpringJoint.connectedBody = rbPlayer;
            SpringJoint.autoConfigureConnectedAnchor = false;
            SpringJoint.spring = 5;
            JointOK = false;
            SpringJoint.maxDistance = maxDistancethings;
            SpringJoint.enableCollision = true;
            Player = GameObject.Find(collision.gameObject.name);
            this.transform.parent = Player.gameObject.transform;
            line.positionCount = 2;
            line.SetPosition(0, this.transform.position);
            line.SetPosition(1, Player.transform.position);
            rb.mass = 0.05f;
            rb.drag = 2;
            audioSource.PlayOneShot(chachon);

            GoalYazirusi.Goalsarch = true;
            Player.SendMessage("Goaldecide");
            SpringJoint.connectedAnchor = new Vector3(-2.095476e-09f,5.99026677e-08f,-2.38418551e-07f);  
            SpringJoint.anchor = new Vector3(0, 0.5f, 0); 

        }
        if(Dodaithimg == true && this.gameObject.GetComponent<SpringJoint>() == null)
        {
            //this.gameObject.transform.parent =  GameObject.Find("Dodai").transform;
            Dodaithimg = true;
            if(collision.gameObject.name == "Luggage(Clone)" && collision.gameObject.GetComponent<TestLuggega>().JointOK == true && Dodaithimg == true)
            {
                TestLuggega testLuggega = collision.gameObject.GetComponent<TestLuggega>();
                testLuggega.Dodaithimg = true;
            }
        }
        if(collision.gameObject.name != "Dodai" && JointOK == true)
        {
            if(collision.gameObject.name == "Luggage(Clone)")
            {

            }
            else
            {
                Dodaithimg = false;
                this.gameObject.transform.parent = null;
            }
        }
    }
    private void OnCollisionEnter(Collision collision)
    {
        CheckDeath();
        if (collision.gameObject.tag != "Player")
        {
            //float Speed = rb.velocity.magnitude;
            if (_prevelcity >= 2.5f)
            {
                HP -= _prevelcity;
            }
            //print(Speed + "で衝突した");
        }
    }
    void CheckDeath()
    {
            if (HP <= 0)
            {
                line.positionCount = 0;
                rb.mass = 1;
                rb.drag = 0;
                JointOK = true;
                transform.parent = null;
                Destroy(SpringJoint);
                print("death");
                //PlayerのGoalyazirusiのGoalsarchをfalseにする
                if(thisbox == false)
                {
                    Player.SendMessage("Goaldecide");
                }
                if(death == false)
                {
                    for(int i = 0 ; i <= 6; i++)
                    {
                        if(i == 1)
                        { 
                            thisboomhani = Instantiate(honboomhani, this.transform.position, this.transform.rotation, this.transform); 
                            higaigakuint += thiskakau;
                        }
                        if(i <= 5)
                        {
                            ParticleSystem newParticle = Instantiate(Boom);
                            newParticle.transform.position = this.transform.position;
                            newParticle.transform.localScale = new Vector3(2, 2, 2);
                            newParticle.Play();
                            Destroy(newParticle.gameObject, 1.5f);
                        }
                        Destroy(this.gameObject, 3.0f);
                        HP = 0;
                        death = true;
                    }
                }
                /*if(particlecount == 1)
                {
                    thisboomhani = Instantiate(honboomhani, this.transform.position, this.transform.rotation, this.transform);
                    higaigakuint += thiskakau;
                }
                if(particlecount >= 0 && particlecount <= 5)
                {
                    ParticleSystem newParticle = Instantiate(Boom);
                    newParticle.transform.position = this.transform.position;
                    newParticle.transform.localScale = new Vector3(2, 2, 2);
                    newParticle.Play();
                    Destroy(newParticle.gameObject, 1.5f);
                }
                Destroy(this.gameObject, 3.0f);
                HP = 0;
                particlecount++;*/
            }
    }
}
