using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.Video;
using Random = UnityEngine.Random;

public class Carryinformation : MonoBehaviour
{
    public string[] ThingsTag = new String[3];

    [SerializeField] private string[] meireis;

    public GameObject[] Goals;
    [SerializeField] private int[] meirei0random;
    [SerializeField] int[] meirei1random;
    [SerializeField] int[] meirei2random;
    [SerializeField] public  int[] meireikakutei;
    [SerializeField] public static int kakuteikosuu;
    [SerializeField] public static string kakuteitag;
    int kakuteitagindex;
    private Animator Animator;

    private string meiteitext;

    public static bool Playing;
    [SerializeField]public int[] tokuten = new int[5]{750,1500,700,800,300};
    [SerializeField] private string[] JPnimotu;
    [SerializeField] private string[] Goalnames;
    public static float totalYen;
    public TextMeshProUGUI meirei0; 
    public TextMeshProUGUI meirei1;
    public TextMeshProUGUI meirei2;

    private int cycel;

    public TextMeshProUGUI nokoricycel;

    [SerializeField] private GameObject Image1;
    [SerializeField] private GameObject Image2;
    [SerializeField] private GameObject Image3;

    private VideoPlayer VPImage1;
    private VideoPlayer VPImage2;
    private VideoPlayer VPImage3;
    [SerializeField] private int GoalYen = 5000;

    [SerializeField] private List<VideoClip> Movese = new List<VideoClip>();

    private bool doingcontroller;

    private bool doing;
    // Start is called before the first frame update
    void Start()
    {
        doing = false;
        if (PlayerConllermix.timeattack == true)
        {
            this.gameObject.SetActive(false);
        }
        doingcontroller = false;
        totalYen = 0;
        VPImage1 = Image1.GetComponent<VideoPlayer>();
        VPImage2 = Image2.GetComponent<VideoPlayer>();
        VPImage3 = Image3.GetComponent<VideoPlayer>();
        cycel = 3;
        kakuteitag = null;
        tokuten = new int[5]{750,1500,700,800,300};
        meirei0random = new []{Random.Range(0,5),Random.Range(1,4),Random.Range(0,126)};
        meirei1random = new []{Random.Range(0,5),Random.Range(1,4),Random.Range(0,126)};
        meirei2random = new []{Random.Range(0,5),Random.Range(1,4),Random.Range(0,126)};
        print(tokuten[meirei0random[0]] * meirei0random[1]);
        meireis[0] = "1." + Goalnames[meirei0random[2]] + "さん\n" + JPnimotu[meirei0random[0]] + "<space=30>" + meirei0random[1] + "個" + "\n最大報酬" +
                     tokuten[meirei0random[0]] * meirei0random[1] + "円";
        meireis[1] = "2." + Goalnames[meirei1random[2]] + "さん\n" + JPnimotu[meirei1random[0]] + "<space=30>" + meirei1random[1] + "個" + "\n最大報酬" +
                     tokuten[meirei1random[0]] * meirei1random[1] + "円";
        meireis[2] = "3." + Goalnames[meirei2random[2]] + "さん\n" + JPnimotu[meirei2random[0]] + "<space=30>" + meirei2random[1] + "個" + "\n最大報酬" +
                     tokuten[meirei2random[0]] * meirei2random[1] + "円";
        meirei0.text = meireis[0];
        meirei1.text = meireis[1];
        meirei2.text = meireis[2];
        print(ThingsTag[meirei0random[0]] +"を" + meirei0random[1] + "個" + Goals[meirei0random[2]].name + "さんに運べ");
        print(ThingsTag[meirei1random[0]] +"を" + meirei1random[1] + "個" + Goals[meirei1random[2]].name + "さんに運べ");
        print(ThingsTag[meirei2random[0]] +"を" + meirei2random[1] + "個" + Goals[meirei2random[2]].name + "さんに運べ");
        Animator = this.gameObject.GetComponent<Animator>();
        Playing = false;
        if(PlayerConllermix.timeattack == false)
        {
            nokoricycel.text = "残り" + (GoalYen - totalYen) + "円";
        }
        else
        {
            nokoricycel.text = null;
        }
        Animator.SetBool("blUp",false);
        VPImage1.clip = Movese[meirei0random[0]];
        VPImage2.clip = Movese[meirei1random[0]];
        VPImage3.clip = Movese[meirei2random[0]];
    }

    // Update is called once per frame
    void Update()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        float vertical2 = Input.GetAxis("Vertical2");
        float horizontal2 = Input.GetAxis("Horizontal2");
        nokoricycel.text = "残り" + (GoalYen-totalYen) + "円";
        if (Input.GetKeyDown(KeyCode.I))
        {
            
            Debug.Log(meireis[0]);
        }

        if (horizontal != 0 || vertical != 0 || horizontal2 != 0 || vertical != 0)
        {
            doingcontroller = true;
        }

        if (Input.GetKey((KeyCode.A)) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.W))
        {
            doingcontroller = false;
        }

        if (doingcontroller == true && doing == false)
        {

            meireis[0] = "B." + Goalnames[meirei0random[2]] + "さん\n" + JPnimotu[meirei0random[0]] + "<space=30>" + meirei0random[1] + "個" + "\n最大報酬" +
                         tokuten[meirei0random[0]] * meirei0random[1] + "円";
            meireis[1] = "Y." + Goalnames[meirei1random[2]] + "さん\n" + JPnimotu[meirei1random[0]] + "<space=30>" + meirei1random[1] + "個" + "\n最大報酬" +
                         tokuten[meirei1random[0]] * meirei1random[1] + "円";
            meireis[2] = "X." + Goalnames[meirei2random[2]] + "さん\n" + JPnimotu[meirei2random[0]] + "<space=30>" + meirei2random[1] + "個" + "\n最大報酬" +
                         tokuten[meirei2random[0]] * meirei2random[1] + "円";
            meirei0.text = meireis[0];
            meirei1.text = meireis[1];
            meirei2.text = meireis[2];
        }

        if (doingcontroller == false && doing == false)
        {
            meireis[0] = "1." + Goalnames[meirei0random[2]] + "さん\n" + JPnimotu[meirei0random[0]] + "<space=30>" + meirei0random[1] + "個" + "\n最大報酬" +
                         tokuten[meirei0random[0]] * meirei0random[1] + "円";
            meireis[1] = "2." + Goalnames[meirei1random[2]] + "さん\n" + JPnimotu[meirei1random[0]] + "<space=30>" + meirei1random[1] + "個" + "\n最大報酬" +
                         tokuten[meirei1random[0]] * meirei1random[1] + "円";
            meireis[2] = "3." + Goalnames[meirei2random[2]] + "さん\n" + JPnimotu[meirei2random[0]] + "<space=30>" + meirei2random[1] + "個" + "\n最大報酬" +
                         tokuten[meirei2random[0]] * meirei2random[1] + "円";
            meirei0.text = meireis[0];
            meirei1.text = meireis[1];
            meirei2.text = meireis[2];
        }
            
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKey("joystick button 1"))
        {
            if (Playing == false)
            {
                kakuteikosuu = meirei0random[1];
                kakuteitag = ThingsTag[meirei0random[0]];
                kakuteitagindex = meirei0random[0];
                Goals[meirei0random[2]].SetActive(true);
                Goals[meirei0random[2]].SendMessage("Changetext");
                print("select1" + meiteitext);
                Playing = true;
                Animator.SetBool("blUp", true);
                VPImage1.clip = Movese[meirei0random[0]];
                doing = true;
            }
            Goals[meirei0random[2]].SendMessage("Changetext");
            transform.SetAsFirstSibling();
        }
        if(Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKey("joystick button 3"))
        {
            if (Playing == false)
            {
                meiteitext = meireis[1];
                kakuteikosuu = meirei1random[1];
                kakuteitag = ThingsTag[meirei1random[0]];
                kakuteitagindex = meirei1random[0];
                Goals[meirei1random[2]].SetActive(true);
                Goals[meirei1random[2]].SendMessage("Changetext");
                print("select2" + meiteitext);
                Playing = true;
                Animator.SetBool("blUp",true);
                meirei0.text = meiteitext;
                VPImage1.clip = Movese[meirei1random[0]];
                doing = true;
            }
            Goals[meirei1random[2]].SendMessage("Changetext");
            transform.SetAsFirstSibling();
        }
        if(Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKey("joystick button 2"))
        {
            if (Playing == false)
            {
                meiteitext = meireis[2];
                kakuteikosuu = meirei2random[1];
                kakuteitag = ThingsTag[meirei2random[0]];
                kakuteitagindex = meirei2random[0];
                Goals[meirei2random[2]].SetActive(true);
                Goals[meirei2random[2]].SendMessage("Changetext");
                SendMessage("Changetext");
                print("select3" + meiteitext);
                Playing = true; 
                Animator.SetBool("blUp",true);
                meirei0.text = meiteitext;
                VPImage1.clip = Movese[meirei2random[0]];
                doing = true;
            }
            Goals[meirei2random[2]].SendMessage("Changetext");
            transform.SetAsFirstSibling();
        }
        if(GoalYen - totalYen <= 0)
        {
            nokoricycel.text = "最後まで終わらそう！";
        }
    }

    public void shuffle()
    {
        transform.SetAsLastSibling();
        doing = false;
        meirei0random = new []{Random.Range(0,5),Random.Range(1,4),Random.Range(0,126)};
        meirei1random = new []{Random.Range(0,5),Random.Range(1,4),Random.Range(0,126)};
        meirei2random = new []{Random.Range(0,5),Random.Range(1,4),Random.Range(0,126)};
        meireis[0] = "1." + Goalnames[meirei0random[2]] + "さん\n" + JPnimotu[meirei0random[0]] + "<space=30>" + meirei0random[1] + "個" + "\n最大報酬" +
                     tokuten[meirei0random[0]] * meirei0random[1] + "円";
        meireis[1] = "2." + Goalnames[meirei1random[2]] + "さん\n" + JPnimotu[meirei1random[0]] + "<space=30>" + meirei1random[1] + "個" + "\n最大報酬" +
                     tokuten[meirei1random[0]] * meirei1random[1] + "円";
        meireis[2] = "3." + Goalnames[meirei2random[2]] + "さん\n" + JPnimotu[meirei2random[0]] + "<space=30>" + meirei2random[1] + "個" + "\n最大報酬" +
                     tokuten[meirei2random[0]] * meirei2random[1] + "円";
        meirei0.text = meireis[0];
        meirei1.text = meireis[1];
        meirei2.text = meireis[2];
        kakuteikosuu = 0;
        kakuteitag = null;
        Animator.SetBool("blUp",false);
        nokoricycel.text = "残り" + (GoalYen - totalYen) + "円";
        VPImage1.clip = Movese[meirei0random[0]];
        VPImage2.clip = Movese[meirei1random[0]];
        VPImage3.clip = Movese[meirei2random[0]];
        if (GoalYen - totalYen <= 0)
        {
            SceneManager.LoadScene("Goal");
        }
    }

    public void Addtokuten(float luHPpercent)
    {
        float karitokuten = tokuten[kakuteitagindex] * luHPpercent;
        totalYen += (float)Math.Round(karitokuten,0,MidpointRounding.AwayFromZero);
        //print(luHPpercent);
        print(luHPpercent);
    }

    public void Decide1()
    {
        if (Playing == false)
        {
            kakuteikosuu = meirei0random[1];
            kakuteitag = ThingsTag[meirei0random[0]];
            kakuteitagindex = meirei0random[0];
            Goals[meirei0random[2]].SetActive(true);
            Goals[meirei0random[2]].SendMessage("Changetext");
            print("select1" + meiteitext);
            Playing = true;
            Animator.SetBool("blUp", true);
            VPImage1.clip = Movese[meirei0random[0]];
            doing = true;
        }
        Goals[meirei0random[2]].SendMessage("Changetext");
        transform.SetAsFirstSibling();
    }
    public void Decide2()
    {
        if (Playing == false)
        {
            meiteitext = meireis[1];
            kakuteikosuu = meirei1random[1];
            kakuteitag = ThingsTag[meirei1random[0]];
            kakuteitagindex = meirei1random[0];
            Goals[meirei1random[2]].SetActive(true);
            Goals[meirei1random[2]].SendMessage("Changetext");
            print("select2" + meiteitext);
            Playing = true;
            Animator.SetBool("blUp",true);
            meirei0.text = meiteitext;
            VPImage1.clip = Movese[meirei1random[0]];
            doing = true;
        }
        Goals[meirei1random[2]].SendMessage("Changetext");
        transform.SetAsFirstSibling();
    }
    public void Decide3()
    {
        if (Playing == false)
        {
            meiteitext = meireis[2];
            kakuteikosuu = meirei2random[1];
            kakuteitag = ThingsTag[meirei2random[0]];
            kakuteitagindex = meirei2random[0];
            Goals[meirei2random[2]].SetActive(true);
            Goals[meirei2random[2]].SendMessage("Changetext");
            SendMessage("Changetext");
            print("select3" + meiteitext);
            Playing = true; 
            Animator.SetBool("blUp",true);
            meirei0.text = meiteitext;
            VPImage1.clip = Movese[meirei2random[0]];
            doing = true;
        }
        Goals[meirei2random[2]].SendMessage("Changetext");
        transform.SetAsFirstSibling();
    }
}
