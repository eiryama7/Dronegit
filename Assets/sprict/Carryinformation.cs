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
    [SerializeField] public int[] meireikakutei;

    private string meiteitext;
    //public TextMeshProUGUI meirei0;
   // public TextMeshProUGUI meirei1;
    //public TextMeshProUGUI meirei2;
    // Start is called before the first frame update
    void Start()
    {
        meirei0random = new []{Random.Range(0,4),Random.Range(1,4),Random.Range(0,126)};
        meirei1random = new []{Random.Range(0,4),Random.Range(1,4),Random.Range(0,126)};
        meirei2random = new []{Random.Range(0,4),Random.Range(1,4),Random.Range(0,126)};
        meireis[0] = ThingsTag[meirei0random[0]] +"を" + meirei0random[1] + "個" + Goals[meirei0random[2]].name + "さんに運べ";
        meireis[1] = ThingsTag[meirei1random[0]] +"を" + meirei1random[1] + "個" + Goals[meirei1random[2]].name + "さんに運べ";
        meireis[2] = ThingsTag[meirei2random[0]] +"を" + meirei2random[1] + "個" + Goals[meirei2random[2]].name + "さんに運べ";
        //meirei0.text = meireis[0];
        //meirei1.text = meireis[1];
        //meirei2.text = meireis[2];
        print(ThingsTag[meirei0random[0]] +"を" + meirei0random[1] + "個" + Goals[meirei0random[2]].name + "さんに運べ");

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
            meiteitext = meireis[0];
            //meireikakuteiにmeirei0randomの配列の値をコピー
            meireikakutei = meirei0random;
            print("select1" + meiteitext);
        }
        if(Input.GetKeyDown(KeyCode.Alpha2))
        {
            meiteitext = meireis[1];
            Array.Copy(meirei1random,meireikakutei,3);
            print("select2" + meiteitext);
        }
        if(Input.GetKeyDown(KeyCode.Alpha3))
        {
            meiteitext = meireis[2];
            Array.Copy(meirei2random,meireikakutei,3);
            print("select3" + meiteitext);
        }
    }
}
