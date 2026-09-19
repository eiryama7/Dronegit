using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerContllerKeyboard : MonoBehaviour
{
    Rigidbody rb;
    Rigidbody rbTama;
    public bool Speedlimit;
    public int SpeedMax = 20;
    public float Speed = 6.5f;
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
    public static float Playerscore1;
    public  static  float deathtimer;
    public TextMeshProUGUI Deathtimertext;
    public static float Tamashot1;
    public float Kakutu;
    public static int Player1respawn;
    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        PlayerHP = 3;
        deathtimer = 10;
        Deathtimertext.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        Player1HPtext.text = "HP" + PlayerHP + "/3";
        //print(PlayerHP);
        if (Speedlimit == true)//���x����
        {
            rb.linearVelocity = Vector3.ClampMagnitude(rb.linearVelocity, SpeedMax);

        }
        if (Input.GetKeyUp(KeyCode.Space))//�L�[�{�[�h�㏸
        {
            rb.useGravity = true;
            Invoke(nameof(UPstop), 0.5f);
        }
        if (Input.GetKeyUp(KeyCode.LeftShift))//�L�[�{�[�h���~
        {
            Speedlimit = true;
            rb.mass = 1;
            rb.linearDamping = 2;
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
        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.LeftCommand))
        {
            SpeedMax = 10;
        }
        if (Input.GetKeyUp(KeyCode.LeftControl) || Input.GetKeyUp(KeyCode.LeftCommand))
        {
            SpeedMax = 20;
        }
        if (TamaTimer > 0)
        {
            TamaTimer -= Time.deltaTime;
        }
        if (Input.GetKey(KeyCode.P))
        {
            /*print(TamaDestroy.Player1HitOK);
            print(Tamashot1);
            Kakutu = TamaDestroy.Player1HitOK / Tamashot1 * 100;
            print(Kakutu.ToString("F2") + "%");*/
            print(Playerscore1);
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
                //ParticleSystem newParticle = Instantiate(particle);
                //newParticle.transform.position = this.transform.position;
                //newParticle.Play();
                //Destroy(newParticle.gameObject, 3.0f);

            }
        }
        /*if(deathtimer <= 0)
        {
            Deathtimertext.text = "リスポーンするには\nRキーを押してください";
            if(Input.GetKey(KeyCode.R))
            {
                Player1respawn++;
                Playerscore1 = Playerscore1 / 2;
                rb.freezeRotation = true;
                rb.useGravity = false;
                rb.mass = 1;
                rb.drag = 2;
                PlayerHP = 3;
                deathtimer = 10;
                this.transform.rotation = Quaternion.Euler(0, -90, 0);
                this.transform.position =
                new Vector3(782.7513f, 16.66256f, 34.13089f);
                ParaticlKai = 0;
                Deathtimertext.enabled = false;
            }
        }*/
        if (Input.GetKey(KeyCode.K) && TamaTimer <= 0)
        {
            rbTama = Instantiate(Tama, Tamahassya.transform.position, Quaternion.identity).GetComponent<Rigidbody>();
            rbTama.AddForce(transform.forward * TamaSpeed);
            TamaTimer = Tamainterval;
            Tamashot1++;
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
        targetXAngle = Mathf.Clamp(targetXAngle, -AngleMax, AngleMax);
        targetYAngle = Mathf.Clamp(targetYAngle, -AngleMax, AngleMax);
        //print(targetXAngle);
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
        }
        if (Input.GetKey(KeyCode.W)) //�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.forward);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
            Speedlimit = true;
            targetXAngle += Time.deltaTime * KaitenSpeed;
        }
        if (Input.GetKey(KeyCode.S))//�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.back);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
            Speedlimit = true;
            targetXAngle -= Time.deltaTime * KaitenSpeed;
        }
        if (Input.GetKey(KeyCode.A))//�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.left);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
            Speedlimit = true;
            targetYAngle += Time.deltaTime * KaitenSpeed;
        }
        if (Input.GetKey(KeyCode.D))//�L�[�{�[�h
        {
            Vector3 localMovement = transform.TransformDirection(Vector3.right);
            rb.AddForce(localMovement * Speed);
            rb.AddForce(rb.linearVelocity.x, -0.1f, rb.linearVelocity.z);
            rb.linearDamping = 0.2f;
            Speedlimit = true;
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
        //transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(targetXAngle, this.transform.localEulerAngles.y, targetYAngle), Time.deltaTime * 10);
        if ((!Input.GetKey(KeyCode.A) || !Input.GetKey(KeyCode.D) || !Input.GetKey(KeyCode.S) || !Input.GetKey(KeyCode.W)) && !Input.GetKey(KeyCode.LeftShift))
        {
            //if (rb.velocity.magnitude > 0)
            {
                rb.linearDamping = 2;
            }
        }
        if (Input.GetKey(KeyCode.R))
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
