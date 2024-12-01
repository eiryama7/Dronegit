using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Carryinformation : MonoBehaviour
{
    private string[] ThingsTag;

    private string[] meireis;

    private GameObject[] Goals;
    // Start is called before the first frame update
    void Start()
    {
        meireis[0] = ThingsTag[Random.Range(0,4)] +"を" + Random.Range(1,4) + "個" + Goals[Random.Range(0,126)].name + "に運べ";
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.I))
        {
            
            Debug.Log(meireis[0]);
        }
    }
}
