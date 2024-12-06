using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class Goalrandam : MonoBehaviour
{
    public GameObject[] Goals;
    int Goalintdex;
    public static bool OKGoal = true;
    // Start is called before the first frame update
    void Start()
    {
        Random.InitState(System.DateTime.Now.Millisecond);
        OKGoal = true;
        GoalConller.Luggages1 = 0;
        for( int a = 0 ; a<126 ; a++)
        {
            Goals[a].SetActive(true);
            Goals[a].SetActive(false);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
        /*if(Input.GetKeyDown(KeyCode.I))
        {
            Goalintdex = Random.Range(0,125);
            Goals[Goalintdex].SetActive(true);
        }
        if(Input.GetKeyUp(KeyCode.I))
        {
            Goals[Goalintdex].SetActive(false);
        }*/
    }
    public void Goaldecide()
    {
        if(OKGoal == true)
        {
            OKGoal = false;
            Goalintdex = Random.Range(0,126);
            //Goals[Goalintdex].SetActive(true);
        }
    }
}
