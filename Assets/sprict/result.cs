using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Data;
using System.Transactions;

public class result : MonoBehaviour
{
    public TextMeshProUGUI timetext;
    public TextMeshProUGUI Player1score;
    public TextMeshProUGUI Player2score;
    public TextMeshProUGUI Player1Hit;
    public TextMeshProUGUI Player2Hit;
    public TextMeshProUGUI Player1death;
    public TextMeshProUGUI Player2death;
    public TextMeshProUGUI Player1winorlose;
    public TextMeshProUGUI Player2winorlose;
    public string rank;
    float rehun;
    float rebyou;
    // Start is called  the first frame update
    void Start()
    {
        GUIStyle style = new GUIStyle();
        style.richText = true;
        Time.timeScale = 1;
        if (SystemController.TwoPlayer ==false)
        {
            rehun = PlayerConllermix.hun;
            rebyou = PlayerConllermix.byou;
            rehun = Mathf.Floor(rehun);
            Player1score.text = null;
            Player2score.text = null;
            Player1Hit.text = null;
            Player2Hit.text = null;
            Player1death.text = null;
            Player2death.text = null;
            Player1winorlose.text = null;
            Player2winorlose.text = null;
            print(rehun*60+rebyou);
            print(rebyou);
            print(rehun);
            int score = GoalConller.score1;
            if(PlayerConllermix.timeattack == false)
            {
                if(rehun * 60 + rebyou <= 60)
                {
                    rank = "ランクSS";
                    print("SS");
                }
                else if(rehun * 60 + rebyou <= 90)
                {
                    rank = "ランクS";
                    print("S");
                }
                else if(rehun * 60 + rebyou <= 120)
                {
                    rank = "ランクA";
                    print("A");
                    
                }
                else if(rehun * 60 + rebyou <= 165)
                {
                    rank = "ランクB";
                    print("B");
                }
                else if(rehun * 60 + rebyou <= 210)
                {
                    rank = "ランクC";
                    print("C");
                }
                else if(rehun * 60 +rebyou <= 255)
                {
                    rank = "ランクD";
                    print("D");
                }
                else if(rebyou * 60 +rebyou <= 300)
                {
                    rank = "ランクE";
                    print("E");
                }
                else
                {
                    rank = "ランクF";
                    print("F");
                }
            }

            
            if(PlayerConllermix.timeattack == true)
            {
                if(TestLuggega.higaigakuint>=500000000)
                {
                    rank = "ランクSS";
                }
                else if(TestLuggega.higaigakuint >= 250000000)
                {
                    rank = "ランクS";
                }
                else if(TestLuggega.higaigakuint >= 100000000)
                {
                    rank = "ランクA";
                }
                else if(TestLuggega.higaigakuint >= 50000000)
                {
                    rank = "ランクB";
                }
                else if(TestLuggega.higaigakuint >= 25000000)
                {
                    rank = "ランクC";
                }
                else if(TestLuggega.higaigakuint >= 10000000)
                {
                    rank = "ランクD";
                }
                else if(TestLuggega.higaigakuint>= 5000000)
                {
                    rank ="ランクE";
                }
                else 
                {
                    rank = "ランクF";
                }
                timetext.text = "被害総額:" + TestLuggega.higaigakuint /10000 + "万円" +"\n評価:" + rank;
            }
            else
            {
                timetext.text = Mathf.Floor(rehun).ToString() + "分" + Mathf.Floor(rebyou).ToString("f0") + "秒" + "\n評価:" + rank;
            }
        }
        if(SystemController.TwoPlayer == true)
        {
            timetext.text = null;
            //retry1.text = null;
            //Player1Hit.text = "命中率" + (TamaDestroy.Player1HitOK / PlayerContllerKeyboard.Tamashot1 * 100).ToString("F2") + "%";
            //Player2Hit.text = "命中率" + (TamaDestroy.Player2HitOK / PlayerControllerstick.TamaShot2 * 100).ToString("F2") + "%";
            Player1death.text = "リスポーン回数 : " + PlayerContllerKeyboard.Player1respawn + "回";
            Player2death.text = "リスポーン回数 : " + PlayerControllerstick.Player2respawn + "回";
            //PlayerContllerKeyboard.Playerscore1 = PlayerContllerKeyboard.Playerscore1 + (TamaDestroy.Player1HitOK / PlayerContllerKeyboard.Tamashot1) * 1000;
            //PlayerControllerstick.Playerscore2 = PlayerControllerstick.Playerscore2 + (TamaDestroy.Player2HitOK / PlayerControllerstick.TamaShot2 * 1000);
            Player1score.text = PlayerContllerKeyboard.Playerscore1 + "点";
            Player2score.text = PlayerControllerstick.Playerscore2 + "点";
            print(PlayerContllerKeyboard.Playerscore1);
            print(PlayerControllerstick.Playerscore2);
            if (PlayerContllerKeyboard.Playerscore1 > PlayerControllerstick.Playerscore2)
            {
                Player1winorlose.text = "win";
                Player1winorlose.color = Color.red;
                Player2winorlose.text = "lose";
                Player2winorlose.color = Color.blue;
            }
            if (PlayerContllerKeyboard.Playerscore1 < PlayerControllerstick.Playerscore2)
            {
                Player1winorlose.text = "lose";
                Player1winorlose.color = Color.blue;
                Player2winorlose.text = "win";
                Player2winorlose.color = Color.red;
            }
            if (PlayerContllerKeyboard.Playerscore1 == PlayerControllerstick.Playerscore2)
            {
                Player1winorlose.text = "draw";
                Player2winorlose.text = "draw";
            }

        }

    }

    // Update is called once per frame
    void Update()
    {
        if(SystemController.TwoPlayer == false)
        {
            if (Input.GetKey(KeyCode.R) || Input.GetKey("joystick button 0"))
            {
                SceneManager.LoadScene("1-1");
            }
            if(Input.GetKey(KeyCode.T) || Input.GetKey("joystick button 1"))
            {
                SceneManager.LoadScene("menue");
            }
        }

        if(SystemController.TwoPlayer == true)
        {
            if (Input.GetKey(KeyCode.R) || Input.GetKey("joystick button 0"))
            {
                SceneManager.LoadScene("1-1Player2");
            }
            if (Input.GetKey(KeyCode.T) || Input.GetKey("joystick button 1"))
            {
                SceneManager.LoadScene("menue");
            }
        }
    }
    public void restart()
    {
        if(SystemController.TwoPlayer == false)
        {
            SceneManager.LoadScene("1-1");
        }
        else
        {
            SceneManager.LoadScene("1-1Player2");
        }
    }
    public void Exit()
    {
        SystemController.TwoPlayer = false;
        SceneManager.LoadScene("menue");
    }
}
