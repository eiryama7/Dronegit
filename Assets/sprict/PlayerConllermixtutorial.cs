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
//using System;
public class PlayerConllermixtutorial : MonoBehaviour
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

    public static float PlayerMass = 1;
    public static float PlayerDrag = 2;
    // Start is called before the first frame update
    public FloatingJoystick variableJoystick1;
    public FloatingJoystick variableJoystick2;
    public Button button1;
    bool  buttonDownFlag;
    [SerializeField] GameObject pausemenuUI;
    bool nowesc = false;
    void Start()
    { 
        print(Speed);
        print(SpeedMax);
        Time.timeScale = 1;
        Random.InitState(System.DateTime.Now.Millisecond);
        rb = GetComponent<Rigidbody>();
        rb.mass = PlayerMass;
        button1.interactable = false;
        buttonDownFlag = false;
        /*if(KazeOK == true)
        {
            KazeX = Random.Range(-Kazeadd,Kazeadd);//X��������
            KazeZ = Random.Range(-Kazeadd,Kazeadd);//Z��������
            Invoke(nameof(KazeRandam), Random.Range(10, 60));//�������ω��@����
            print(KazeX );
            print(KazeZ);
        }*/
        nowesc = false;
    }

    // Update is called once per frame
    void Update()
    {
        //print(Time.timeScale);
        //print(rb.velocity.magnitude);
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        float vertical2 = Input.GetAxis("Vertical2");
        float horizontal2 = Input.GetAxis("Horizontal2");
        if(variableJoystick1.Horizontal != 0)
        {
            horizontal = variableJoystick1.Horizontal;
        }
        if(variableJoystick1.Vertical != 0)
        {
            vertical = variableJoystick1.Vertical;
        }
        if(variableJoystick2.Horizontal != 0)
        {
            horizontal2 = variableJoystick2.Horizontal;
        } 
        if(variableJoystick2.Vertical != 0)
        {
            vertical2 = -variableJoystick2.Vertical;
        }
        if (vertical2 == 0 && DroneUP == false )//|| variableJoystick2.Vertical == 0 && DroneUP == false)//�R���g���[���[�㏸
        {
            rb.useGravity = true;
            DroneUP = true;
            Invoke(nameof(UPstop), 0.2f);
        }
        if (vertical2 == 0 && DroneDown == false )//|| variableJoystick2.Vertical == 0 & DroneDown == false)//�R���g���[���[���~
        {
            Speedlimit = true;
            rb.mass = PlayerMass;
            rb.linearDamping = PlayerDrag;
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
            rb.linearDamping = PlayerDrag;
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
        if (vertical == 0 && AngleXOK == false )//|| variableJoystick1.Vertical == 0 && AngleXOK == false)
        {
            targetXAngle = 0.0f;
            AngleXOK = true;
        }
        if (horizontal == 0 && AngleYOK == false )//|| variableJoystick1.Horizontal == 0 && AngleYOK == false)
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
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if(nowesc == false)
                pausemenu();
            else
            {
                Escin();
            }
        }

    }
    private void OnCollisionEnter(Collision collision) //HP�֘A
    {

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
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
    }
    private void FixedUpdate()
    {
        print(buttonDownFlag);
        //rb.AddForce(KazeX, 0, KazeZ);
        //print(PlayerHP);
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        float vertical2 = Input.GetAxis("Vertical2");
        float horizontal2 = Input.GetAxis("Horizontal2");
        if(variableJoystick1.Horizontal != 0)
        {
            horizontal = variableJoystick1.Horizontal;
        }
        if(variableJoystick1.Vertical != 0)
        {
            vertical = variableJoystick1.Vertical;
        }
        if(variableJoystick2.Horizontal != 0)
        {
            horizontal2 = variableJoystick2.Horizontal;
        } 
        if(variableJoystick2.Vertical != 0)
        {
            vertical2 = -variableJoystick2.Vertical;
        }
        targetXAngle = Mathf.Clamp(targetXAngle, -AngleMax, AngleMax);
        targetYAngle = Mathf.Clamp(targetYAngle, -AngleMax, AngleMax);
        if (Speedlimit == true)//���x����
        {
            rb.linearVelocity = Vector3.ClampMagnitude(rb.linearVelocity, SpeedMax);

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
            rb.linearDamping = 0.1f;
            Speedlimit = false;
            DroneDown = false;
        }
        if (vertical >= 0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.forward);
            rb.AddForce(localMovement * Speed * vertical);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            targetXAngle += Time.deltaTime * KaitenSpeed * vertical;
            AngleXOK = false;
        }
        if (vertical <= -0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.back);
            rb.AddForce(localMovement * Speed * -vertical);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            targetXAngle -= Time.deltaTime * KaitenSpeed * -vertical;
            AngleXOK = false;
        }
        if (horizontal >= 0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.left);
            rb.AddForce(localMovement * Speed * -horizontal);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            targetYAngle += Time.deltaTime * KaitenSpeed * -horizontal;
            AngleYOK = false;
        }
        if (horizontal <= -0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.right);
            rb.AddForce(localMovement * Speed * horizontal);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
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
            rb.linearDamping = 2;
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
            rb.linearDamping = 0.1f;
            Speedlimit = false;
        }
        if (Input.GetKey(KeyCode.W)) //�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.forward);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            targetXAngle += Time.deltaTime * KaitenSpeed;
        }
        if (Input.GetKey(KeyCode.S))//�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.back);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            targetXAngle -= Time.deltaTime * KaitenSpeed;
        }
        if (Input.GetKey(KeyCode.A))//�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.left);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            targetYAngle += Time.deltaTime * KaitenSpeed;
        }
        if (Input.GetKey(KeyCode.D))//�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.right);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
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
                rb.linearDamping = PlayerDrag;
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
            Lurb.linearDamping = 0;
            GoalYazirusi.Goalsarch = false;
            Luggage.gameObject.GetComponent<TestLuggega>().JointOK = true;
            Luggage.transform.parent = null;
        }
        transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(targetXAngle, this.transform.localEulerAngles.y, targetYAngle), Time.deltaTime * 10);
    }
    private void OnCollisionStay(Collision collision)
    {
        if(collision.gameObject.tag == "Luggage")
        {
            button1.interactable = true;
        }
    }
    public void OnButtonDown()
    {
        buttonDownFlag = true;
    }
    public void OnButtonUp()
    {
        buttonDownFlag = false;
        button1.interactable = false;
    }

    public void pausemenu()
    {
        Time.timeScale = 0;
        pausemenuUI.SetActive(true);
        nowesc = true;
    }
    public void Escin()
    {
        Time.timeScale = 1;
        pausemenuUI.SetActive(false);
        nowesc = false;
    }
    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    public void ExitButton()
    {
        SceneManager.LoadScene("menue");
    }
}
