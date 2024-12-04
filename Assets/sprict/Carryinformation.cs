using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

public class Carryinformation : MonoBehaviour
{
    public string[] ThingsTag = new String[3];

    [SerializeField] private string[] meireis;

    public GameObject[] Goals;
    [SerializeField] int[] meirei0random = new []{Random.Range(0,4),Random.Range(1,4),Random.Range(0,126)};
    [SerializeField] int[] meirei1random = new []{Random.Range(0,4),Random.Range(1,4),Random.Range(0,126)};
    [SerializeField] int[] meirei2random = new []{Random.Range(0,4),Random.Range(1,4),Random.Range(0,126)};
    [SerializeField] public static int[] meireikakutei;
    [SerializeField] public static int kakuteikosuu;
    [SerializeField] public static string kakuteitag;
    private Animator Animator;

    private string meiteitext;

    public static bool Playing;
    public TextMeshProUGUI meirei0; 
    public TextMeshProUGUI meirei1;
    public TextMeshProUGUI meirei2;
    // Start is called before the first frame update
    void Start()
    {
        meirei0random = new []{Random.Range(0,4),Random.Range(1,4),Random.Range(0,126)};
        meirei1random = new []{Random.Range(0,4),Random.Range(1,4),Random.Range(0,126)};
        meirei2random = new []{Random.Range(0,4),Random.Range(1,4),Random.Range(0,126)};
        meireis[0] = ThingsTag[meirei0random[0]] +"を" + meirei0random[1] + "個" + Goals[meirei0random[2]].name + "さんに運べ";
        meireis[1] = ThingsTag[meirei1random[0]] +"を" + meirei1random[1] + "個" + Goals[meirei1random[2]].name + "さんに運べ";
        meireis[2] = ThingsTag[meirei2random[0]] +"を" + meirei2random[1] + "個" + Goals[meirei2random[2]].name + "さんに運べ";
        meirei0.text = meireis[0];
        meirei1.text = meireis[1];
        meirei2.text = meireis[2];
        print(ThingsTag[meirei0random[0]] +"を" + meirei0random[1] + "個" + Goals[meirei0random[2]].name + "さんに運べ");
        print(ThingsTag[meirei1random[0]] +"を" + meirei1random[1] + "個" + Goals[meirei1random[2]].name + "さんに運べ");
        print(ThingsTag[meirei2random[0]] +"を" + meirei2random[1] + "個" + Goals[meirei2random[2]].name + "さんに運べ");
        Animator = this.gameObject.GetComponent<Animator>();
        Playing = false;
        Animator.SetBool("blUp",false);

    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.I))
        {
            
            Debug.Log(meireis[0]);
        }

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            if (Playing == false)
            {
                kakuteikosuu = meirei0random[1];
                kakuteitag = ThingsTag[meirei0random[0]];
                Goals[meirei0random[2]].SetActive(true);
                Goals[meirei0random[2]].SendMessage("Changetext");
                print("select1" + meiteitext);
                Playing = true;
                Animator.SetBool("blUp",true);
            }
            Goals[meirei0random[2]].SendMessage("Changetext");
        }
        if(Input.GetKeyDown(KeyCode.Alpha2))
        {
            if (Playing == false)
            {
                meiteitext = meireis[1];
                kakuteikosuu = meirei1random[1];
                kakuteitag = ThingsTag[meirei1random[0]];
                Goals[meirei1random[2]].SetActive(true);
                Goals[meirei1random[2]].SendMessage("Changetext");
                print("select2" + meiteitext);
                Playing = true;
                Animator.SetBool("blUp",true);
            }
            Goals[meirei1random[2]].SendMessage("Changetext");
        }
        if(Input.GetKeyDown(KeyCode.Alpha3))
        {
            if (Playing == false)
            {
                meiteitext = meireis[2];
                kakuteikosuu = meirei2random[1];
                kakuteitag = ThingsTag[meirei2random[0]];
                Goals[meirei2random[2]].SetActive(true);
                Goals[meirei2random[2]].SendMessage("Changetext");
                SendMessage("Changetext");
                print("select3" + meiteitext);
                Playing = true; 
                Animator.SetBool("blUp",true);
            }
            Goals[meirei2random[2]].SendMessage("Changetext");
        }
    }

    public void shuffle()
    {
        meirei0random = new []{Random.Range(0,4),Random.Range(1,4),Random.Range(0,126)};
        meirei1random = new []{Random.Range(0,4),Random.Range(1,4),Random.Range(0,126)};
        meirei2random = new []{Random.Range(0,4),Random.Range(1,4),Random.Range(0,126)};
        meireis[0] = ThingsTag[meirei0random[0]] +"を" + meirei0random[1] + "個" + Goals[meirei0random[2]].name + "さんに運べ";
        meireis[1] = ThingsTag[meirei1random[0]] +"を" + meirei1random[1] + "個" + Goals[meirei1random[2]].name + "さんに運べ";
        meireis[2] = ThingsTag[meirei2random[0]] +"を" + meirei2random[1] + "個" + Goals[meirei2random[2]].name + "さんに運べ";
    }
}
