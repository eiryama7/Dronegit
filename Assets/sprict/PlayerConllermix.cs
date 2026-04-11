using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions.Must;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using static UnityEngine.ParticleSystem;
using UnityEngine.Rendering;
using System.Threading.Tasks;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem;
//using System;
public class PlayerConllermix : MonoBehaviour
{
    Rigidbody rb;
    Rigidbody rbTama;
    public bool Speedlimit;
    public static float SpeedMax = 20;
    public static float Speed = 25;
    public static float Uppower = 8.5f;
    public bool DroneUP = true;
    public bool DroneDown = true;
    GameObject Luggage;
    Rigidbody Lurb;
    SpringJoint LuSpringJoint;
    LineRenderer LuLine;
    bool LucatchOK;
    TestLuggega testLuggega;
    public Camera[] cameras; // 3�̃J�����ւ̎Q�Ƃ�ێ�����z��
    private int currentCameraIndex = 0; // ���݃A�N�e�B�u�ȃJ�����̃C���f�b�N�X
    float targetXAngle;
    float targetYAngle;
    static public float KaitenSpeed = 50;
    public float AngleMax;
    bool AngleXOK = true;
    bool AngleYOK = true;
    public int attackcount;
    public int PlayerHP;
    public static int PlayerMax = 100;
    public GameObject Tama;
    public GameObject Tamahassya;
    public float TamaSpeed = 1000;
    public float Tamainterval = 0.15f;
    float TamaTimer = 0;
    SystemController system;
    public int childNumber = 9;
    public ParticleSystem particle;
    public ParticleSystem atacck;
    public float KazeX = 0.0f;
    public float KazeZ = 0.0f;
    public static float Kazeadd = 2;
    public TextMeshProUGUI Player1HPtext;
    public static float hun;
    public static float byou;
    public float time;
    public TextMeshProUGUI Timetext;
    public GameObject pauseUI;
    public AudioSource AudioCtl;
    public AudioClip releaseon;
    public AudioClip attacon;
    public AudioClip chatchon;
    public AudioClip boomon;
    public static bool KazeOK = true;
    public static bool YszisuriOK = true;
    public GameObject Yazirusi;
    bool Escpose  = false;
    public GameObject Kazetarget;
    public GameObject konpasu;
    public GameObject Player1;
    AudioSource audioSource;
    public AudioClip peep;
    bool easy = false;
    public static bool timeattack = false;
    public float Maxtime;
    float deathtime;
    public float deathtimeMax;
    public GameObject deathUI;
    public TextMeshProUGUI textdeathtime;
    int particlecount;
    public static float PlayerMass = 1;
    public static float PlayerDrag = 2;
    public FloatingJoystick variableJoystick1;
    public FloatingJoystick variableJoystick2;
    public Button button1;
    public GameObject touchUI;
    bool  buttonDownFlag;
    public bool rainning = false;
    Material Yazirusicoler;
    Color lugeggecoler = new Color(0.9529412f, 0.654902f, 0.07058824f, 0.5f);
    Color goalcoler = new Color(1,0,0,0.5f);
    GoalYazirusi goalYazirusi;
    float velocity;
    float _prevelcity;
    [SerializeField] private TextMeshProUGUI Higaigakutext;
    [SerializeField]　private GameObject boomhani;
    GameObject boomchild;

    // Start is called before the first frame update
    void Start()
    { 
        deathUI.SetActive(false);
        textdeathtime.enabled = false;
        Escpose = false;
        //print(Speed);
        //print(SpeedMax);
        Time.timeScale = 1;
        GoalConller.Luggages1 = 0;
        pauseUI.SetActive(false);
        Random.InitState(System.DateTime.Now.Millisecond);
        rb = GetComponent<Rigidbody>();
        PlayerHP = PlayerMax;
        system = this.GetComponent<SystemController>();
        //system.PlayerHP1 = PlayerHP;
        Yazirusi.SetActive(true);
        audioSource = this.gameObject.GetComponent<AudioSource>();
        audioSource.enabled = true;
        easy = false;
        rb.mass = PlayerMass;
        buttonDownFlag = false;
        //button1.interactable = false;
        touchUI.SetActive(false);
        konpasu.SetActive(true);
        rainning = false;
        _prevelcity = rb.velocity.magnitude;
        /*if(KazeOK == true)
        {
            KazeX = Random.Range(-Kazeadd,Kazeadd);//X��������
            KazeZ = Random.Range(-Kazeadd,Kazeadd);//Z��������
            Invoke(nameof(KazeRandam), Random.Range(10, 60));//�������ω��@����
            print(KazeX );
            print(KazeZ);
        }*/
        if(YszisuriOK == false)
        {
            Yazirusi.SetActive(false);
        }
        
        AudioCtl = this.gameObject.GetComponent<AudioSource>();
        AudioCtl.enabled = true;
        AudioCtl.PlayOneShot(peep);
        if(PlayerHP == 10000)
        {
            easy = true;
            konpasu.SetActive(false);
        }
        if(timeattack == true)
        {
            time = Maxtime;
            deathtime = deathtimeMax;
            Yazirusi.SetActive(false);
        }
    }

    // Update is called once per frame
    void Update()
    {
        velocity = rb.velocity.magnitude;
        //print(Time.timeScale);
        //print(rb.velocity.magnitude);
        Player1HPtext.text = "HP" + PlayerHP + "/" + PlayerMax;
        if(timeattack == true)
        {
            time -= Time.deltaTime;
        }
        else
        {
            time += Time.deltaTime; 
        }
        hun = time / 60;
        byou = time % 60;
        Timetext.text = Mathf.Floor(hun).ToString() + "分" + Mathf.Floor(byou).ToString("f0") + "秒";
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        float vertical2 = Input.GetAxis("Vertical2");
        float horizontal2 = Input.GetAxis("Horizontal2");
        if(variableJoystick1.Horizontal != 0)
        {
            horizontal = variableJoystick1.Horizontal;
            touchUI.SetActive(true);
        }
        if(variableJoystick1.Vertical != 0)
        {
            vertical = variableJoystick1.Vertical;
            touchUI.SetActive(true);
        }
        if(variableJoystick2.Horizontal != 0)
        {
            horizontal2 = variableJoystick2.Horizontal;
            touchUI.SetActive(true);
        } 
        if(variableJoystick2.Vertical != 0)
        {
            vertical2 = -variableJoystick2.Vertical;
            touchUI.SetActive(true);
        }
        if (vertical2 == 0 && DroneUP == false)//�R���g���[���[�㏸
        {
            rb.useGravity = true;
            DroneUP = true;
            Invoke(nameof(UPstop), 0.2f);
        }
        if (vertical2 == 0 && DroneDown == false)//�R���g���[���[���~
        {
            Speedlimit = true;
            rb.mass = PlayerMass;
            if(rainning == true)
            {
                rb.drag = PlayerDrag/0.9f;
            }
            else
            {
                rb.drag = PlayerDrag;       
            }
            DroneDown = true;
            Invoke(nameof(UPstop), 0.3f);
        }
        if (Input.GetKeyUp(KeyCode.Space))//�L�[�{�[�h�㏸
        {
            rb.useGravity = true;
            Invoke(nameof(UPstop), 0.5f);
        }
        if (Input.GetKeyUp(KeyCode.LeftShift))//�L�[�{�[�h���~
        {
            Speedlimit = true;
            rb.mass = PlayerMass;
            rb.drag = PlayerDrag;
            if(rainning == true)
            {
                rb.drag = PlayerDrag/0.9f;
            }
            else
            {
                rb.drag = PlayerDrag;
            }
            Invoke(nameof(UPstop), 0.3f);
        }
        if (Input.GetKeyDown(KeyCode.F))//�J�����֘A
        {
            cameras[currentCameraIndex].gameObject.SetActive(false);
            currentCameraIndex = (currentCameraIndex + 1) % cameras.Length;
            cameras[currentCameraIndex].gameObject.SetActive(true);

        }
        if (Input.GetKeyUp(KeyCode.W) || Input.GetKeyUp(KeyCode.S))
        {
            targetXAngle = 0.0f;
        }
        if (Input.GetKeyUp(KeyCode.A) || Input.GetKeyUp(KeyCode.D))
        {
            targetYAngle = 0.0f;
        }
        if (Input.GetKeyDown("joystick button 1"))//�J�����֘A
        {
            cameras[currentCameraIndex].gameObject.SetActive(false);
            currentCameraIndex = (currentCameraIndex + 1) % cameras.Length;
            cameras[currentCameraIndex].gameObject.SetActive(true);
        }
        if (vertical == 0 && AngleXOK == false)
        {
            targetXAngle = 0.0f;
            AngleXOK = true;
        }
        if (horizontal == 0 && AngleYOK == false)
        {
            targetYAngle = 0.0f;
            AngleYOK = true;
        }
        if (Input.GetKey("joystick button 4"))
        {
            SpeedMax = 10;
        }
        if (Input.GetKeyUp("joystick button 4"))
        {
            SpeedMax = 20;
        }
        if (Input.GetKey(KeyCode.LeftControl))
        {
            SpeedMax = 10;
        }
        if (Input.GetKeyUp(KeyCode.LeftControl))
        {
            SpeedMax = 20;
        }
        if (TamaTimer > 0)
        {
            TamaTimer -= Time.deltaTime;
        }
        /*if (Input.GetKey("joystick button 5") && TamaTimer <= 0)
        {
            rbTama = Instantiate(Tama, Tamahassya.transform.position, Quaternion.identity).GetComponent<Rigidbody>();
            rbTama.AddForce(transform.forward * TamaSpeed);
            TamaTimer = Tamainterval;
        }
        if (Input.GetKey(KeyCode.K) && TamaTimer <= 0)
        {
            rbTama = rbTama = Instantiate(Tama, Tamahassya.transform.position, Quaternion.identity).GetComponent<Rigidbody>();
            rbTama.AddForce(transform.forward * TamaSpeed);
            TamaTimer = Tamainterval;
        }*/
        if (PlayerHP <= 0)
        {
            PlayerHP =0;
            rb.useGravity = true;
            rb.freezeRotation = false;
            rb.drag = 0f;
            rb.mass = 1000;
            if(particlecount == 0)
            {
                audioSource.PlayOneShot(boomon);
                if (timeattack == true)
                {
                    Instantiate(boomhani, this.transform.position, this.transform.rotation, this.transform);
                }
            }
            particlecount++;
            if(particlecount>=1 && particlecount <= 10)//PCは35
            {
                ParticleSystem newParticle = Instantiate(particle);
                newParticle.transform.position = this.transform.position;
                newParticle.Play();
                Destroy(newParticle.gameObject, 3.0f);
            }

            if (particlecount == 400)
            {
                boomchild = transform.GetChild(12).gameObject;
                Destroy(boomchild);
            }
            if(timeattack ==false)
            {
                Time.timeScale = 0.5f;
                Invoke(nameof(Missroad), 0.75f);
                GoalConller.StartOK = false; 
            }
            if(timeattack == true)
            {
                //deathtime = deathtimeMax;
                deathtime -= Time.deltaTime;
                deathUI.SetActive(true);
                textdeathtime.enabled = true;
                textdeathtime.text = "リスポーンまで" +
                "\n" + deathtime.ToString("F1") + "秒";
                

            }
        }
        if(deathtime <= 0 && timeattack == true)
        {
            textdeathtime.text = "リスポーンするには\nボタンを押してください";
            if(Input.anyKeyDown)
            {
                rb.freezeRotation = true;
                rb.useGravity = false;
                rb.mass = PlayerMass;
                rb.drag = PlayerDrag; 
                PlayerHP = PlayerMax;
                deathtime = deathtimeMax;
                particlecount = 0;
                deathUI.SetActive(false);
                this.transform.localPosition = new Vector3(-63.0999985f,2.1099999f,-30.5799999f);
                this.transform.localRotation = Quaternion.Euler(0,0,0);
                GoalConller.score1 -= 1500;
            }
            if(Input.anyKey)
            {
                Luggage = transform.Find("Luggage(Clone)").gameObject;
                testLuggega = GetComponent<TestLuggega>();
                Lurb = Luggage.GetComponent<Rigidbody>();
                LuLine = Luggage.GetComponent<LineRenderer>();
                LuSpringJoint = Luggage.GetComponent<SpringJoint>();
                Destroy(LuSpringJoint);
                LuLine.positionCount = 0;
                Lurb.mass = 1;
                Lurb.drag = 0;
                GoalYazirusi.Goalsarch = false;
                Luggage.gameObject.GetComponent<TestLuggega>().JointOK = true;
                Luggage.transform.parent = null;
            }
            
            
        }
        if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKey("joystick button 11"))
        {
            Time.timeScale = 0;
            pauseUI.SetActive(true);
            AudioCtl.Pause();
            //Escpose = true;
        }
        if(easy == true)
        {
            PlayerHP = 10000;
            Player1HPtext.text = "HP∞";

        }
        if(timeattack == true && time<= 0)
        {
            SceneManager.LoadScene("Goal");
            GoalConller.StartOK = false; 
        }

        if (timeattack == true)
        {
            Higaigakutext.text = "被害額" + TestLuggega.higaigakuint / 10000 + "万円";
        }
        _prevelcity = velocity;
    }
    private void OnCollisionEnter(Collision collision) //HP�֘A
    {
        //print(collision.transform.parent);
        print(_prevelcity);
        if (collision.gameObject.tag != "safe" && collision.gameObject.tag != "Luggage" && collision.gameObject.tag != "Tama" && collision.gameObject.tag != "Goal" && collision.gameObject.name != "Luggage(Clone)")//�_���[�W
        {
            attackcount++;
            Invoke(nameof(PlayerHPmainas), 0.01f);
            audioSource.PlayOneShot(attacon);
            ParticleSystem newParticle = Instantiate(atacck);
            newParticle.transform.position = this.transform.position;
            newParticle.transform.localRotation = this.transform.rotation;
            newParticle.transform.localScale = new Vector3(0.3f,0.3f,0.3f);
            newParticle.Play();
            Destroy(newParticle.gameObject, 3.0f);
        }
        if((collision.gameObject.tag == "Luggage" || collision.gameObject.tag == "Car" || collision.gameObject.tag == "Bigthings" || collision.gameObject.tag == "Tree" || collision.gameObject.tag == "Smallthings") && collision.transform.parent == null)
        {
            audioSource.PlayOneShot(chatchon);
        }
        if (collision.gameObject.tag == "Tama")
        {
            print("Okatari");
            Luggage = transform.Find("Box_2(Clone)").gameObject;
            testLuggega = GetComponent<TestLuggega>();
            Lurb = Luggage.GetComponent<Rigidbody>();
            LuLine = Luggage.GetComponent<LineRenderer>();
            LuSpringJoint = Luggage.GetComponent<SpringJoint>();
            Destroy(LuSpringJoint);
            LuLine.positionCount = 0;
            Lurb.mass = 1;
            Lurb.drag = 0;
            Luggage.transform.parent = null;
        }
        if(collision.gameObject.tag == "Luggage")
        {
            //button1.interactable = true;
        }
    }
    void PlayerHPmainas()
    {
        if (attackcount >= 1)
        {
            PlayerHP -= (int)_prevelcity *2;
            //system.PlayerHP1 = PlayerHP;
            attackcount = 0;
        }
    }
    void Missroad()
    {
        SceneManager.LoadScene("miss");
    }
    /*void KazeRandam()//�������ω�
    {
        if(KazeOK == true)
        {
        
        KazeX = Random.Range(-Kazeadd,Kazeadd);
        KazeZ = Random.Range(-Kazeadd,Kazeadd);
        Invoke(nameof(KazeRandam), Random.Range(10, 60));
        }
    }*/
    void UPstop()//DroneUp stop
    {
        rb.useGravity = false;
        rb.velocity = new Vector3(rb.velocity.x, 0, rb.velocity.z);
    }
    private void FixedUpdate()
    {
        //rb.AddForce(KazeX, 0, KazeZ);
        //print(PlayerHP);
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        float vertical2 = Input.GetAxis("Vertical2");
        float horizontal2 = Input.GetAxis("Horizontal2");
        targetXAngle = Mathf.Clamp(targetXAngle, -AngleMax, AngleMax);
        targetYAngle = Mathf.Clamp(targetYAngle, -AngleMax, AngleMax);
        if(horizontal != 0 || vertical != 0 || vertical2 != 0 || horizontal2 != 0)
        {
            touchUI.SetActive(false);
        }
        if(variableJoystick1.Horizontal != 0)
        {
            horizontal = variableJoystick1.Horizontal;
            touchUI.SetActive(true);
        }
        if(variableJoystick1.Vertical != 0)
        {
            vertical = variableJoystick1.Vertical;
            touchUI.SetActive(true);
        }
        if(variableJoystick2.Horizontal != 0)
        {
            horizontal2 = variableJoystick2.Horizontal;
            touchUI.SetActive(true);
        } 
        if(variableJoystick2.Vertical != 0)
        {
            vertical2 = -variableJoystick2.Vertical;
            touchUI.SetActive(true);
        }
        if (Speedlimit == true)//���x����
        {
            rb.velocity = Vector3.ClampMagnitude(rb.velocity, SpeedMax);

        }
        if (vertical2 <= -0.01f)//ControllerUP
        {
            rb.AddForce(Vector3.up * Uppower * -vertical2);
            rb.useGravity = false;
            DroneUP = false;
        }
        if (vertical2 >= 0.5f)//ControllerDown
        {
            rb.useGravity = true;
            rb.mass = 10;
            rb.drag = 0.1f;
            Speedlimit = false;
            DroneDown = false;
        }
        if (vertical >= 0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.forward);
            rb.AddForce(localMovement * Speed * vertical);
            rb.AddForce(rb.velocity.x, -0.1f, rb.velocity.z);
            targetXAngle += Time.deltaTime * KaitenSpeed * vertical;
            AngleXOK = false;
        }
        if (vertical <= -0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.back);
            rb.AddForce(localMovement * Speed * -vertical);
            rb.AddForce(rb.velocity.x, -0.1f, rb.velocity.z);
            targetXAngle -= Time.deltaTime * KaitenSpeed * -vertical;
            AngleXOK = false;
        }
        if (horizontal >= 0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.left);
            rb.AddForce(localMovement * Speed * -horizontal);
            rb.AddForce(rb.velocity.x, -0.1f, rb.velocity.z);
            targetYAngle += Time.deltaTime * KaitenSpeed * -horizontal;
            AngleYOK = false;
        }
        if (horizontal <= -0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.right);
            rb.AddForce(localMovement * Speed * horizontal);
            rb.AddForce(rb.velocity.x, -0.1f, rb.velocity.z);
            targetYAngle -= Time.deltaTime * KaitenSpeed * horizontal;
            AngleYOK = false;
        }
        if (horizontal2 >= 0.01f)
        {
            transform.rotation *= Quaternion.Euler(0, 1.5f * horizontal2, 0);
        }
        if (horizontal2 <= -0.01f)
        {
            transform.rotation *= Quaternion.Euler(0, -1.5f * -horizontal2, 0);

        }
        if (vertical2! <= 0.5f)
        {
            rb.drag = 2;
        }
        if (Input.GetKey(KeyCode.Space))
        {
            rb.AddForce(Vector3.up * Uppower);
            rb.useGravity = false;
        }
        if (Input.GetKey(KeyCode.LeftShift))
        {
            rb.useGravity = true;
            rb.mass = 10;
            rb.drag = 0.1f;
            Speedlimit = false;
        }
        if (Input.GetKey(KeyCode.W)) //�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.forward);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.velocity.x, -0.1f, rb.velocity.z);
            targetXAngle += Time.deltaTime * KaitenSpeed;
        }
        if (Input.GetKey(KeyCode.S))//�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.back);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.velocity.x, -0.1f, rb.velocity.z);
            targetXAngle -= Time.deltaTime * KaitenSpeed;
        }
        if (Input.GetKey(KeyCode.A))//�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.left);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.velocity.x, -0.1f, rb.velocity.z);
            targetYAngle += Time.deltaTime * KaitenSpeed;
        }
        if (Input.GetKey(KeyCode.D))//�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.right);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.velocity.x, -0.1f, rb.velocity.z);
            targetYAngle -= Time.deltaTime * KaitenSpeed;
        }
        if (Input.GetKey(KeyCode.E))
        {
            transform.rotation *= Quaternion.Euler(0, 1.5f, 0);
        }
        if (Input.GetKey(KeyCode.Q))
        {
            transform.rotation *= Quaternion.Euler(0, -1.5f, 0);

        }
        if ((!Input.GetKey(KeyCode.A) || !Input.GetKey(KeyCode.D) || !Input.GetKey(KeyCode.S) || !Input.GetKey(KeyCode.W)) && !Input.GetKey(KeyCode.LeftShift))
        {
            //if (rb.velocity.magnitude > 0)
            {
                rb.drag = PlayerDrag;
            }
        }
        if (Input.GetKey("joystick button 0") || Input.GetKey(KeyCode.R) || buttonDownFlag == true)
        {
            Luggage = transform.Find("Luggage(Clone)").gameObject;
            testLuggega = GetComponent<TestLuggega>();
            Lurb = Luggage.GetComponent<Rigidbody>();
            LuLine = Luggage.GetComponent<LineRenderer>();
            LuSpringJoint = Luggage.GetComponent<SpringJoint>();
            Destroy(LuSpringJoint);
            LuLine.positionCount = 0;
            Lurb.mass = 1;
            Lurb.drag = 0;
            GoalYazirusi.Goalsarch = false;
            Luggage.gameObject.GetComponent<TestLuggega>().JointOK = true;
            Luggage.transform.parent = null;
            audioSource.PlayOneShot(releaseon);
        }
        if(Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.W) ||Input.GetKey(KeyCode.E) ||Input.GetKey(KeyCode.R) ||Input.GetKey(KeyCode.A) ||Input.GetKey(KeyCode.S) ||Input.GetKey(KeyCode.D) ||Input.GetKey(KeyCode.F) ||Input.GetKey(KeyCode.Space) ||Input.GetKey(KeyCode.LeftShift) ||Input.GetKey("joystick button 0"))
        {
            touchUI.SetActive(false);
        }
        transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(targetXAngle, this.transform.localEulerAngles.y, targetYAngle), Time.deltaTime * 10);
    }
    public void Escpiseout()
    {
        pauseUI.SetActive(false);
        Time.timeScale = 1;
        AudioCtl.UnPause();
    }
    public void Escin()
    {
        Time.timeScale = 0;
        pauseUI.SetActive(true);
        AudioCtl.Pause();
    }
    public void Restart()
    {
        SceneManager.LoadScene("1-1");
    }
    public void ExitButton()
    {
        SceneManager.LoadScene("menue");
    }
    public void OnButtonDown()
    {
        buttonDownFlag = true;
    }
    public void OnButtonUp()
    {
        buttonDownFlag = false;
        //button1.interactable = false;
    }
    public void changecamera()
    {
        cameras[currentCameraIndex].gameObject.SetActive(false);
        currentCameraIndex = (currentCameraIndex + 1) % cameras.Length;
        cameras[currentCameraIndex].gameObject.SetActive(true);
    }
}
