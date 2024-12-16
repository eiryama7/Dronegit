using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Luggagecreate : MonoBehaviour
{
    public GameObject Luggage;
    public sousaku sousaku;
    // Start is called before the first frame update
    void Start()
    {
        Random.InitState(System.DateTime.Now.Millisecond);

        for (int i = 0; i < 5; i++)
        {
            GameObject obj = Instantiate(Luggage, new Vector3(Random.Range(637f, 792f), 63, Random.Range(23f, 154f)), Quaternion.identity);
            //Debug.Log(obj.transform.position);
            sousaku.Luggages[i] = obj.transform;
        }

        if (SceneManager.GetActiveScene().name == "1-1Player2" && this.gameObject.name == "Player2")
        {
            for (int i = 0; i < 5; i++)
            {
                GameObject obj = Instantiate(Luggage, new Vector3(719.02002f, 29.1100006f, 108.389999f), Quaternion.identity);
                sousaku.Luggages[i] = obj.transform;
            }
        }
        if(SceneManager.GetActiveScene().name == "1-1Player2" && this.gameObject.name == "Player1")
        {
            for (int i = 0; i < 5; i++)
            {
                GameObject obj = Instantiate(Luggage, new Vector3(740.02002f, 40.1100006f, 100.389999f), Quaternion.identity);
                sousaku.Luggages[i] = obj.transform;
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
