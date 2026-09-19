using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Random = UnityEngine.Random;

public class GoalConller : MonoBehaviour
{
   // public static float time;
    public TextMeshProUGUI Nokori1;
    public TextMeshProUGUI Nokori2;
    SpringJoint SpringJoint;
    Rigidbody rb;
    // Start is called before the first frame update
    public static int Luggages1 = 0;
    public int Luggages2;
    public static bool StartOK = false;
    public static int score1;
    public AudioSource audioSource;
    public AudioClip goalon;
    public ParticleSystem goalpariticle;
    public GameObject goalring;
    public GameObject smartphone;
    Carryinformation carryinformation;
    private float tokutenkari;

    private void Awake()
    {
        if (this.name == "Goal1" && SceneManager.GetActiveScene().name == "1-1Player2")
        {
            Nokori1.text = "荷物" + Luggages1 + "個";
        }
        if(this.tag == "Goal" || this.tag == "safe" && SceneManager.GetActiveScene().name == "1-1")
        {
            if(StartOK == false && PlayerConllermix.timeattack == false)
            {
                Nokori1.text = "残り" + "5" + "つ";
                StartOK = true;
            }
            if(StartOK == false && PlayerConllermix.timeattack == true)
            {
                //Nokori1.text = score1 + "P";
                StartOK = true;
            }
            Instantiate(goalring,this.transform.position + new Vector3(0,0.01f,0),Quaternion.identity,this.transform);
        }
        if (this.name == "Goal2" && SceneManager.GetActiveScene().name == "1-1Player2")
        {
            Nokori2.text = "荷物" + Luggages2 + "個";
            print("kakike");
        }
    }

    void Start()
    {
        StartOK = false;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            audioSource = player.GetComponent<AudioSource>();
        }
        Luggages1 = 0;
        Luggages2 = 0;
        //Luggages1 = 0;
        
        Luggages2 = 0;
        score1 =0;
        carryinformation = smartphone.GetComponent<Carryinformation>();

    }

    // Update is called once per frame
    void Update()
    {
        if (PlayerConller.miss == true)
        {
            GetComponent<GoalConller>().enabled = false;
        }
        if(PlayerConllermix.timeattack == true)
        {
            //Nokori1.text =  score1 + "P";
        }
        //print(Luggages1);
        if(this.tag == "Goal" || this.tag == "safe" && SceneManager.GetActiveScene().name == "1-1")
        {
            if(PlayerConllermix.timeattack == false)
            {
                 Nokori1.text = "残り" + (Carryinformation.kakuteikosuu - Luggages1) + "つ";
            }
            if(PlayerConllermix.timeattack == true)
            {
                //Nokori1.text = score1 + "P";
            }
            //Instantiate(goalring,this.transform.position + new Vector3(0,0.01f,0),Quaternion.identity,this.transform);
        }
    }
    private void OnCollisionStay(Collision collision)
    {
        SpringJoint = collision.gameObject.GetComponent<SpringJoint>();
        //audioSource.PlayOneShot(goalon);
        TestLuggega luggega = collision.gameObject.GetComponent<TestLuggega>();
        if (luggega != null && collision.gameObject.tag == Carryinformation.kakuteitag && SpringJoint == null && luggega.liveing == true) //carryinformationの確定したmeireikakuteiの配列の0番目の要素と衝突したオブジェクトのtagが一致している状態thisboxはLugggageがタグそのままになるのでキャンセル
        {
            //print(collision.gameObject.tag);
            //audioSource.PlayOneShot(goalon,0.5f);
            if (this.gameObject.tag == "Goal")
            {
                rb = collision.gameObject.GetComponent<Rigidbody>();
                ++Luggages1;
                
                if(PlayerConllermix.timeattack == true)
                {
                    score1 += 1000;
                    //Nokori1.text =  score1 + "P";
                }
                else
                {
                    Nokori1.text = "残り" + (Carryinformation.kakuteikosuu - Luggages1) + "つ";
                    //print(luggega.HP / luggega.HPMax);
                    if (carryinformation != null)
                    {
                        carryinformation.Addtokuten(luggega);
                    }

                }
                if(PlayerConllermix.timeattack == true)
                {
                    collision.transform.position = new Vector3(Random.Range(637f, 792f), 63, Random.Range(23f, 154f));
                }
                else
                {
                    collision.gameObject.GetComponent<TestLuggega>().enabled = false;
                    Destroy(collision.gameObject,1.5f);
                }
                rb.linearVelocity = Vector3.zero;
                Goalrandam.OKGoal = true;
                if(Luggages1 == Carryinformation.kakuteikosuu && PlayerConllermix.timeattack == false)//ゴールシーンへの遷移はしない、もう一度配達条件のリセットをする(12/2)
                {
                    print(Luggages1 + "=="+ Carryinformation.kakuteikosuu);
                    smartphone.SendMessage("shuffle");
                    this.gameObject.SetActive(false);
                    Luggages1 = 0;
                    Carryinformation.Playing = false;
                    Nokori1.text = "残り" + (Carryinformation.kakuteikosuu - Luggages1)  + "つ" ;
                }
                ParticleSystem newParticle = Instantiate(goalpariticle);
                newParticle.transform.position = this.transform.position;
                newParticle.transform.localRotation = this.transform.rotation;
                newParticle.Play();
                Destroy(newParticle.gameObject, 3.0f);
                luggega.liveing = false;
            }
        }
        if(collision.gameObject.tag == "Luggage" && SpringJoint == null)
        {
            //audioSource.PlayOneShot(goalon,0.1f);
        }
        if(SceneManager.GetActiveScene().name == "tutorial" && collision.gameObject.tag == "Luggage" && SpringJoint == null)
        {
            Destroy(collision.gameObject, 1.5f);
            SceneManager.LoadScene("menue");
        }

        if (luggega != null && SpringJoint == null　&& luggega.liveing == true)
        {
            if (this.name == "Goal1")
            {
                rb = collision.gameObject.GetComponent<Rigidbody>();
                ++Luggages1;
                Nokori1.text = "荷物" + Luggages1 + "個";
                collision.transform.position = new Vector3(Random.Range(637f, 792f), 63, Random.Range(23f, 154f));
                rb.linearVelocity = Vector3.zero;
                PlayerContllerKeyboard.Playerscore1 += 100;
            }       
            if (this.name == "Goal2")
            {
                rb = collision.gameObject.GetComponent<Rigidbody>();
                ++Luggages2;
                Nokori2.text = "荷物" + Luggages2 + "個";
                collision.transform.position = new Vector3(Random.Range(637f, 792f), 63, Random.Range(23f, 154f));
                rb.linearVelocity = Vector3.zero;
                PlayerControllerstick.Playerscore2 += 100;
            }
        }
    }
    public void Changetext()
    {
        Nokori1.text = "残り" + (Carryinformation.kakuteikosuu - Luggages1) + "つ";
        print(Carryinformation.kakuteikosuu);
        print(Carryinformation.kakuteitag);
    }
}
