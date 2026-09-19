using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using Random = UnityEngine.Random;

public class Carryinformation : MonoBehaviour
{
    public static Carryinformation Current { get; private set; }

    public string[] ThingsTag = new string[5];

    [SerializeField] private string[] meireis = new string[3];
    public GameObject[] Goals;
    [SerializeField] private int[] meirei0random = new int[3];
    [SerializeField] private int[] meirei1random = new int[3];
    [SerializeField] private int[] meirei2random = new int[3];
    [SerializeField] public int[] meireikakutei;

    [SerializeField] public static int kakuteikosuu;
    [SerializeField] public static string kakuteitag;
    public static int ActiveOrderId { get; private set; }
    public static LuggageSpecialCondition ActiveCondition { get; private set; }
    public static float ExpressRemainingSeconds { get; private set; }
    public static float ExpressTotalSeconds { get; private set; }
    public static bool Playing;

    [SerializeField] public int[] tokuten = new int[5] { 750, 1500, 700, 800, 300 };
    [SerializeField] private string[] JPnimotu;
    [SerializeField] private string[] Goalnames;
    public static float totalYen;

    public TextMeshProUGUI meirei0;
    public TextMeshProUGUI meirei1;
    public TextMeshProUGUI meirei2;
    public TextMeshProUGUI nokoricycel;

    [SerializeField] private GameObject Image1;
    [SerializeField] private GameObject Image2;
    [SerializeField] private GameObject Image3;
    [SerializeField] private int GoalYen = 5000;
    [SerializeField] private List<VideoClip> Movese = new List<VideoClip>();

    [Header("特殊条件の調整値")]
    [SerializeField] private float fragileImpactThreshold = 1.5f;
    [SerializeField] private float fragileDamagePerSpeed = 0.08f;
    [SerializeField] private float minimumConditionRewardRate = 0.25f;
    [Range(0.05f, 0.4f)]
    [SerializeField] private float heavyCarryMass = 0.15f;
    [SerializeField] private float expressBaseSeconds = 90f;
    [SerializeField] private float expressSecondsPerExtraCargo = 45f;

    private readonly DeliveryOrder[] candidateOrders = new DeliveryOrder[3];
    private DeliveryOrder activeOrder;
    private int nextOrderId = 1;
    private Animator animator;
    private VideoPlayer[] previewPlayers;
    private TextMeshProUGUI conditionHudText;
    private GameObject conditionHudRoot;
    private bool usingController;
    private bool expressTimerStarted;

    public float FragileImpactThreshold => fragileImpactThreshold;
    public float FragileDamagePerSpeed => fragileDamagePerSpeed;
    public float MinimumConditionRewardRate => minimumConditionRewardRate;
    public float HeavyCarryMass => Mathf.Clamp(heavyCarryMass, 0.05f, 0.4f);

    private void Awake()
    {
        Current = this;
    }

    private void Start()
    {
        if (PlayerConllermix.timeattack)
        {
            gameObject.SetActive(false);
            return;
        }

        Random.InitState(DateTime.Now.Millisecond);
        totalYen = 0;
        tokuten = new[] { 750, 1500, 700, 800, 300 };
        if (meireis == null || meireis.Length < 3)
        {
            meireis = new string[3];
        }
        animator = GetComponent<Animator>();
        previewPlayers = new[]
        {
            Image1 != null ? Image1.GetComponent<VideoPlayer>() : null,
            Image2 != null ? Image2.GetComponent<VideoPlayer>() : null,
            Image3 != null ? Image3.GetComponent<VideoPlayer>() : null
        };

        CreateConditionHud();
        ResetActiveOrder();
        GenerateCandidateOrders();
        SetOrderPanelExpanded(false);
        UpdateRemainingGoalText();
    }

    private void Update()
    {
        DetectInputDevice();
        UpdateExpressTimer();
        UpdateConditionHud();
        UpdateRemainingGoalText();

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown("joystick button 1"))
        {
            SelectOrder(0);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown("joystick button 3"))
        {
            SelectOrder(1);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown("joystick button 2"))
        {
            SelectOrder(2);
        }
    }

    private void DetectInputDevice()
    {
        bool controllerMoved = Input.GetAxis("Horizontal") != 0 ||
                               Input.GetAxis("Vertical") != 0 ||
                               Input.GetAxis("Horizontal2") != 0 ||
                               Input.GetAxis("Vertical2") != 0;
        bool keyboardMoved = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) ||
                             Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.W);

        if (controllerMoved)
        {
            usingController = true;
        }
        if (keyboardMoved)
        {
            usingController = false;
        }

        if (!Playing)
        {
            RefreshOrderTexts();
        }
    }

    private void GenerateCandidateOrders()
    {
        LuggageSpecialCondition[] conditions =
        {
            LuggageSpecialCondition.None,
            LuggageSpecialCondition.Fragile,
            LuggageSpecialCondition.Heavy,
            LuggageSpecialCondition.Express
        };

        for (int i = conditions.Length - 1; i > 1; i--)
        {
            int swapIndex = Random.Range(1, i + 1);
            (conditions[i], conditions[swapIndex]) = (conditions[swapIndex], conditions[i]);
        }

        LuggageSpecialCondition[] selectedConditions =
        {
            LuggageSpecialCondition.None,
            conditions[1],
            conditions[2]
        };

        for (int i = selectedConditions.Length - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            (selectedConditions[i], selectedConditions[swapIndex]) = (selectedConditions[swapIndex], selectedConditions[i]);
        }

        int cargoTypeCount = Mathf.Min(5, ThingsTag != null ? ThingsTag.Length : 0);
        int goalCount = Goals != null ? Goals.Length : 0;
        if (cargoTypeCount == 0 || goalCount == 0)
        {
            Debug.LogError("依頼生成に必要な荷物タグまたは届け先が設定されていません。");
            return;
        }

        for (int i = 0; i < candidateOrders.Length; i++)
        {
            candidateOrders[i] = new DeliveryOrder
            {
                cargoTypeIndex = Random.Range(0, cargoTypeCount),
                quantity = Random.Range(1, 4),
                goalIndex = Random.Range(0, goalCount),
                condition = selectedConditions[i],
                orderId = nextOrderId++
            };
        }

        SyncLegacyOrderArrays();
        RefreshOrderTexts();
        RefreshPreviewVideos();
    }

    private void SyncLegacyOrderArrays()
    {
        meirei0random = ToLegacyArray(candidateOrders[0]);
        meirei1random = ToLegacyArray(candidateOrders[1]);
        meirei2random = ToLegacyArray(candidateOrders[2]);
    }

    private static int[] ToLegacyArray(DeliveryOrder order)
    {
        return new[] { order.cargoTypeIndex, order.quantity, order.goalIndex };
    }

    private void RefreshOrderTexts()
    {
        TextMeshProUGUI[] labels = { meirei0, meirei1, meirei2 };
        string[] keyboardPrompts = { "1", "2", "3" };
        string[] controllerPrompts = { "B", "Y", "X" };

        for (int i = 0; i < candidateOrders.Length; i++)
        {
            if (candidateOrders[i] == null || labels[i] == null)
            {
                continue;
            }

            string prompt = usingController ? controllerPrompts[i] : keyboardPrompts[i];
            meireis[i] = BuildOrderText(candidateOrders[i], prompt);
            labels[i].text = meireis[i];
        }
    }

    private string BuildOrderText(DeliveryOrder order, string prompt)
    {
        string cargoName = IsValidIndex(JPnimotu, order.cargoTypeIndex) ? JPnimotu[order.cargoTypeIndex] : "荷物";
        string goalName = IsValidIndex(Goalnames, order.goalIndex) ? Goalnames[order.goalIndex] : "届け先";
        int baseReward = GetBaseReward(order.cargoTypeIndex);
        int maximumReward = Mathf.RoundToInt(baseReward * order.quantity * LuggageConditionRules.GetRewardMultiplier(order.condition));
        string conditionName = LuggageConditionRules.GetDisplayName(order.condition);
        string description = LuggageConditionRules.GetDescription(order.condition);

        string prefix = string.IsNullOrEmpty(prompt) ? string.Empty : prompt + ".";
        return prefix + "[" + conditionName + "] " + goalName + "さん\n" +
               cargoName + "<space=30>" + order.quantity + "個\n" +
               description + "\n最大報酬" + maximumReward + "円";
    }

    private void RefreshPreviewVideos()
    {
        if (previewPlayers == null)
        {
            return;
        }

        for (int i = 0; i < candidateOrders.Length; i++)
        {
            if (previewPlayers[i] != null && candidateOrders[i] != null &&
                candidateOrders[i].cargoTypeIndex >= 0 && candidateOrders[i].cargoTypeIndex < Movese.Count)
            {
                SetPreviewClip(previewPlayers[i], Movese[candidateOrders[i].cargoTypeIndex]);
            }
        }
    }

    private void ShowSelectedPreview(int cargoTypeIndex)
    {
        if (previewPlayers == null || cargoTypeIndex < 0 || cargoTypeIndex >= Movese.Count)
        {
            return;
        }

        VideoClip selectedClip = Movese[cargoTypeIndex];
        foreach (VideoPlayer previewPlayer in previewPlayers)
        {
            SetPreviewClip(previewPlayer, selectedClip);
        }
    }

    private static void SetPreviewClip(VideoPlayer previewPlayer, VideoClip clip)
    {
        if (previewPlayer == null || clip == null)
        {
            return;
        }

        previewPlayer.Stop();
        previewPlayer.clip = clip;
        previewPlayer.frame = 0;
        previewPlayer.Play();
    }

    private void SelectOrder(int index)
    {
        if (Playing || index < 0 || index >= candidateOrders.Length || candidateOrders[index] == null)
        {
            return;
        }

        activeOrder = candidateOrders[index];
        ActiveOrderId = activeOrder.orderId;
        ActiveCondition = activeOrder.condition;
        kakuteikosuu = activeOrder.quantity;
        kakuteitag = ThingsTag[activeOrder.cargoTypeIndex];
        Playing = true;
        expressTimerStarted = false;
        ExpressTotalSeconds = expressBaseSeconds + expressSecondsPerExtraCargo * (activeOrder.quantity - 1);
        ExpressRemainingSeconds = ExpressTotalSeconds;

        if (meirei0 != null)
        {
            meirei0.text = "配達中\n" + BuildOrderText(activeOrder, string.Empty);
        }
        ShowSelectedPreview(activeOrder.cargoTypeIndex);

        GameObject goal = Goals[activeOrder.goalIndex];
        if (goal != null)
        {
            goal.SetActive(true);
            goal.SendMessage("Changetext", SendMessageOptions.DontRequireReceiver);
        }

        SetOrderPanelExpanded(true);
        transform.SetAsFirstSibling();
    }

    public void Decide1()
    {
        SelectOrder(0);
    }

    public void Decide2()
    {
        SelectOrder(1);
    }

    public void Decide3()
    {
        SelectOrder(2);
    }

    public void shuffle()
    {
        transform.SetAsLastSibling();
        ResetActiveOrder();
        GenerateCandidateOrders();
        SetOrderPanelExpanded(false);
        UpdateRemainingGoalText();

        if (GoalYen - totalYen <= 0)
        {
            SceneManager.LoadScene("Goal");
        }
    }

    private void ResetActiveOrder()
    {
        activeOrder = null;
        ActiveOrderId = 0;
        ActiveCondition = LuggageSpecialCondition.None;
        kakuteikosuu = 0;
        kakuteitag = null;
        Playing = false;
        expressTimerStarted = false;
        ExpressRemainingSeconds = 0;
        ExpressTotalSeconds = 0;
        HideConditionHud();
    }

    private void SetOrderPanelExpanded(bool expanded)
    {
        if (animator != null)
        {
            animator.SetBool("blUp", expanded);
        }
    }

    private void UpdateExpressTimer()
    {
        if (!Playing || ActiveCondition != LuggageSpecialCondition.Express || !expressTimerStarted)
        {
            return;
        }

        ExpressRemainingSeconds = Mathf.Max(0, ExpressRemainingSeconds - Time.deltaTime);
    }

    public static bool TryGetActiveCondition(GameObject cargo, out LuggageSpecialCondition condition, out int orderId)
    {
        condition = LuggageSpecialCondition.None;
        orderId = 0;

        if (Current == null || !Playing || PlayerConllermix.timeattack || cargo == null || string.IsNullOrEmpty(kakuteitag))
        {
            return false;
        }
        if (!cargo.CompareTag(kakuteitag))
        {
            return false;
        }

        condition = ActiveCondition;
        orderId = ActiveOrderId;
        return true;
    }

    public static void NotifyCargoPicked(TestLuggega cargo)
    {
        if (Current == null || cargo == null || cargo.ConditionOrderId != ActiveOrderId)
        {
            return;
        }

        if (ActiveCondition == LuggageSpecialCondition.Express)
        {
            Current.expressTimerStarted = true;
        }
    }

    public static float GetExpressRewardRate()
    {
        if (ActiveCondition != LuggageSpecialCondition.Express || ExpressTotalSeconds <= 0)
        {
            return 1f;
        }

        float timeRate = ExpressRemainingSeconds / ExpressTotalSeconds;
        float minimumRate = Current != null ? Current.minimumConditionRewardRate : 0.25f;
        return Mathf.Lerp(minimumRate, 1f, Mathf.Clamp01(timeRate));
    }

    public void Addtokuten(TestLuggega luggage)
    {
        if (activeOrder == null || luggage == null)
        {
            return;
        }

        float physicalHpRate = luggage.HPMax > 0 ? Mathf.Clamp01(luggage.HP / luggage.HPMax) : 0f;
        float conditionRate = 1f;
        if (ActiveCondition == LuggageSpecialCondition.Fragile)
        {
            conditionRate = Mathf.Clamp(luggage.ConditionQuality, minimumConditionRewardRate, 1f);
        }
        else if (ActiveCondition == LuggageSpecialCondition.Express)
        {
            conditionRate = GetExpressRewardRate();
        }

        float reward = GetBaseReward(activeOrder.cargoTypeIndex) * physicalHpRate * conditionRate *
                       LuggageConditionRules.GetRewardMultiplier(ActiveCondition);
        totalYen += Mathf.Round(reward);
    }

    // 以前のSendMessage呼び出しとの互換用。
    public void Addtokuten(float luggageHpRate)
    {
        if (activeOrder == null)
        {
            return;
        }

        float conditionRate = ActiveCondition == LuggageSpecialCondition.Express ? GetExpressRewardRate() : 1f;
        float reward = GetBaseReward(activeOrder.cargoTypeIndex) * Mathf.Clamp01(luggageHpRate) * conditionRate *
                       LuggageConditionRules.GetRewardMultiplier(ActiveCondition);
        totalYen += Mathf.Round(reward);
    }

    private int GetBaseReward(int cargoTypeIndex)
    {
        return tokuten != null && cargoTypeIndex >= 0 && cargoTypeIndex < tokuten.Length ? tokuten[cargoTypeIndex] : 0;
    }

    private void CreateConditionHud()
    {
        Canvas canvas = meirei0 != null ? meirei0.canvas : null;
        if (canvas == null)
        {
            return;
        }

        conditionHudRoot = new GameObject("LuggageConditionHUD", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        conditionHudRoot.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = conditionHudRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = new Vector2(0f, 28f);
        panelRect.sizeDelta = new Vector2(520f, 92f);

        Image background = conditionHudRoot.GetComponent<Image>();
        background.color = new Color(0.04f, 0.06f, 0.09f, 0.82f);
        background.raycastTarget = false;

        GameObject textObject = new GameObject("ConditionText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(conditionHudRoot.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 8f);
        textRect.offsetMax = new Vector2(-16f, -8f);

        conditionHudText = textObject.GetComponent<TextMeshProUGUI>();
        conditionHudText.font = meirei0.font;
        conditionHudText.fontSize = 30f;
        conditionHudText.alignment = TextAlignmentOptions.Center;
        conditionHudText.color = Color.white;
        conditionHudText.raycastTarget = false;
        conditionHudText.enableWordWrapping = false;

        HideConditionHud();
    }

    private void UpdateConditionHud()
    {
        if (conditionHudRoot == null || conditionHudText == null || TestLuggega.CurrentCarried == null ||
            TestLuggega.CurrentCarried.ConditionOrderId != ActiveOrderId || ActiveCondition == LuggageSpecialCondition.None)
        {
            HideConditionHud();
            return;
        }

        TestLuggega cargo = TestLuggega.CurrentCarried;
        conditionHudRoot.SetActive(true);
        switch (ActiveCondition)
        {
            case LuggageSpecialCondition.Fragile:
                conditionHudText.text = "[壊れ物] 品質 " + Mathf.RoundToInt(cargo.ConditionQuality * 100f) + "%";
                conditionHudText.color = cargo.ConditionQuality < 0.5f ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.8f, 0.25f);
                break;
            case LuggageSpecialCondition.Heavy:
                float massMultiplier = cargo.CurrentCarryMass / 0.05f;
                conditionHudText.text = "[重量物] 重さ " + massMultiplier.ToString("0.#") + "倍";
                conditionHudText.color = new Color(0.45f, 0.8f, 1f);
                break;
            case LuggageSpecialCondition.Express:
                conditionHudText.text = "[特急] 残り " + Mathf.CeilToInt(ExpressRemainingSeconds) + "秒  報酬率 " +
                                        Mathf.RoundToInt(GetExpressRewardRate() * 100f) + "%";
                conditionHudText.color = ExpressRemainingSeconds <= 15f ? new Color(1f, 0.3f, 0.2f) : new Color(0.35f, 1f, 0.45f);
                break;
        }
    }

    private void HideConditionHud()
    {
        if (conditionHudRoot != null)
        {
            conditionHudRoot.SetActive(false);
        }
    }

    private void UpdateRemainingGoalText()
    {
        if (nokoricycel == null)
        {
            return;
        }

        nokoricycel.text = GoalYen - totalYen <= 0 ? "最後まで終わらそう！" : "残り" + (GoalYen - totalYen) + "円";
    }

    private static bool IsValidIndex<T>(T[] array, int index)
    {
        return array != null && index >= 0 && index < array.Length;
    }

    private void OnDestroy()
    {
        if (Current == this)
        {
            Current = null;
        }
    }
}
