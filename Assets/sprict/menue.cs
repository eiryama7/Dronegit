using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Transactions;
using TMPro;
using Unity.Mathematics;
using UnityEditor;



//using UnityEditor.Timeline.Actions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
//using UnityEngine.UIElements;

public class menue : MonoBehaviour
{
       public GameObject player1mode;
       public GameObject player2mode;
         public GameObject serekuto;
        public GameObject ExtiBotton;
        public GameObject selectUI;
        public GameObject loading;
        public Slider loadslider;
        public GameObject EXitUI;
        public GameObject difficultUI;
        public string[] texts;
        public string[] difficults;
        public TextMeshProUGUI ditfficulttext;
        float menueindex;
        public TextMeshProUGUI diffcultbuttontext;
        bool difficultselect = false;
        AudioSource audioSource;
        public AudioClip decision;
        public AudioClip undecision;
        public AudioClip selct;
        RawImage introduceRawimage;
        RectTransform introducetrance;
        public GameObject introduceimage;
        public TextMeshProUGUI introducetext;
        public string [] introducetexts;
        public string [] midasitexts;
        public TextMeshProUGUI midasi;
        public Texture [] introduceimages;
        float introduceindex = 0;
        bool introdeucing;
        public GameObject introducegameobj;
        public TextMeshProUGUI pegenumber;
        bool timeattackselect = false;
        bool honkemodeselcet = false;
        public GameObject modeselcet;
        public GameObject [] drones;
        public static float  droneselectindex;
        int dronesindexfalse;
        bool droneselect;
        public GameObject droneselectUI;
        public string [] Droneintroduce;
        public TextMeshProUGUI Dronekitai;
        public CanvasScaler canvasScaler;
       //public GameObject dronegameobj;
          //public  GameObject image;
    // Start is called before the first frame update
    void Start()
    {
        droneselect = false;
        introdeucing = false;
        difficultselect = false;
        introducegameobj.SetActive(false);
        introduceRawimage = introduceimage.gameObject.GetComponent<RawImage>();
        introducetrance = introduceRawimage.gameObject.GetComponent<RectTransform>();
        audioSource = this.gameObject.GetComponent<AudioSource>();
        menueindex = Mathf.Clamp(menueindex,0,2);
        introduceindex = Mathf.Clamp(introduceindex,0,8);
        droneselectindex = Mathf.Clamp(droneselectindex,0,5);
        droneselectindex = 0;
        texts[0] = "初心者向けのモードです\n<space=65>HP<space=65>:<space=10>無限\n<space=79>風<space=78>:<space=10>なし\n<space=17>移動速度<space=9>:<space=10>75%\n<space=55>矢印<space=55>:<space=10>あり";
        texts[1] = "中級者向けのモードです\n<space=64>HP<space=65>:<space=10>100\n<space=79>風<space=78>:<space=10>あり\n<space=48>移動速度<space=9>:<space=10>100%\n<space=55>矢印<space=55>:<space=10>あり";
        texts[2] = "上級者向けのモードです\n<space=-11>HP<space=64>:<space=10>1\n<space=79>風<space=78>:<space=10>強風\n<space=42>移動速度<space=9>:<space=10>125%\n<space=55>矢印<space=55>:<space=10>なし";
        introducetexts[0] = "遊んでいただき\nありがとうございます\nこのゲームはドローンで荷物を届けるゲームです";
        introducetexts[1] = "<size=50>キーボード</size>\nWASDで左右前後移動\nQEで左右回転\nスペースキーで上昇\n左シフトキーで下降\nRキーで荷物を外す\nFキーで点変更\nエスケープキーでポーズ";
        introducetexts[2] ="<size=50>コントローラー</size>\n左スティックで前後左右移動\n右スティック左右で左右回転\n右スティック上下で上昇下降\nAボタンで荷物を外す\nBボタンで視点変更\nメニュボタンでポーズ";
        introducetexts[4] = "このゲームは街に散らばっている荷物を集め指定されたお届け先に配送していくゲームです";
        introducetexts[5] = "一人プレイでは町に散らばった荷物を\n指定の個数集めるタイムを競うモードです\nHPがありHPが0になるとゲームオーバーで爆発します";
        introducetexts[6] = "二人プレイでは制限時間内に荷物を届けるとこで得る得点をより多く集めることを競うモードです\nHPが0になると一定時間動けなくなりまた得点を失ってしまいます";
        introducetexts[7] = "キーボードのKキーまたはコントローラのPBボタンで相手の妨害をできる弾丸を発射できます\nまたこの玉に当たると当たった方向に飛ばされてしまいます";
        introducetexts[8] = "一人プレイの時と違い二人プレイでは荷物の届け先が固定されています(右画像参照)\nまた荷物の位置を示す矢印もありません";
        midasitexts[0] = "はじめに";
        midasitexts[1] = "操作方法1";
        midasitexts[2] = "操作方法2";
        midasitexts[3] ="画面の表示について1";
        midasitexts[4] = "遊び方";
        midasitexts[5] = "一人プレイ";
        midasitexts[6] = "二人プレイ";
        midasitexts[7] = "二人プレイ時の特殊ルール1";
        midasitexts[8] = "二人プレイ時の特殊ルール2";
        Droneintroduce[0] = "<align=left><size=60pix>ノーマル</size>\n操作しやすいバランスのとれた機体です\n初心者におすすめです";
        Droneintroduce[1] = "<align=left><size=60pix>スピード</size>\n最高速度が早く爆速で荷物を届けれます\n最速を目指す人におすすめです";
        Droneintroduce[2] = "<align=left><size=60pix>コントロール</size>\n速度が遅い代わりに操作がしやすいです\nミスなく荷物を届けたい人におすすめです";
        Droneintroduce[3] = "<align=left><size=60pix>パワー</size>\n加速が早く細かく移動する時に早く動けます\n操作に慣れて自信がある人におすすめです";
        Droneintroduce[4] = "<align=left><size=60pix>準備中</size>\nテスト\nノーマルと同じです";
        Droneintroduce[5] = "<align=left><size=60pix>準備中</size>\nテスト\nノーマルと同じです";
        ditfficulttext.text = texts[1];
        loading.SetActive(false);
        EXitUI.SetActive(false);
        difficultUI.SetActive(false);
        selectUI.SetActive(true);
        modeselcet.SetActive(false);
        Application.targetFrameRate = 60;
        //QualitySettings.vSyncCount = 1;
        if(Screen.width/Screen.height < 16/9)
        {
            canvasScaler.matchWidthOrHeight = 0;
        }
        if(Screen.width/Screen.height > 16/9)
        {
            canvasScaler.matchWidthOrHeight = 1;
        }
        print(Screen.currentResolution.width/Screen.currentResolution.height);
    }

    // Update is called once per frame
    void Update()
    {
        //print(droneselectindex);
        droneselectindex = Mathf.Clamp(droneselectindex,0,5);
        menueindex = Mathf.Clamp(menueindex,0,2);
        introduceindex = Mathf.Clamp(introduceindex,0,8/*(int)midasitexts.Count()*/);
        pegenumber.text = (introduceindex + 1).ToString().PadLeft(2,'0') + "/" +"09" ;
        if(Input.GetKeyDown(KeyCode.RightArrow))
        {
            if(difficultselect == true)
            {
                if(menueindex != 2)
                {
                    audioSource.PlayOneShot(selct);
                }
                menueindex++;
            }
            if(introdeucing == true)
            {
                introduceindex++;
                audioSource.PlayOneShot(selct);
            }
            if(droneselect == true)
            {
                droneselectindex++;
                dronesindexfalse = (int)droneselectindex -1 ;
                drones[dronesindexfalse].SetActive(false);
                audioSource.PlayOneShot(selct);
            }

        }
        if(Input.GetKeyDown(KeyCode.LeftArrow))
        {
            if(difficultselect ==true)
            {
                if(menueindex !=0)
                {
                audioSource.PlayOneShot(selct);
                }
                menueindex--;
            }
            if(introdeucing == true)
            {
                introduceindex--;
                audioSource.PlayOneShot(selct);
            }
            if(droneselect == true)
            {
                droneselectindex--;
                dronesindexfalse = (int)droneselectindex + 1;
                drones[dronesindexfalse].SetActive(false);
                audioSource.PlayOneShot(selct);
            }
        }
        if(Input.GetKeyDown(KeyCode.Space) && difficultselect == true)
        {
            Playstart();
            audioSource.PlayOneShot(decision);
        }
        ditfficulttext.text = texts[((int)menueindex)];
        diffcultbuttontext.text = difficults[((int)menueindex)];
        introduceRawimage.texture = introduceimages[(int)introduceindex];
        introducetext.text = introducetexts[(int)introduceindex];
        midasi.text = midasitexts[(int)introduceindex];
        //dronegameobj = drones[droneselectindex];
        if(droneselect == true)
        {
            drones[(int)droneselectindex].SetActive(true);
            Dronekitai.text = Droneintroduce[(int)droneselectindex];
        }
        else
        {
            drones[(int)droneselectindex].SetActive(false);
        }
        if(introduceindex == 3)
        {
            print("ok");
            introducetrance.localPosition = new Vector3(0,15,0);
            introducetrance.localScale = new Vector3(1.3f,1.3f,1);
        }
        else
        {
            introducetrance.localPosition = new Vector3(311.75f,0,0);
            introducetrance.localScale = new Vector3(1,1,1);
        }
        if(droneselectindex < 0)
        {
            droneselectindex = 0;
        }
        if(droneselectindex > 5)
        {
            droneselectindex = 5;
        }
        if(droneselectindex == 0)//ノーマル
        {
            PlayerConllermix.SpeedMax = 20;
            PlayerConllermix.Speed = 25;
            PlayerConllermix.Uppower = 8.5f;
            PlayerConllermix.PlayerDrag = 1;
            PlayerConllermix.PlayerMass = 2;
            PlayerConllermix.KaitenSpeed = 50;
        }
        if(droneselectindex == 1)//スピード　総合的に早い
        {
            PlayerConllermix.SpeedMax = 20 * 1.5f;
            PlayerConllermix.Speed = 25 * 1.5f;
            PlayerConllermix.Uppower = 8.5f *  1.2f;
            PlayerConllermix.PlayerDrag = 0.8f;
            PlayerConllermix.PlayerMass = 1.6f;
            PlayerConllermix.KaitenSpeed = 50 * 1.5f; 
        }
        if(droneselectindex == 2)//操作性
        {
            PlayerConllermix.SpeedMax = 20 * 0.75f;
            PlayerConllermix.Speed = 25;
            PlayerConllermix.Uppower = 8.5f * 1.5f;
            PlayerConllermix.PlayerDrag = 1 * 1.1f;
            PlayerConllermix.PlayerMass = 2 * 1.1f;
            PlayerConllermix.KaitenSpeed = 50 * 1.25f; 
        }
        if(droneselectindex == 3)//パワー　初速度が早い（最高速度までが早い）
        {
            PlayerConllermix.SpeedMax = 20;
            PlayerConllermix.Speed = 25 * 1.75f;
            PlayerConllermix.Uppower = 8.5f * 1.5f;
            PlayerConllermix.PlayerDrag = 1;
            PlayerConllermix.PlayerMass = 2;
            PlayerConllermix.KaitenSpeed = 50;
        }
    }
    public void Palyer1Mode()
    {
        selectUI.SetActive(false);
        modeselcet.SetActive(true);
        audioSource.PlayOneShot(decision);
    }
    public void Playstart()
    {
        difficultselect = false;
        audioSource.PlayOneShot(decision);
        if(menueindex == 0)//イージー
        {
            difficultUI.SetActive(false);
            PlayerConllermix.SpeedMax *= 0.75f;
            PlayerConllermix.Speed *= 0.75f;
            PlayerConllermix.YszisuriOK = true;
            conpas.KazeOK = false;
            PlayerConllermix.PlayerMax = 10000;
            StartCoroutine(Load1play());
            loading.SetActive(true);
        }
        if(menueindex == 1)//ノーマル
        {
            difficultUI.SetActive(false);
            PlayerConllermix.PlayerMax = 100;
            PlayerConllermix.YszisuriOK = true;
            conpas.KazeOK = true;
            PlayerConllermix.YszisuriOK = true;
            conpas.Kazeadd = 2.0f;
            StartCoroutine(Load1play());
            loading.SetActive(true);
        }
        if(menueindex == 2)//ハード
        {
            difficultUI.SetActive(false);
            PlayerConllermix.SpeedMax *= 1.25f;
            PlayerConllermix.Speed *= 1.25f;
            PlayerConllermix.YszisuriOK = false;
            conpas.Kazeadd = 8.0f;
            conpas.KazeOK = true;
            PlayerConllermix.PlayerMax = 1;
            StartCoroutine(Load1play());
            loading.SetActive(true);
        }
    }
    public void Playeasy()
    {
        difficultUI.SetActive(false);
        PlayerConllermix.SpeedMax *= 0.75f;
        PlayerConllermix.Speed *= 0.75f;
        PlayerConllermix.YszisuriOK = true;
        conpas.KazeOK = false;
        PlayerConllermix.PlayerMax = 10000;
        StartCoroutine(Load1play());
        loading.SetActive(true);
    }
    public void Playnormal()
    {
        difficultUI.SetActive(false);
        PlayerConllermix.PlayerMax = 3;
        PlayerConllermix.YszisuriOK = true;
        conpas.KazeOK = true;
        PlayerConllermix.YszisuriOK = true;
        conpas.Kazeadd = 2.0f;
        StartCoroutine(Load1play());
        loading.SetActive(true);
    }
    public void PlayHard()
    {
        difficultUI.SetActive(false);
       PlayerConllermix.SpeedMax *= 1.25f;
       PlayerConllermix.Speed *= 1.25f;
        PlayerConllermix.YszisuriOK = false;
        conpas.Kazeadd = 4.0f;
        conpas.KazeOK = true;
        PlayerConllermix.PlayerMax = 1;
        StartCoroutine(Load1play());
        loading.SetActive(true);
    }
    IEnumerator Load1play()
    {
        AsyncOperation async = SceneManager.LoadSceneAsync("1-1");
        while(!async.isDone)
        {
            loadslider.value = async.progress;
            yield return null;
        }
        
    }
    public void Player2Mode()
    {
        loading.SetActive(true);
        StartCoroutine(Load2play());
        audioSource.PlayOneShot(decision);

    }
    IEnumerator Load2play()
    {
        AsyncOperation async = SceneManager.LoadSceneAsync("1-1Player2");
        while(!async.isDone)
        {
            loadslider.value = async.progress;
            yield return null;
        }
    }
    public void Exit()
    {
        EXitUI.SetActive(true);
        audioSource.PlayOneShot(decision);
    }
    public void ExtiYes()
    {
        Application.Quit();
        audioSource.PlayOneShot(decision);
    }
    public void ExtiNo()
    {
        EXitUI.SetActive(false);
        audioSource.PlayOneShot(undecision);
    }
    public void Select()
    {
        player1mode.SetActive(false);
        player2mode.SetActive(false);
        serekuto.SetActive(false);
        ExtiBotton.SetActive(false);
        this.gameObject.SetActive(false);
        audioSource.PlayOneShot(decision);
    }
    public void SelectExit()
    {
        selectUI.SetActive(true);
        difficultUI.SetActive(false);
        audioSource.PlayOneShot(undecision);
        difficultselect = false;
        timeattackselect = false;
        droneselect = false;
    }
    public void leftarrowbutton()
    {
        if(difficultselect == true)
        {
            if(menueindex !=0 && difficultselect == true)
            {
                audioSource.PlayOneShot(selct);
            }
            menueindex--;
        }
        if(introdeucing == true)
        {
            introduceindex--;
            audioSource.PlayOneShot(selct);
        }
        if(droneselect == true)
        {
            droneselectindex--;
            dronesindexfalse = (int)droneselectindex + 1;
            drones[dronesindexfalse].SetActive(false);
            audioSource.PlayOneShot(selct);
        }
    }
    public void RightArrowbutton()
    {
        if(difficultselect ==true)
        {
            if(menueindex != 2)
            {
                audioSource.PlayOneShot(selct);
            }
            menueindex++;
        }
        if(introdeucing == true)
        {
            introduceindex++;
            audioSource.PlayOneShot(selct);
        }
        if(droneselect == true)
        {
            droneselectindex++;
            dronesindexfalse = (int)droneselectindex -1 ;
            drones[dronesindexfalse].SetActive(false);
            audioSource.PlayOneShot(selct);
        }

    }
    public void introdecebutton()
    {
        introdeucing = true;
        selectUI.SetActive(false);
        introducegameobj.SetActive(true);
        audioSource.PlayOneShot(decision);
    }
    public void introduceExit()
    {
        introdeucing = false;
        selectUI.SetActive(true);
        introducegameobj.SetActive(false);
        audioSource.PlayOneShot(undecision);
    }
    public void timeattackmode()
    {
        PlayerConllermix.timeattack = true;
        //difficultUI.SetActive(true);
        droneselectUI.SetActive(true);
        modeselcet.SetActive(false);
        audioSource.PlayOneShot(decision);
        droneselect = true;
        difficultselect = false;
        //drones[0].SetActive(true);
    }
    public void honkemode()
    {
        //difficultUI.SetActive(true);
        difficultselect = true;
        droneselectUI.SetActive(true);
        modeselcet.SetActive(false);
        audioSource.PlayOneShot(decision);
        droneselect = true;
        difficultselect = false;
        PlayerConllermix.timeattack = false;
        //drones[0].SetActive(true);
    }
    public void dornedecide()
    {
        difficultUI.SetActive(true);
        droneselect = false;
        droneselectUI.SetActive(false);
        difficultselect = true;
        audioSource.PlayOneShot(decision);  
    }
    public void tutorial()
    {
        SceneManager.LoadScene("tutorial");
    }
}
