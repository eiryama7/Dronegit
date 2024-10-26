using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class testcontller : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
            if (Input.GetKeyDown ("joystick button 10")) {
            Debug.Log ("button10");
        }
        if (Input.GetKeyDown ("joystick button 11")) {
            Debug.Log ("button11z");
        }
        if (Input.GetKeyDown ("joystick button 12")) {
            Debug.Log ("button12");
        }
        if (Input.GetKeyDown ("joystick button 13")) {
            Debug.Log ("button13");
        }
        if (Input.GetKeyDown ("joystick button 14")) {
            Debug.Log ("button14");
        }
        if (Input.GetKeyDown ("joystick button 15")) {
            Debug.Log ("button15");
        }
        if (Input.GetKeyDown ("joystick button 16")) {
            Debug.Log ("button16");
        }
        if (Input.GetKeyDown ("joystick button 17")) {
            Debug.Log ("button17");
        }
        if (Input.GetKeyDown ("joystick button 18")) {
            Debug.Log ("button18");
        }
        if (Input.GetKeyDown ("joystick button 19")) {
            Debug.Log ("button19");
        }
        float hori = Input.GetAxis ("Horizontal");
        float vert = Input.GetAxis ("Vertical");
        if(( hori != 0) ||  (vert != 0) ){
            Debug.Log ("stick:"+hori+","+vert );
        }
        //print(Input.GetAxis("D_Pad"));
    }
}
