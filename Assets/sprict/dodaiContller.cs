using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class dodaiContller : MonoBehaviour
{
    int things;
     public float longest;
    public GameObject Hantei;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        /*things = this.transform.childCount;
        for(int i = 0; i < things ; i++)
        {
            if(i == 0)
            {
                //longest = 0;
            }
            if(longest < this.gameObject.transform.GetChild(i+1).transform.localPosition.y)
            {
                //longest = this.gameObject.transform.GetChild(i+1).transform.localPosition.y;
                //print(longest);
            }
        }*/
        //print(longest);
    }
    private void OnCollisionStay(Collision collision)
    {
        TestLuggega testLuggega = collision.gameObject.GetComponent<TestLuggega>();
        testLuggega.Dodaithimg = true;
    }
}
