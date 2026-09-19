using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class fps : MonoBehaviour
{
    int FrameCount;
    float PrevTime;
    float Fps;
    public Text FPS;
    // Start is called before the first frame update
    void Start()
    {
        if (FPS == null) { enabled = false; return; }
        FrameCount = 0;
        PrevTime = Time.realtimeSinceStartup;
        FPS.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (FPS == null) { enabled = false; return; }
        if (Input.GetKey(KeyCode.X) && Input.GetKey(KeyCode.LeftControl))
        {
            FPS.enabled = true;
        }
        FrameCount++;
        float time = Time.realtimeSinceStartup - PrevTime;

        if (time >= 0.5f)
        {
            Fps = FrameCount / time;
            //Debug.Log(Fps);

            FrameCount = 0;
            PrevTime = Time.realtimeSinceStartup;
        }
        FPS.text = Fps.ToString("f2");
    }
}
