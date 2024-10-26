using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Security.Cryptography.X509Certificates;
using UnityEngine.SocialPlatforms;
using UnityEngine.Animations;
using System.Runtime.CompilerServices;
//using Unity.Mathematics;

public class conpas : MonoBehaviour
{
    public GameObject Player;
    Rigidbody Playerrd;
    public static float Kazeadd = 2;
    float Kazeaddthis;
     public float KazeX = 0.0f;
    public float KazeZ = 0.0f;
     public static bool KazeOK = true;
     public GameObject KAzetarget;
     public GameObject conpasu;
    // public GameObject conpasu2;
    public TextMeshProUGUI Huusoku;
    public ParticleSystem  rain;
    ParticleSystem.EmissionModule rainEmission;
    ParticleSystem.MinMaxCurve rainminmax;
    public int rainning;
    float rainhheavy;
    public GameObject postprosevolume;
    public int bigtaihun;
    public PlayerConllermix playerConllermix;
    // Start is called before the first frame update
    void Start()
    {
        Playerrd = Player.gameObject.GetComponent<Rigidbody>();
        postprosevolume.SetActive(false);
        Kazeaddthis = Kazeadd;
        //this.transform.parent.GetComponent<PlayerConllermix>();
        if(KazeOK == true)
        {
            KazeX = Random.Range(-Kazeaddthis,Kazeaddthis);//X��������
            KazeZ = Random.Range(-Kazeaddthis,Kazeaddthis);//Z��������
            Invoke(nameof(KazeRandam), Random.Range(10, 60));//�������ω��@����
            print(KazeX + KazeZ);
            KAzetarget.transform.position = new Vector3(KazeX * 10000, KAzetarget.transform.position.y , KazeZ * 10000);
            //Invoke(nameof(raintyusen), Random.Range(20,100));
            raintyusen();
        }
        //Time.timeScale = 5;
        rainEmission = rain.emission;
        rainminmax = rainEmission.rateOverTime;
        rainminmax.constant = 0 ;
        //print(this.transform.parent.gameObject.name);
    }

    // Update is called once per frame
    void Update()
    {
        conpasu.transform.LookAt(KAzetarget.transform);
        //conpasu.transform.localRotation = Quaternion.Euler(conpasu.transform.localRotation.x - 90, conpasu.transform.localRotation.y,conpasu.transform.localRotation.z);
        //conpasu2.transform.LookAt(KAzetarget.transform);
        //print(Mathf.Abs(KazeX) * Mathf.Abs(KazeZ));
        if(rainhheavy >= rainminmax.constant)
        {
            rainminmax.constant += 10f;
        }
        if(rainhheavy <= rainminmax.constant)
        {
            rainminmax.constant -= 10f;
        }
        rainEmission.rateOverTime = rainminmax;
        Huusoku.text = "X: " + KazeX + "Z: " + KazeZ;
    }
    void KazeRandam()//�������ω�
    {
        if(KazeOK == true)
        {
            //if(1 == Random.Range(0,2))
            {
                Kazeaddthis = 8;
            }
            //else
            {
                //Kazeaddthis = Kazeadd;
            }
            KazeX = Random.Range(-Kazeaddthis,Kazeaddthis);
            KazeZ = Random.Range(-Kazeaddthis,Kazeaddthis);
            Invoke(nameof(KazeRandam), Random.Range(10, 60));
            KAzetarget.transform.position = new Vector3(KazeX * 100000, KAzetarget.transform.position.y , KazeZ * 100000);
        }
    }
    void Kazebig()
    {


    }
    void raindoing()
    {
        rainhheavy = Random.Range(100.0f,1000.0f);
    }
    void raintyusen()
    {
        Invoke(nameof(raintyusen), Random.Range(10,100));
        rainning = Random.Range(0,2);
        //if(rainning == 1)
        {
            raindoing();
            postprosevolume.SetActive(true);
            playerConllermix.rainning = true;
        }
        //else
        {
            //rainhheavy = 0;
           // postprosevolume.SetActive(false);
            //playerConllermix.rainning = false;
        }
    }
    public void FixedUpdate()
    {
        Playerrd.AddForce(KazeX, 0, KazeZ);
    }
}
