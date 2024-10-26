using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class miss : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKey(KeyCode.R) || Input.GetKey("joystick button 0"))
        {
            SceneManager.LoadScene("1-1");

        }
        if(Input.GetKeyDown(KeyCode.T) || Input.GetKey("joystick button 1"))
        {
            SceneManager.LoadScene("menue");
        }
    }
    public void restart()
    {
        SceneManager.LoadScene("1-1");
    }
    public void Exit()
    {
        SceneManager.LoadScene("menue");
    }
}