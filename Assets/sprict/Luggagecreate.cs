using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
