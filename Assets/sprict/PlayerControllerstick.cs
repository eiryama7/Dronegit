using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.ParticleSystem;
using UnityEngine.UI;
using TMPro;

public class PlayerControllerstick : MonoBehaviour
{
    Rigidbody rb;
    Rigidbody rbTama;
    public bool Speedlimit;
    public int SpeedMax = 20;
    public float Speed = 6.5f;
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
    public float KaitenSpeed = 50;
    public float AngleMax;
    bool AngleXOK = true;
    bool AngleYOK = true;
    public int attackcount;
    public static int PlayerHP = 3;
    public GameObject Tama;
    public GameObject Tamahassya;
    public float TamaSpeed = 1000;
    public float Tamainterval = 0.15f;
    float TamaTimer = 0;
    SystemController system;
    public int childNumber = 9;
    public ParticleSystem particle;
    public TextMeshProUGUI Player1HPtext;
    int ParaticlKai;
    public static float Playerscore2;
    public static float deathtimer;
    public TextMeshProUGUI Deathtimertext;
    public static float TamaShot2;
    public static int Player2respawn;
    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        PlayerHP = 3;
        Deathtimertext.enabled = false;
        deathtimer = 10;
    }

    // Update is called once per frame
    void Update()
    {
        Player1HPtext.text = "HP" + PlayerHP + "/3";
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        float vertical2 = Input.GetAxis("Vertical2");
        float horizontal2 = Input.GetAxis("Horizontal2");
        if (Speedlimit == true)//���x����
        {
            rb.linearVelocity = Vector3.ClampMagnitude(rb.linearVelocity, SpeedMax);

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
        if (Input.GetKey("joystick button 4") || Input.GetKey("joystick button 6"))
        {
            SpeedMax = 10;
        }
        if (Input.GetKeyUp("joystick button 4") || Input.GetKeyUp("joystick button 6"))
        {
            SpeedMax = 20;
        }
        if (TamaTimer > 0)
        {
            TamaTimer -= Time.deltaTime;
        }
        if (Input.GetKey("joystick button 5") && TamaTimer <= 0 || Input.GetKey("joystick button 7") && TamaTimer <= 0)
        {
            rbTama = Instantiate(Tama, Tamahassya.transform.position, Quaternion.identity).GetComponent<Rigidbody>();
            rbTama.AddForce(transform.forward * TamaSpeed);
            TamaTimer = Tamainterval;
            TamaShot2++;
        }
        if (PlayerHP <= 0)
        {
            PlayerHP = 0;
            Deathtimertext.enabled = true;
            Deathtimertext.text = "リスポーンまで" +
                "\n" + deathtimer.ToString("F0") + "秒";
            rb.useGravity = true;
            rb.freezeRotation = false;
            rb.linearDamping = 0f;
            rb.mass = 100;
            ParaticlKai++;
            deathtimer -= Time.deltaTime;
            if (ParaticlKai >= 1 && ParaticlKai <= 35)
            {
                ParticleSystem newParticle = Instantiate(particle);
                newParticle.transform.position = this.transform.position;
                newParticle.Play();
                Destroy(newParticle.gameObject, 3.0f);

            }
        }
        if (deathtimer <= 0)
        {
            Deathtimertext.text = "リスポーンするには\nAボタンを押してください";
            if (Input.GetKey("joystick button 0"))
            {
                Player2respawn++;
                Playerscore2 = Playerscore2 / 2;
                rb.freezeRotation = true;
                rb.useGravity = false;
                rb.mass = 1;
                rb.linearDamping = 2;
                PlayerHP = 3;
                deathtimer = 10;
                this.transform.rotation = Quaternion.Euler(0, 180, 0);
                this.transform.position = new Vector3(662.6713f, 16.66256f, 165.3409f);
                ParaticlKai = 0;
                Deathtimertext.enabled = false;
            }
        }
    }
    private void OnCollisionEnter(Collision collision) //HP�֘A
    {
        if (collision.gameObject.tag != "safe" && collision.gameObject.tag != "Luggage" && collision.gameObject.tag != "Tama")//�_���[�W
        {
            attackcount++;
            Invoke(nameof(PlayerHPmainas), 0.01f);
        }
        if (collision.gameObject.tag == "Tama")
        {
            print("Okatari");
            Luggage = transform.Find("Luggage(Clone)").gameObject;
            testLuggega = GetComponent<TestLuggega>();
            Lurb = Luggage.GetComponent<Rigidbody>();
            LuLine = Luggage.GetComponent<LineRenderer>();
            LuSpringJoint = Luggage.GetComponent<SpringJoint>();
            Destroy(LuSpringJoint);
            LuLine.positionCount = 0;
            Lurb.mass = 1;
            Lurb.linearDamping = 0;
            Luggage.transform.parent = null;
        }
    }
    void PlayerHPmainas()
    {
        if (attackcount >= 0)
        {
            PlayerHP--;
            attackcount = 0;
            Player1HPtext.text = "HP" + PlayerHP + "/3";
        }
    }

    void UPstop()//DroneUp stop
    {
        rb.useGravity = false;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
    }
    private void FixedUpdate()
    {
        //print(PlayerHP);
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        float vertical2 = Input.GetAxis("Vertical2");
        float horizontal2 = Input.GetAxis("Horizontal2");
        targetXAngle = Mathf.Clamp(targetXAngle, -AngleMax, AngleMax);
        targetYAngle = Mathf.Clamp(targetYAngle, -AngleMax, AngleMax);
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
        if (vertical >= 0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.forward);
            rb.AddForce(localMovement * Speed * vertical);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
            Speedlimit = true;
            targetXAngle += Time.deltaTime * KaitenSpeed * vertical;
            AngleXOK = false;
        }
        if (vertical <= -0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.back);
            rb.AddForce(localMovement * Speed * -vertical);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
            Speedlimit = true;
            targetXAngle -= Time.deltaTime * KaitenSpeed * -vertical;
            AngleXOK = false;
        }
        if (horizontal >= 0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.left);
            rb.AddForce(localMovement * Speed * -horizontal);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
            Speedlimit = true;
            targetYAngle += Time.deltaTime * KaitenSpeed * -horizontal;
            AngleYOK = false;
        }
        if (horizontal <= -0.01f)
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.right);
            rb.AddForce(localMovement * Speed * horizontal);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
            Speedlimit = true;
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
        if (Input.GetKey("joystick button 0"))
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
            Luggage.transform.parent = null;
        }
        transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(targetXAngle, this.transform.localEulerAngles.y, targetYAngle), Time.deltaTime * 10);
    }
}
