using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System;
//using UnityEditor.Timeline;

public class startcoutdown : MonoBehaviour
{
    public GameObject countdowsUI;
    float Maxtime = 3;
    float time;
    public TextMeshProUGUI countdownTimetext;
    public PlayerConllermix playerConllermix;
    bool countdownstart = false;
    conpas conpas;
    public GameObject conpasgemeobj;
    startcoutdown Startcoutdown;
    public AudioSource audioSource;
    public AudioClip start;
    public GameObject player;
    public GameObject [] drones;
    float droneindex;
    sousaku sousaku;
    // Start is called before the first frame update
    void Start()
    {
        droneindex = menue.droneselectindex;
        drones[(int)droneindex].SetActive(true);
        player = drones[(int)droneindex];
        playerConllermix = player.GetComponent<PlayerConllermix>();
        conpasgemeobj = player.transform.Find("kazemoki").gameObject;
        conpas = conpasgemeobj.GetComponent<conpas>();
        sousaku = player.transform.Find("yabirusi").gameObject.GetComponent<sousaku>();
        Startcoutdown = this.gameObject.GetComponent<startcoutdown>();
        //audioSource = countdowsUI.gameObject.GetComponent<AudioSource>();
        countdownTimetext.text ="準備ができたらボタンを押してください";
        playerConllermix.enabled = false;
        sousaku.enabled = false;
        conpas.enabled = false;
        Time.timeScale = 1;
        time = Maxtime;
        //print(droneindex);
    }

    // Update is called once per frame
    void Update()
    {
        if(Input.anyKey)
        {
            countdownstart = true;
        }
        if(countdownstart == true)
        {
            audioSource.PlayOneShot(start);
            time -= Time.deltaTime;
            countdownTimetext.text = Mathf.Ceil(time).ToString();
            if(time <= 0)
            {
                countdowsUI.SetActive(false);
                playerConllermix.enabled = true;
                conpas.enabled = true;
                Time.timeScale = 1;
                Startcoutdown.enabled =false;
                sousaku.enabled = true;
            }
        }
    }
}
