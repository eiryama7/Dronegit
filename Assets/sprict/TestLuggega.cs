using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestLuggega : MonoBehaviour
{
    public static TestLuggega CurrentCarried { get; private set; }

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

    public LuggageSpecialCondition CurrentCondition { get; private set; } = LuggageSpecialCondition.None;
    public int ConditionOrderId { get; private set; }
    public float ConditionQuality { get; private set; } = 1f;
    public float CurrentCarryMass { get; private set; }

    private float originalMass = 1f;

    private const float hpMultiplier = 1.25f;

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
        Player = GameObject.FindGameObjectWithTag("Player");
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = new Color(0.5333333333333333f,0.4f, 0.2666666666666667f);
        line.endColor = new Color(0.5333333333333333f,0.4f, 0.2666666666666667f);
        rb.linearDamping = 0;
        rb.angularDamping = 0.05f;
        _prevelcity = rb.linearVelocity.magnitude;
        Collider col = this.gameObject.GetComponent<Collider>();
        if (col != null)
        {
            Bounds bounds = col.bounds;
            volume = bounds.size.x * bounds.size.y * bounds.size.z;
        }
        else
        {
            Debug.LogWarning(gameObject.name + " にColliderがないため、荷物質量の既定値を使用します。", gameObject);
            volume = 1f;
        }
        rb.mass = volume;
        originalMass = Mathf.Max(0.01f, rb.mass);
        CurrentCarryMass = originalMass;
        float baseHP = rb.mass * 10;
        thiskakau = (int)baseHP * 10000;
        HP = baseHP * hpMultiplier;
        HPMax = baseHP * hpMultiplier;
        if(thisbox == true)
        {
            HP = 1000 * hpMultiplier;
            HPMax = 1000 * hpMultiplier;
        }

        SpringJoint = this.gameObject.AddComponent<SpringJoint>();
        Destroy(SpringJoint);
        //Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/BigExplosion.prefabをBoomに代入
        //Boom = Resources.Load<ParticleSystem>("BigExplosion");
    }

    // Update is called once per frame
    void Update()
    {
        velocity = rb.linearVelocity.magnitude;
        if (line.positionCount == 2 && Player != null)
        {
            line.SetPosition(0, this.transform.position);
            line.SetPosition(1, Player.transform.position);
        }
        _prevelcity = velocity;
        if (HP <= 0)
        {
            ReleaseCargo();
            print("death");
            //PlayerのGoalyazirusiのGoalsarchをfalseにする
            if(thisbox == false && Player != null)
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
            HP = 1000 * hpMultiplier;
        }
    }
    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.tag == "Player" && JointOK == true)
        {
            AttachToPlayer(collision.gameObject);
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
            ApplyFragileImpact(_prevelcity);
            //print(Speed + "で衝突した");
        }
    }
    void CheckDeath()
    {
            if (HP <= 0)
            {
                ReleaseCargo();
                print("death");
                //PlayerのGoalyazirusiのGoalsarchをfalseにする
                if(thisbox == false && Player != null)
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

    private void AttachToPlayer(GameObject playerObject)
    {
        rbPlayer = playerObject.GetComponent<Rigidbody>();
        if (rbPlayer == null)
        {
            return;
        }

        SpringJoint = GetComponent<SpringJoint>();
        if (SpringJoint == null)
        {
            SpringJoint = gameObject.AddComponent<SpringJoint>();
        }

        Player = playerObject;
        ApplyActiveCondition();

        SpringJoint.connectedBody = rbPlayer;
        SpringJoint.autoConfigureConnectedAnchor = false;
        SpringJoint.spring = CurrentCondition == LuggageSpecialCondition.Heavy ? 3f : 5f;
        SpringJoint.maxDistance = maxDistancethings;
        SpringJoint.enableCollision = true;
        SpringJoint.connectedAnchor = new Vector3(-2.095476e-09f, 5.99026677e-08f, -2.38418551e-07f);
        SpringJoint.anchor = new Vector3(0, 0.5f, 0);

        JointOK = false;
        transform.parent = Player.transform;
        line.positionCount = 2;
        line.SetPosition(0, transform.position);
        line.SetPosition(1, Player.transform.position);

        if (CurrentCondition == LuggageSpecialCondition.Heavy && Carryinformation.Current != null)
        {
            CurrentCarryMass = Carryinformation.Current.HeavyCarryMass;
        }
        else
        {
            CurrentCarryMass = 0.05f;
        }

        rb.mass = CurrentCarryMass;
        rb.linearDamping = 2f;
        if (chachon != null)
        {
            audioSource.PlayOneShot(chachon);
        }

        CurrentCarried = this;
        GoalYazirusi.Goalsarch = true;
        Player.SendMessage("Goaldecide", SendMessageOptions.DontRequireReceiver);
        Carryinformation.NotifyCargoPicked(this);
    }

    private void ApplyActiveCondition()
    {
        if (Carryinformation.TryGetActiveCondition(gameObject, out LuggageSpecialCondition condition, out int orderId))
        {
            if (ConditionOrderId != orderId)
            {
                ConditionQuality = 1f;
            }
            CurrentCondition = condition;
            ConditionOrderId = orderId;
            return;
        }

        CurrentCondition = LuggageSpecialCondition.None;
        ConditionOrderId = 0;
        ConditionQuality = 1f;
    }

    public void ReleaseCargo()
    {
        if (line != null)
        {
            line.positionCount = 0;
        }

        if (rb != null)
        {
            rb.mass = originalMass;
            rb.linearDamping = 0f;
        }
        CurrentCarryMass = originalMass;
        JointOK = true;
        transform.parent = null;

        SpringJoint activeJoint = GetComponent<SpringJoint>();
        if (activeJoint != null)
        {
            Destroy(activeJoint);
        }
        SpringJoint = null;

        if (CurrentCarried == this)
        {
            CurrentCarried = null;
        }
        GoalYazirusi.Goalsarch = false;
    }

    private void ApplyFragileImpact(float impactSpeed)
    {
        if (CurrentCondition != LuggageSpecialCondition.Fragile || Carryinformation.Current == null)
        {
            return;
        }

        float excessSpeed = impactSpeed - Carryinformation.Current.FragileImpactThreshold;
        if (excessSpeed <= 0f)
        {
            return;
        }

        float qualityLoss = excessSpeed * Carryinformation.Current.FragileDamagePerSpeed;
        ConditionQuality = Mathf.Max(Carryinformation.Current.MinimumConditionRewardRate, ConditionQuality - qualityLoss);
    }

    private void OnDestroy()
    {
        if (CurrentCarried == this)
        {
            CurrentCarried = null;
        }
    }
}
