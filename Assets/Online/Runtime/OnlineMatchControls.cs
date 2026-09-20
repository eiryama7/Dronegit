using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace DroneExpress.Online
{
    // Local-only controls. Never put a Canvas or an EventSystem on a network prefab.
    public sealed class OnlineMatchControls : MonoBehaviour
    {
        private OnlinePlayerController player;
        private GameObject readyPanel, touchPanel, ownedEventSystem;
        private TMP_Text readyText, readyButtonText;
        private UnityEngine.UI.Button readyButton;
        private TMP_FontAsset font;
        private InputSystemUIInputModule addedModule;
        private InputSystemUIInputModule reenabledModule;
        private readonly List<BaseInputModule> disabledModules = new();
        private bool showTouch;
        private TMP_Text deliveryText, destinationText, destinationArrow;
        private OnlineGoal destination;
        private OnlineCargo localCargo;
        private float nextCargoSearch;
        private RectTransform safeRoot, contentRoot;
        private TMP_Text mobileHud;
        private GameObject resultPanel;
        private TMP_Text resultTitle, resultScores, resultDetail;
        private GameObject brokenPanel;
        private TMP_Text brokenText, noticeText, hinderText;
        private UnityEngine.UI.Image impactFlash;
        private float noticeUntil;
        private Color noticeColor;
        private TMP_Text deliveryNotice;
        private float deliveryNoticeUntil;
        private UnityEngine.UI.Button rematchButton;
        private UnityEngine.UI.Button resultExitButton;
        private TMP_Text rematchButtonText;
        private TMP_Text specialStatus, specialMarker, cargoLegend;

        public void ResetRoundPresentation()
        {
            noticeUntil = deliveryNoticeUntil = 0;
            resultPanel.SetActive(false);
            brokenPanel.SetActive(false);
            localCargo = null;
            nextCargoSearch = 0;
        }

        public void ShowDelivery(int points, bool ownDelivery)
        {
            deliveryNotice.text = ownDelivery ? $"配達成功！  ＋{points} 点" : $"相手が配達  ＋{points} 点";
            deliveryNotice.color = ownDelivery ? new Color(1f, .85f, .2f) : new Color(.65f, .85f, 1f);
            deliveryNoticeUntil = Time.unscaledTime + 2.5f;
            deliveryNotice.gameObject.SetActive(true);
        }

        public static OnlineMatchControls Create(OnlinePlayerController owner)
        {
            var go = new GameObject("OnlineMatchControls", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            var view = go.AddComponent<OnlineMatchControls>();
            view.player = owner;
            view.Build();
            return view;
        }

        private void Build()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            safeRoot = Rect("SafeArea", transform, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            contentRoot = Rect("ControlsLayout", safeRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080));
            UpdateSafeArea();
            var sourceFont = Resources.Load<OnlineNetworkAssets>("OnlineNetworkAssets")?.UiFont;
            if (sourceFont != null) font = TMP_FontAsset.CreateFontAsset(sourceFont);

            var events = EventSystem.current;
            if (events == null)
            {
                ownedEventSystem = new GameObject("OnlineEventSystem", typeof(EventSystem));
                events = ownedEventSystem.GetComponent<EventSystem>();
            }
            var inputModule = events.GetComponent<InputSystemUIInputModule>();
            foreach (var module in events.GetComponents<BaseInputModule>())
                if (module != inputModule && module.enabled) { disabledModules.Add(module); module.enabled = false; }
            if (inputModule == null)
            {
                addedModule = events.gameObject.AddComponent<InputSystemUIInputModule>();
                addedModule.AssignDefaultActions();
            }
            else if (!inputModule.enabled) { reenabledModule = inputModule; inputModule.enabled = true; }

            showTouch = Application.isMobilePlatform || Touchscreen.current != null;
            Button("TouchToggle", contentRoot, new Vector2(1, 1), new Vector2(-180, -60), new Vector2(300, 68),
                "タッチ操作 切替", () => { showTouch = !showTouch; OnlineTouchInput.Reset(); });
            touchPanel = Rect("TouchControls", contentRoot, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject;
            Stretch((RectTransform)touchPanel.transform);
            Stick("MoveStick", new Vector2(0, 0), new Vector2(240, 225), false, "前後・左右移動");
            Stick("LookStick", new Vector2(1, 0), new Vector2(-240, 225), true, "旋回・上昇／下降");
            Button("Release", touchPanel.transform, new Vector2(1, 0), new Vector2(-520, 120), new Vector2(220, 90), "荷物を離す", player.ReleaseCargo);
            Button("Fire", touchPanel.transform, new Vector2(1, 0), new Vector2(-520, 240), new Vector2(220, 90), "射撃", player.Fire);
            Button("Camera", touchPanel.transform, new Vector2(0, 0), new Vector2(520, 120), new Vector2(220, 90), "視点切替", player.CycleCamera);
            Button("Slow", touchPanel.transform, new Vector2(0, 0), new Vector2(520, 240), new Vector2(220, 90), "低速 切替", () => OnlineTouchInput.Slow = !OnlineTouchInput.Slow);

            mobileHud = Label("MobileStatus", contentRoot, new Vector2(0, 1), new Vector2(210, -75), new Vector2(400, 130), "", 30);
            mobileHud.gameObject.SetActive(OnlineMobileSupport.IsNativeMobile);
            var exitButton = Button("ExitRoom", contentRoot, new Vector2(0, 1), new Vector2(180, -190), new Vector2(300, 90),
                "ルームを退出", () => OnlineSessionController.Instance?.LeaveRoom());
            exitButton.gameObject.SetActive(OnlineMobileSupport.IsNativeMobile);
            readyPanel = Rect("MatchReadyPanel", contentRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(950, 450)).gameObject;
            var background = readyPanel.AddComponent<UnityEngine.UI.Image>();
            background.color = new Color(.03f, .06f, .1f, .95f);
            readyText = Label("ReadyStatus", readyPanel.transform, new Vector2(.5f, .5f), new Vector2(0, 65), new Vector2(880, 220), "", 36);
            readyButton = Button("Ready", readyPanel.transform, new Vector2(.5f, .5f), new Vector2(0, -135), new Vector2(600, 88), "準備完了", player.ConfirmMatchReady);
            readyButtonText = readyButton.GetComponentInChildren<TMP_Text>();
            deliveryText = Label("DeliveryGuide", contentRoot, new Vector2(.5f, 1), new Vector2(0, -75), new Vector2(850, 110), "", 32);
            destinationText = Label("Destination", contentRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(350, 100), "", 30);
            destinationArrow = Label("DestinationArrow", contentRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(65, 65), "▲", 48);
            deliveryText.color = destinationText.color = destinationArrow.color = new Color(1f, .85f, .2f);
            UpdateDeliveryGuide();
            var flashRect = Rect("ImpactFlash", contentRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080));
            impactFlash = flashRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            impactFlash.raycastTarget = false;
            impactFlash.color = Color.clear;
            noticeText = Label("CombatNotice", contentRoot, new Vector2(.5f, .5f), new Vector2(0, 170), new Vector2(1100, 90), "", 42);
            hinderText = Label("HinderedStatus", contentRoot, new Vector2(.5f, 1), new Vector2(0, -190), new Vector2(850, 70), "", 32);
            hinderText.color = new Color(1f, .65f, .15f);
            deliveryNotice = Label("DeliverySuccess", contentRoot, new Vector2(.5f, .5f), new Vector2(0, 280), new Vector2(1200, 110), "", 58);
            deliveryNotice.gameObject.SetActive(false);
            specialStatus = Label("SpecialStatus", contentRoot, new Vector2(.5f, 1), new Vector2(0, -265), new Vector2(1000, 75), "", 30);
            specialMarker = Label("SpecialMarker", contentRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(330, 110), "", 30);
            specialStatus.color = specialMarker.color = new Color(1f, .8f, .2f);
            cargoLegend = Label("CargoLegend", contentRoot, new Vector2(.5f, 0), new Vector2(0, 38), new Vector2(1200, 55),
                "緑：軽量100点　青：重量180点・低速　桃：壊れ物200点・衝撃で減点", 25);
            brokenPanel = Rect("BrokenPanel", contentRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1100, 410)).gameObject;
            var brokenBackground = brokenPanel.AddComponent<UnityEngine.UI.Image>();
            brokenBackground.color = new Color(.15f, .015f, .02f, .94f);
            brokenBackground.raycastTarget = false;
            Label("BrokenTitle", brokenPanel.transform, new Vector2(.5f, .5f), new Vector2(0, 105), new Vector2(1000, 110), "機体大破", 80).color = new Color(1f, .35f, .2f);
            brokenText = Label("RespawnCountdown", brokenPanel.transform, new Vector2(.5f, .5f), new Vector2(0, -20), new Vector2(1000, 100), "", 54);
            Label("RespawnHelp", brokenPanel.transform, new Vector2(.5f, .5f), new Vector2(0, -120), new Vector2(1000, 65), "HP全回復で自動復帰します", 30);
            brokenPanel.SetActive(false);
            resultPanel = Rect("MatchResult", contentRoot, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080)).gameObject;
            resultPanel.AddComponent<UnityEngine.UI.Image>().color = new Color(.02f, .04f, .08f, .95f);
            Label("ResultHeader", resultPanel.transform, new Vector2(.5f, .5f), new Vector2(0, 320), new Vector2(1000, 70), "試合終了", 40);
            resultTitle = Label("ResultTitle", resultPanel.transform, new Vector2(.5f, .5f), new Vector2(0, 190), new Vector2(1300, 150), "", 100);
            resultScores = Label("ResultScores", resultPanel.transform, new Vector2(.5f, .5f), new Vector2(0, 5), new Vector2(1200, 150), "", 52);
            resultDetail = Label("ResultDetail", resultPanel.transform, new Vector2(.5f, .5f), new Vector2(0, -135), new Vector2(1200, 100), "", 32);
            rematchButton = Button("Rematch", resultPanel.transform, new Vector2(.5f, .5f), new Vector2(0, -270), new Vector2(740, 95),
                "同じ部屋でもう一度", player.RequestRematch);
            rematchButtonText = rematchButton.GetComponentInChildren<TMP_Text>();
            resultExitButton = Button("ResultExit", resultPanel.transform, new Vector2(.5f, .5f), new Vector2(0, -395), new Vector2(740, 95),
                "メニューに戻る（ルームを退出）", () => OnlineSessionController.Instance?.LeaveRoom());
            rematchButton.navigation = new UnityEngine.UI.Navigation
                { mode = UnityEngine.UI.Navigation.Mode.Explicit, selectOnDown = resultExitButton };
            resultExitButton.navigation = new UnityEngine.UI.Navigation
                { mode = UnityEngine.UI.Navigation.Mode.Explicit, selectOnUp = rematchButton };
            resultPanel.SetActive(false);
        }

        internal void PresentResult(int winner, int localSlot, int ownScore, int opponentScore)
        {
            bool opening = !resultPanel.activeSelf;
            resultPanel.SetActive(true);
            if (opening && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(rematchButton.gameObject);
            resultTitle.text = ResultTitle(winner, localSlot);
            resultTitle.color = winner < 0 ? Color.white : winner == localSlot ? new Color(1f, .83f, .25f) : new Color(.65f, .8f, 1f);
            resultScores.text = $"あなた　{ownScore} 点\n相手　{opponentScore} 点";
            resultDetail.text = winner < 0 ? "両者ともおつかれさまでした" : winner == localSlot ? "おめでとうございます！" : "次の対戦に挑戦しよう";
            OnlineTouchInput.Reset();
        }

        internal static string ResultTitle(int winner, int localSlot) => winner < 0 ? "引き分け" : winner == localSlot ? "あなたの勝利！" : "敗北";

        public void ShowNotice(string text, Color color, float seconds)
        {
            noticeText.text = text;
            noticeText.color = color;
            noticeColor = color;
            noticeUntil = Time.unscaledTime + seconds;
        }
        internal void PresentRespawn(float remaining)
        {
            brokenPanel.SetActive(true);
            brokenText.text = $"復活まで {Mathf.CeilToInt(Mathf.Max(0, remaining))} 秒";
        }


        private void LateUpdate() { UpdateSafeArea(); UpdateDeliveryGuide(); }

        private void UpdateSafeArea()
        {
            if (safeRoot == null) return;
            var safe = OnlineMobileSupport.SafeArea;
            var screen = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            safeRoot.anchorMin = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
            safeRoot.anchorMax = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
            var canvas = ((RectTransform)transform).rect.size;
            var available = Vector2.Scale(canvas, safeRoot.anchorMax - safeRoot.anchorMin);
            contentRoot.localScale = Vector3.one * OnlineMobileSupport.FitScale(available, contentRoot.sizeDelta);
        }

        private void UpdateDeliveryGuide()
        {
            if (deliveryText == null) return;
            if (player != null && Time.unscaledTime >= nextCargoSearch)
            {
                nextCargoSearch = Time.unscaledTime + .2f;
                localCargo = null;
                foreach (var cargo in FindObjectsByType<OnlineCargo>(FindObjectsSortMode.None))
                    if (cargo.IsSpawned && cargo.Phase.Value == OnlineCargoPhase.Carried && cargo.CarrierSlot.Value == player.Slot)
                    { localCargo = cargo; break; }
                if (destination == null)
                    foreach (var goal in FindObjectsByType<OnlineGoal>(FindObjectsSortMode.None))
                        if (goal.ScoringSlot == player.Slot) { destination = goal; break; }
            }
            bool visible = player != null && player.IsSpawned && player.Alive.Value && localCargo != null &&
                localCargo.IsSpawned && localCargo.Phase.Value == OnlineCargoPhase.Carried && destination != null && player.LocalCamera != null &&
                OnlineMatchManager.Instance != null && OnlineMatchManager.Instance.CanPlay();
            deliveryText.gameObject.SetActive(visible);
            destinationText.gameObject.SetActive(visible);
            destinationArrow.gameObject.SetActive(visible);
            if (!visible) return;
            var target = destination.DeliveryPoint;
            float distance = Vector3.Distance(player.transform.position, target);
            deliveryText.text = $"{OnlineCargoRules.Name(localCargo.Kind.Value, localCargo.IsSpecial.Value)}  {localCargo.DeliveryScore}点 — 黄色の配送先へ\n陣地で紐を離して接地させると配達完了";
            destinationText.text = "▼ あなたの配送先\n" + Mathf.CeilToInt(distance) + " m";
            var viewport = player.LocalCamera.WorldToViewportPoint(target);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(contentRoot,
                new Vector2(viewport.x * Screen.width, viewport.y * Screen.height), null, out var point);
            var direction = point;
            if (viewport.z < 0) { direction = -direction; point = -point; }
            if (direction.sqrMagnitude < .0001f) direction = Vector2.down;
            var canvasSize = contentRoot.rect.size;
            var limits = new Vector2(Mathf.Max(1, canvasSize.x * .5f - 190), Mathf.Max(1, canvasSize.y * .5f - 170));
            bool offscreen = viewport.z < 0 || Mathf.Abs(point.x) > limits.x || Mathf.Abs(point.y) > limits.y;
            if (offscreen) point /= Mathf.Max(Mathf.Abs(point.x) / limits.x, Mathf.Abs(point.y) / limits.y, .001f);
            destinationText.rectTransform.anchoredPosition = point;
            destinationArrow.gameObject.SetActive(offscreen);
            destinationArrow.rectTransform.anchoredPosition = point + Vector2.up * 65;
            destinationArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90);
        }

        private void Update()
        {
            if (player == null || !player.IsSpawned) return;
            var match = OnlineMatchManager.Instance;
            UpdateSpecialGuide(match);
            if (mobileHud != null && OnlineMobileSupport.IsNativeMobile && match != null)
                mobileHud.text = $"HP {player.Hp.Value}/{player.MaxHp}　得点 {match.GetScore(player.Slot)}\n{OnlinePlayerController.GetPhaseLabel(match)}";
            bool finished = match != null && match.Phase.Value == OnlineMatchPhase.Finished;
            deliveryNotice.gameObject.SetActive(Time.unscaledTime < deliveryNoticeUntil && !finished);
            deliveryNotice.rectTransform.localScale = Vector3.one * (1 + .08f * Mathf.Clamp01((deliveryNoticeUntil - Time.unscaledTime - 2f) * 2f));
            bool broken = !player.Alive.Value && !finished;
            brokenPanel.SetActive(broken);
            if (broken) PresentRespawn(player.RespawnRemaining);
            noticeText.gameObject.SetActive(!broken && !finished && Time.unscaledTime < noticeUntil);
            impactFlash.color = !broken && !finished ? new Color(noticeColor.r, noticeColor.g, noticeColor.b,
                Mathf.Clamp01((noticeUntil - Time.unscaledTime) * .6f) * .18f) : Color.clear;
            hinderText.text = player.IsHindered && !finished ? "被弾で減速中！  旋回・上昇／下降は操作できます" : "";
            if (!finished) resultPanel.SetActive(false);
            if (finished) PresentResult(match.WinnerSlot.Value, player.Slot, match.GetScore(player.Slot), match.GetScore(1 - player.Slot));
            if (finished)
            {
                bool voted = (match.RematchVotes.Value & (1 << player.Slot)) != 0;
                rematchButton.interactable = match.CanRequestRematch && !voted;
                if (!rematchButton.interactable && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == rematchButton.gameObject)
                    EventSystem.current.SetSelectedGameObject(resultExitButton.gameObject);
                rematchButtonText.text = !match.CanRequestRematch ? "相手の接続を待っています" : voted ? "再戦希望済み — 相手を待っています" : "同じ部屋でもう一度";
            }
            var waiting = match == null || match.Phase.Value == OnlineMatchPhase.Waiting;
            var countdown = match != null && match.Phase.Value == OnlineMatchPhase.Countdown;
            readyPanel.SetActive(waiting || countdown);
            touchPanel.SetActive(showTouch && match != null && match.CanPlay() && player.Alive.Value);
            if (!touchPanel.activeSelf) OnlineTouchInput.Reset();
            if (countdown)
            {
                readyText.text = "まもなく開始\n" + Mathf.CeilToInt(match.PhaseSeconds.Value);
                readyButton.gameObject.SetActive(false);
            }
            else if (waiting)
            {
                readyText.text = showTouch ? "操作の準備はできましたか？\n左スティック：前後・左右移動\n右スティック：旋回・上昇／下降\n荷物は接触で取得・ボタンで離す\n準備完了 " + (match == null ? 0 : match.ConfirmedPlayerCount) + "/2" : "操作の準備はできましたか？\n" +
                    "WASD／左スティック：移動　Q・E／右：旋回\nSpace・Shift／右上下：上昇・下降\n荷物は接触で取得・R／A（×）で離す\n準備完了 " + (match == null ? 0 : match.ConfirmedPlayerCount) + "/2";
                readyButton.gameObject.SetActive(true);
                readyButton.interactable = player.SceneReady.Value && !player.MatchReady.Value;
                readyButtonText.text = player.MatchReady.Value ? "相手の準備完了を待っています" : showTouch ? "準備完了" : "準備完了  (Enter / START)";
            }
        }

        private void UpdateSpecialGuide(OnlineMatchManager match)
        {
            bool active = match != null && match.CanPlay();
            cargoLegend.gameObject.SetActive(active);
            specialStatus.gameObject.SetActive(active && OnlineCargoRules.ShowSpecialStatus(match.SpecialActive.Value, match.NextSpecialSeconds.Value));
            specialMarker.gameObject.SetActive(active && match.SpecialActive.Value && player.LocalCamera != null &&
                !(localCargo != null && localCargo.IsSpawned && localCargo.IsSpecial.Value && localCargo.CarrierSlot.Value == player.Slot));
            if (!active) return;
            specialStatus.text = match.SpecialActive.Value ? $"特別配送 350点  残り{Mathf.CeilToInt(match.SpecialSeconds.Value)}秒" :
                $"次の特別配送まで {Mathf.CeilToInt(match.NextSpecialSeconds.Value)}秒";
            if (!specialMarker.gameObject.activeSelf) return;
            var target = match.SpecialPosition.Value;
            var camera = player.LocalCamera;
            var viewport = camera.WorldToViewportPoint(target);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(contentRoot,
                new Vector2(viewport.x * Screen.width, viewport.y * Screen.height), null, out var point);
            if (viewport.z < 0) point = -point;
            if (point.sqrMagnitude < .001f) point = Vector2.down;
            var limits = new Vector2(730, 325);
            bool offscreen = viewport.z < 0 || Mathf.Abs(point.x) > limits.x || Mathf.Abs(point.y) > limits.y;
            if (offscreen) point *= 1 / Mathf.Max(Mathf.Abs(point.x) / limits.x, Mathf.Abs(point.y) / limits.y, .001f);
            specialMarker.rectTransform.anchoredPosition = point;
            specialMarker.text = (offscreen ? (Mathf.Abs(point.x) > Mathf.Abs(point.y) ? (point.x > 0 ? "▶ " : "◀ ") : (point.y > 0 ? "▲ " : "▼ ")) : "▼ ") +
                $"特別配送\n{Mathf.CeilToInt(Vector3.Distance(player.transform.position, target))} m";
        }

        private void Stick(string name, Vector2 anchor, Vector2 position, bool look, string label)
        {
            var rect = Rect(name, touchPanel.transform, anchor, position, new Vector2(320, 320));
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = new Color(.04f, .1f, .16f, .55f);
            var stick = rect.gameObject.AddComponent<OnlineTouchStick>();
            stick.IsLookStick = look;
            stick.Handle = Rect("Handle", rect, new Vector2(.5f, .5f), Vector2.zero, new Vector2(95, 95));
            var handle = stick.Handle.gameObject.AddComponent<UnityEngine.UI.Image>();
            handle.color = new Color(.4f, .85f, 1, .8f);
            handle.raycastTarget = false;
            Label("Label", rect, new Vector2(.5f, 1), new Vector2(0, 45), new Vector2(390, 60), label, 30);
        }

        private UnityEngine.UI.Button Button(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string text, UnityEngine.Events.UnityAction action)
        {
            var rect = Rect(name, parent, anchor, pos, size);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = new Color(.08f, .35f, .48f, .95f);
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            button.onClick.AddListener(action);
            Label("Label", rect, new Vector2(.5f, .5f), Vector2.zero, size - new Vector2(20, 10), text, 30);
            return button;
        }

        private TMP_Text Label(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string text, int fontSize)
        {
            var label = Rect(name, parent, anchor, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            return rect;
        }
        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            foreach (var stick in GetComponentsInChildren<OnlineTouchStick>(true)) stick.ResetStick();
            OnlineTouchInput.Reset();
        }
        private void OnApplicationPause(bool paused) { if (paused) OnApplicationFocus(false); }
        private void OnDestroy()
        {
            OnlineTouchInput.Reset();
            if (ownedEventSystem != null) Destroy(ownedEventSystem);
            else
            {
                if (addedModule != null) Destroy(addedModule);
                if (reenabledModule != null) reenabledModule.enabled = false;
                foreach (var module in disabledModules) if (module != null) module.enabled = true;
            }
            if (font != null)
            {
                foreach (var texture in font.atlasTextures) if (texture != null) Destroy(texture);
                if (font.material != null) Destroy(font.material);
                Destroy(font);
            }
        }
    }
}
