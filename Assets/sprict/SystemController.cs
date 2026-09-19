using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UIElements;

public class SystemController : MonoBehaviour
{
    Rigidbody rbPlayer1;
    Rigidbody rbPlayer2;
    public static float hun;
    public static float byou;
    public float time;
    public TextMeshProUGUI Timetext;
    float KazeX;
    float KazeZ;
    public int PlayerHP1;
    public int PlayerHP2;
    public Text Player1HPtext;
    public Text Player2HPtext;
    public bool PlayerOne = false;
    bool isKeyboardConnected;
    public Text Text;
    public static bool TwoPlayer = false;
    public GameObject Player1GameObject;
    public GameObject Player2GameObject;
    public TextMeshProUGUI Deatimetext1;
    public TextMeshProUGUI Deatimetext2;
    public float Deathtime1 = 10;
    public float Deathtime2 = 10;
    public ParticleSystem particle;
    public float particlecount1;
    public float particlecount2;
    public TextMeshProUGUI prepaer1UI;
    public TextMeshProUGUI prepaer2UI;
    public TextMeshProUGUI prepaerconutdown;
    public GameObject playing;
    public GameObject countdown;
    bool PlayOK1 = false;
    bool PlayOK2 = false;
    public GameObject Player1;
    public GameObject Player2;
    PlayerControllerstick playerControllerstick;
    PlayerContllerKeyboard playerContllerKeyboard;
    bool PlayOKAll;
    float conutdowstime;
    public GameObject pauseUI;

    // Start is called before the first frame update
    void Start()
    {
        PlayOK1 = false;
        PlayOK2 = false;
        Time.timeScale = 1;
        conutdowstime = 3;
        Deatimetext1.enabled = false;
        Deatimetext2.enabled = false;
        //playing.SetActive(false);
        prepaerconutdown.enabled = false;
        Random.InitState(System.DateTime.Now.Millisecond); 
        rbPlayer1 = GameObject.Find("Player1").GetComponent<Rigidbody>();
        rbPlayer2 = GameObject.Find("Player2").GetComponent<Rigidbody>();
        playerContllerKeyboard = Player1.GetComponent<PlayerContllerKeyboard>();
        playerControllerstick = Player2.GetComponent<PlayerControllerstick>();
        playerContllerKeyboard.enabled = false;
        playerControllerstick.enabled = false;
        PlayOK1 = false;
        PlayOK2 = false;
        Player1GameObject = GameObject.Find("Player1");
        Player2GameObject = GameObject.Find("Player2");
        prepaer1UI.color = new Color32(0,0,0,255);
        prepaer2UI.color = new Color32(0,0,0,255);
        prepaer1UI.text = "準備ができたら\nキーボードのボタンを\n押してください";
        prepaer2UI.text = "準備ができたら\nコントローラのボタンを\n押してください";
        
        if (GameObject.Find("Player2") != null)
        {
            print("ok");
            TwoPlayer = true;
        }
        KazeX = Random.Range(-1.5f, 1.5f);//X��������
        KazeZ = Random.Range(-1.5f, 1.5f);//Z��������
        Invoke(nameof(KazeRandam), Random.Range(10, 60));//�������ω��@����
    }

    // Update is called once per frame
    void Update()
    {
        if(PlayOKAll == true)
        {
            time -= Time.deltaTime;//�^�C�}�[
        }
        hun = time / 60;
        byou = time % 60;
        Timetext.text = Mathf.Floor(hun).ToString() + "分" + Mathf.Floor(byou).ToString("f0") + "秒";
        if(Input.anyKey && !Input.GetKey("joystick button 0")&& !Input.GetKey("joystick button 1")&& !Input.GetKey("joystick button 2")&& !Input.GetKey("joystick button 3")&& !Input.GetKey("joystick button 4")&& !Input.GetKey("joystick button 5")&& !Input.GetKey("joystick button 6")&& !Input.GetKey("joystick button 7")&& !Input.GetKey("joystick button 8")&& !Input.GetKey("joystick button 9")&& !Input.GetKey("joystick button 10")&& !Input.GetKey("joystick button 11")&& !Input.GetKey("joystick button 12")&& !Input.GetKey("joystick button 13")&& !Input.GetKey("joystick button 14")&& !Input.GetKey("joystick button 15")&& !Input.GetKey("joystick button 16")&& !Input.GetKey("joystick button 17")&& !Input.GetKey("joystick button 18")&& !Input.GetKey("joystick button 19"))
        {
            prepaer1UI.text = "準備OK";
            PlayOK1 = true;
        }
        if(Input.GetKey("joystick button 0")|| Input.GetKey("joystick button 1")|| Input.GetKey("joystick button 2")|| Input.GetKey("joystick button 3")|| Input.GetKey("joystick button 4")|| Input.GetKey("joystick button 5")|| Input.GetKey("joystick button 6")|| Input.GetKey("joystick button 7")|| Input.GetKey("joystick button 8")|| Input.GetKey("joystick button 9")|| Input.GetKey("joystick button 10")|| Input.GetKey("joystick button 11")|| Input.GetKey("joystick button 12")|| Input.GetKey("joystick button 13")|| Input.GetKey("joystick button 14")|| Input.GetKey("joystick button 15")|| Input.GetKey("joystick button 16")|| Input.GetKey("joystick button 17")|| Input.GetKey("joystick button 18")|| Input.GetKey("joystick button 19") || Input.GetKey(KeyCode.M))
        {
            prepaer2UI.text = "準備OK";
            PlayOK2 = true;
        }
        if(PlayOK1 == true && PlayOK2 == true)
        {
            print("ok");
            prepaer1UI.enabled = false;
            prepaer2UI.enabled = false;
            prepaerconutdown.enabled = true;
            prepaerconutdown.text = Mathf.Ceil(conutdowstime).ToString();
            conutdowstime -= Time.deltaTime;
            if(conutdowstime <= 0)
            {
                countdown.SetActive(false);
                PlayOKAll = true;
                playerContllerKeyboard.enabled = true;
                playerControllerstick.enabled = true;
            }
        }
//        print(KazeX + ":" + KazeZ);
        if(time <= 0)
        {
            SceneManager.LoadScene("Goal");
        }
        if(TwoPlayer == true)
        {
            if (PlayerContllerKeyboard.PlayerHP <= 0)
            {
                Player1GameObject.gameObject.GetComponent<PlayerContllerKeyboard>().enabled = false;
                PlayerContllerKeyboard.PlayerHP = 0;
                //PlayerContllerKeyboard.Playerscore1 /= 2;
                Deatimetext1.enabled = true;
                Deatimetext1.text = "リスポーンまで" +
                "\n" + Deathtime1.ToString("F0") + "秒";
                rbPlayer1.useGravity = true;
                rbPlayer1.freezeRotation = false;
                rbPlayer1.linearDamping = 0f;
                rbPlayer1.mass = 100f;
                Deathtime1 -= Time.deltaTime;
                particlecount1++;
                if(particlecount1 >=  1 && particlecount1 <= 35)
                {
                    ParticleSystem Deathparticle = Instantiate(particle);
                    Deathparticle.transform.position = Player1GameObject.transform.position;
                    Deathparticle.Play();
                    Destroy(Deathparticle.gameObject, 3f);
                }
            }
            if(PlayerControllerstick.PlayerHP <= 0)
            {
                PlayerControllerstick.PlayerHP = 0;
                //PlayerControllerstick.Playerscore2 -= 200;
                Deatimetext2.enabled = true;
                Deatimetext2.text = "リスポーンまで" +
                    "\n" + Deathtime2.ToString("F0") + "秒";
                rbPlayer2.useGravity = true;
                rbPlayer2.freezeRotation = false;
                rbPlayer2.linearDamping = 0;
                rbPlayer2.mass = 100;
                Deathtime2 -= Time.deltaTime;
                particlecount2++;
                if(particlecount2 >=1 && particlecount2 <= 35)
                {
                    ParticleSystem Deathparticle = Instantiate(particle);
                    Deathparticle.transform.position = Player2GameObject.transform.position;
                    Deathparticle.Play();
                    Destroy(Deathparticle.gameObject, 3f);
                }

            }
            if (Deathtime1 <= 0)
            {
                Deatimetext1.text = "リスポーンするには\nRキーを押してください";
                if (Input.GetKey(KeyCode.R))
                {
                    PlayerContllerKeyboard.Player1respawn++;
                    PlayerContllerKeyboard.Playerscore1 = PlayerContllerKeyboard.Playerscore1 - 200;
                    rbPlayer1.freezeRotation = true;
                    rbPlayer1.useGravity = false;
                    rbPlayer1.mass = 1;
                    rbPlayer1.linearDamping = 2;
                    PlayerContllerKeyboard.PlayerHP = 3;
                    Deathtime1 = 1;
                    Player1GameObject.transform.rotation = Quaternion.Euler(0, -90, 0);
                    Player1GameObject.transform.position = new Vector3(782.7513f, 16.66256f, 34.13089f);
                    particlecount1 = 0;
                    Deatimetext1.enabled = false;
                    Player1GameObject.gameObject.GetComponent<PlayerContllerKeyboard>().enabled = true;
                }
            }
            if(Deathtime2 <= 0)
            {
                Deatimetext2.text = "リスポーンするには\nAボタンを押してください";
                if (Input.GetKey("joystick button 0"))
                {
                    PlayerControllerstick.Player2respawn++;
                    PlayerControllerstick.Playerscore2 -= 200;
                    rbPlayer2.freezeRotation = true;
                    rbPlayer2.useGravity = false;
                    rbPlayer2.mass = 1;
                    rbPlayer2.linearDamping = 2;
                    PlayerControllerstick.PlayerHP = 3;
                    Deathtime2 = 10;
                    Player2GameObject.transform.rotation = Quaternion.Euler(0, 180, 0);
                    Player2GameObject.transform.position = new Vector3(662.6713f, 16.66256f, 165.3409f);
                    particlecount2 = 0;
                    Deatimetext2.enabled = false;
                }
            }
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKey("joystick button 11")) /*|| Input.GetKey("joystick button 7"))*/
            {
                Time.timeScale = 0;
                pauseUI.SetActive(true);
            }
        }
    }
    private void FixedUpdate()
    {
        if(PlayOKAll == true)
        {
            rbPlayer1.AddForce(KazeX, 0, KazeZ);
            rbPlayer2.AddForce(KazeX, 0, KazeZ);
        }
    }
    void KazeRandam()//�������ω�
    {
        KazeX = Random.Range(0, 1.5f);
        KazeZ = Random.Range(0, 1.5f);
        Invoke(nameof(KazeRandam), Random.Range(10, 60));
    }
        public void ExitButton()
    {
        SceneManager.LoadScene("menue");
    }
        public void Restart()
    {
        SceneManager.LoadScene("1-1Player2");
        PlayerControllerstick.PlayerHP = 3;
        PlayerContllerKeyboard.PlayerHP = 3;
    }
        public void Escpiseout()
    {
        pauseUI.SetActive(false);
        Time.timeScale = 1;
    }
}