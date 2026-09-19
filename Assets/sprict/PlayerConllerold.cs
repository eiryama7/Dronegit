using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions.Must;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static UnityEngine.ParticleSystem;
public class PlayerConllerold : MonoBehaviour
{
    Rigidbody rb;
    Rigidbody rbTama;
    public bool Speedlimit;
    public int SpeedMax = 15;
    public float Speed = 6.5f;
    public static bool Goalcheck;
    public static float PlayerHP = 3;
    public static bool miss;
    public bool DroneUP = true;
    public bool DroneDown = true;
    public GameObject Maincamera;
    public GameObject Sabcamera;
    public Camera[] cameras; // 3�̃J�����ւ̎Q�Ƃ�ێ�����z��
    private int currentCameraIndex = 0; // ���݃A�N�e�B�u�ȃJ�����̃C���f�b�N�X
    public int attackcount;
    public float time;
    public Text Timetext;
    public Text HPtext;
    public static float hun;
    public static float byou;
    public ParticleSystem particle;
    public GameObject Tama;
    public GameObject Tamahassya;
    public float TamaSpeed  =1000;
    public float Tamainterval = 0.15f;
    float TamaTimer = 0;
    float KazeX;
    float KazeZ;
    public int FPSsettings;
    bool isKeyboardConnected;
    bool isControllerConnected;

    // Start is called before the first frame update
    void Start()

    {
        PlayerHP = 3;
        time = 0;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = FPSsettings;
        rb = GetComponent<Rigidbody>();
        Speedlimit = true;
        Goalcheck = false;
        miss = false;
        Sabcamera.SetActive(false);
        Maincamera.SetActive(true);
        Tamahassya = transform.GetChild(0).gameObject;
        KazeX = Random.Range(0, 1.5f);//X��������
        KazeZ = Random.Range(0, 1.5f);//Z��������
        Invoke(nameof(KazeRandam), Random.Range(10,60));//�������ω��@����
    }

    // Update is called once per frame
    void Update()
    {
        //Debug.Log(KazeX);
        //Debug.Log(KazeZ);
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        float vertical2 = Input.GetAxis("Vertical2");
        float horizontal2 = Input.GetAxis("Horizontal2");
        isKeyboardConnected = Input.anyKey;
        isControllerConnected = Input.GetJoystickNames().Length > 0;
        if (Speedlimit == true)//���x����
        {
            rb.linearVelocity = Vector3.ClampMagnitude(rb.linearVelocity, SpeedMax);

        }
        if (PlayerHP <= 0)//�Q�[���I�[�΁[
        {
            rb.useGravity = true;
            rb.freezeRotation = false;
            rb.linearDamping = 0f;
            rb.mass = 100;
            this.gameObject.transform.DetachChildren();
            miss = true;
            ParticleSystem newParticle = Instantiate(particle);
            newParticle.transform.position = this.transform.position;
            newParticle.Play();
            Destroy(newParticle.gameObject, 3.0f);
            Invoke(nameof(MissLoad), 1.5f);
        }
        if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown("joystick button 1"))//�J�����֘A
        {
            cameras[currentCameraIndex].gameObject.SetActive(false);
            currentCameraIndex = (currentCameraIndex + 1) % cameras.Length;
            cameras[currentCameraIndex].gameObject.SetActive(true);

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
            rb.mass = 1;
            rb.linearDamping = 2;
            DroneDown = true;
            Invoke(nameof(UPstop), 0.3f);
        }
        if (Input.GetKeyUp(KeyCode.Space))//�L�[�{�[�h�㏸
        {
            rb.useGravity = true;
            DroneUP = true;
            Invoke(nameof(UPstop), 0.5f);
        }
        if (Input.GetKeyUp(KeyCode.LeftShift))//�L�[�{�[�h���~
        {
            Speedlimit = true;
            rb.mass = 1;
            rb.linearDamping = 2;
            DroneDown = true;
            Invoke(nameof(UPstop), 0.3f);
        }

        time += Time.deltaTime;//�^�C�}�[
        hun = time / 60;
        byou = time % 60;
        Timetext.text = Mathf.Floor(hun).ToString() + "��" + Mathf.Floor(byou).ToString("f0") + "�b";
        HPtext.text = "HP" + PlayerHP + "/3";
        if (TamaTimer > 0)
        {
            TamaTimer -= Time.deltaTime;
        }
         rb.AddForce(KazeX, 0, KazeZ);
        
    }
    void UPstop()//DroneUp stop
    {
        rb.useGravity = false;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
    }
    void MissLoad()
    {
        SceneManager.LoadScene("miss");
    }
    void PlayerHPmainas()
    {
        if (attackcount >= 1)
        {
            PlayerHP--;
            attackcount = 0;
        }
    }
    void KazeRandam()//�������ω�
    {
        KazeX = Random.Range(0, 1.5f);
        KazeZ = Random.Range(0, 1.5f);
        Invoke(nameof(KazeRandam), Random.Range(10,60));
    }
    private void OnCollisionEnter(Collision collision) //HP�֘A
    {



        if (collision.gameObject.tag != "safe" && collision.gameObject.tag != "Luggage" && collision.gameObject.tag != "Tama")//�_���[�W
        {
            attackcount++;
            Invoke(nameof(PlayerHPmainas), 0.01f);
        }
    }
    private void FixedUpdate()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        float vertical2 = Input.GetAxis("Vertical2");
        float horizontal2 = Input.GetAxis("Horizontal2");
        //Debug.Log(horizontal2);
        if (vertical2 <= -0.01f)//ControllerUP
        {
            rb.AddForce(Vector3.up * 8.5f * -vertical2);
            rb.useGravity = false;
            DroneUP = false;
        }
        if (vertical2 >= 0.5f)//ControllerDown
        {
            rb.useGravity = true;
            rb.mass = 10;
            rb.linearDamping = 0.1f;
            Speedlimit = false;
            DroneDown = false;
        }
        if (Input.GetKey(KeyCode.Space))
        {
            rb.AddForce(Vector3.up * 8.5f);
            rb.useGravity = false;
        }
        if (Input.GetKey(KeyCode.LeftShift))
        {
            rb.useGravity = true;
            rb.mass = 10;
            rb.linearDamping = 0.1f;
            Speedlimit = false;
            rb.AddForce(Vector3.down * 250);
        }
        if (vertical >= 0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.forward);
            rb.AddForce(localMovement * Speed * vertical);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
        }
        if (vertical <= -0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.back);
            rb.AddForce(localMovement * Speed * -vertical);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
        }
        if ( horizontal >= 0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.left);
            rb.AddForce(localMovement * Speed * -horizontal);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
        }
        if (horizontal <= -0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.right);
            rb.AddForce(localMovement * Speed * horizontal);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
        }
        if (Input.GetKey(KeyCode.W)) //�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.forward);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
        }
        if (Input.GetKey(KeyCode.S))//�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.back);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
        }
        if (Input.GetKey(KeyCode.A))//�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.left);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
        }
        if (Input.GetKey(KeyCode.D))//�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.right);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
        }
        if (horizontal2 >= 0.01f)
        {
            transform.rotation *= Quaternion.Euler(0, 1.5f * horizontal2, 0);
        }
        if (horizontal2 <= -0.01f)
        {
            transform.rotation *= Quaternion.Euler(0, -1.5f * -horizontal2, 0);

        }
        if (Input.GetKey(KeyCode.E))
        {
            transform.rotation *= Quaternion.Euler(0, 1.5f, 0);
        }
        if (Input.GetKey(KeyCode.Q))
        {
            transform.rotation *= Quaternion.Euler(0, -1.5f, 0);

        }
        if (((!Input.GetKey(KeyCode.A) || !Input.GetKey(KeyCode.W) || !Input.GetKey(KeyCode.S) || !Input.GetKey(KeyCode.D)) && !Input.GetKey(KeyCode.LeftShift)|| vertical2 !<= 0.5f && isControllerConnected ==true))
        {
            //if (rb.velocity.magnitude > 0)
            {
                rb.linearDamping = 2;
            }
        }
        if (Input.GetKey(KeyCode.K) && TamaTimer <= 0 ||  Input.GetKey("joystick button 5") && TamaTimer <= 0)
        {
            rbTama = Instantiate(Tama, Tamahassya.transform.position, Quaternion.identity).GetComponent<Rigidbody>();
            rbTama.AddForce(transform.forward * TamaSpeed);
            TamaTimer = Tamainterval;
        }
        if (Input.GetKey(KeyCode.LeftControl)|| Input.GetKey("joystick button 4"))
        {
            SpeedMax = 10;
        }
        if (Input.GetKeyUp(KeyCode.LeftControl) || Input.GetKeyUp("joystick button 4"))
        {
            SpeedMax = 20;
        }
    }
}