using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BlazeRoyale
{
    public class BRVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform handle;
        public float maxRadius = 78f;
        public Vector2 Value { get; private set; }

        private RectTransform _bg;

        private void Awake() => _bg = GetComponent<RectTransform>();

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (_bg == null || handle == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_bg, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                Vector2 clamped = Vector2.ClampMagnitude(local, maxRadius);
                handle.anchoredPosition = clamped;
                Value = clamped / maxRadius;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
        }
    }

    public class BRLookPad : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private Vector2 _lastPos;

        public void OnPointerDown(PointerEventData eventData) => _lastPos = eventData.position;

        public void OnDrag(PointerEventData eventData)
        {
            Vector2 delta = eventData.position - _lastPos;
            _lastPos = eventData.position;
            if (BRPlayerController.Instance != null)
                BRPlayerController.Instance.AddLookDelta(delta);
        }
    }

    public class BRHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public System.Action<bool> OnHoldChanged;

        public void OnPointerDown(PointerEventData eventData) => OnHoldChanged?.Invoke(true);
        public void OnPointerUp(PointerEventData eventData) => OnHoldChanged?.Invoke(false);
        public void OnPointerExit(PointerEventData eventData) => OnHoldChanged?.Invoke(false);
    }

    public class BRMobileHUD : MonoBehaviour
    {
        public static BRMobileHUD Instance { get; private set; }

        private Font _font;
        private Sprite _circleSprite;
        private Sprite _ringSprite;

        private GameObject _lobbyPanel;
        private GameObject _hudPanel;
        private GameObject _endPanel;

        private BRVirtualJoystick _joystick;
        private Text _aliveText;
        private Text _killsText;
        private Text _zoneTimerText;
        private Text _killFeedText;
        private Text _announceText;
        private Text _weapon1Text;
        private Text _weapon2Text;
        private Text _ammoMainText;
        private Text _hpText;
        private Text _medkitText;
        private Text _glooText;
        private Text _progressText;
        private Text _hitPopupText;
        private Text _zoneWarnText;
        private Text _endTitleText;
        private Text _endStatsText;
        private Button _vehicleBtn;
        private Text _vehicleBtnText;
        private Text _speedText;

        private Image _hpFill;
        private Image _armorFill;
        private Image _crosshairImg;
        private Image _scopeOverlay;
        private Image _progressFill;
        private GameObject _progressRoot;

        private RectTransform _mapPlayerDot;
        private RectTransform _mapSafeCircle;
        private RectTransform _mapNextCircle;
        private readonly List<RectTransform> _mapEnemyBlips = new List<RectTransform>();
        private RectTransform _minimapRoot;

        private float _announceTimer;
        private float _hitPopupTimer;
        private readonly List<string> _killFeedLines = new List<string>();

        private void Awake()
        {
            Instance = this;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 24);
            _circleSprite = BRMaterials.CreateCircleSprite(64);
            _ringSprite = BRMaterials.CreateRingSprite(96, 0.08f);

            EnsureEventSystem();
            BuildUI();
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildUI()
        {
            GameObject canvasGo = new GameObject("MobileCanvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildLobby(canvasGo.transform);
            BuildInGameHUD(canvasGo.transform);
            BuildEndScreen(canvasGo.transform);

            SetScreenMode(GameState.Lobby);
        }

        private void BuildLobby(Transform parent)
        {
            _lobbyPanel = CreatePanel("LobbyPanel", parent, new Color(0.03f, 0.05f, 0.09f, 0.42f));

            Text title = CreateText("Title", _lobbyPanel.transform, "BLAZE ROYALE", 88, new Color(1f, 0.72f, 0.14f), TextAnchor.MiddleLeft);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90f, -150f), new Vector2(820f, 120f));

            Text sub = CreateText("SubTitle", _lobbyPanel.transform, "OPEN-WORLD 3D ISLAND  |  VEHICLES & 20 PLAYERS", 30, new Color(0.78f, 0.90f, 1f), TextAnchor.MiddleLeft);
            SetRect(sub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(94f, -230f), new Vector2(880f, 54f));

            Text features = CreateText("Features", _lobbyPanel.transform,
                "• Sculpted 3D Terrain, Hills, Roads & Enterable Buildings\n• Drivable Tactical Off-Road Jeeps\n• Articulated 3D Characters, M4 / M1887 / AWM Weapons\n• Gloo Walls, Explosive Barrels, Airdrop & Shrinking Zone",
                27, Color.white, TextAnchor.UpperLeft);
            SetRect(features.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(94f, -40f), new Vector2(820f, 240f));

            Button startBtn = CreateButton("StartMatchBtn", _lobbyPanel.transform, "DROP IN (PLAY)", 40, new Color(1f, 0.52f, 0.08f), Color.white, () =>
            {
                if (BRGameManager.Instance != null) BRGameManager.Instance.StartMatch();
            });
            SetRect(startBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-320f, 130f), new Vector2(460f, 120f));
        }

        private void BuildInGameHUD(Transform parent)
        {
            _hudPanel = CreatePanel("InGameHUD", parent, Color.clear);

            GameObject lookPadGo = CreatePanel("LookPad", _hudPanel.transform, new Color(0f, 0f, 0f, 0f));
            SetRect(lookPadGo.GetComponent<RectTransform>(), new Vector2(0.38f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, true);
            lookPadGo.AddComponent<BRLookPad>();

            GameObject scopeGo = CreatePanel("ScopeOverlay", _hudPanel.transform, new Color(0f, 0f, 0f, 0.28f));
            _scopeOverlay = scopeGo.GetComponent<Image>();
            _scopeOverlay.raycastTarget = false;
            scopeGo.SetActive(false);

            // Top-Left Minimap
            GameObject mapGo = CreatePanel("Minimap", _hudPanel.transform, new Color(0.08f, 0.14f, 0.18f, 0.85f));
            _minimapRoot = mapGo.GetComponent<RectTransform>();
            SetRect(_minimapRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -150f), new Vector2(230f, 230f));

            GameObject nextCircleGo = new GameObject("NextZone");
            nextCircleGo.transform.SetParent(_minimapRoot, false);
            _mapNextCircle = nextCircleGo.AddComponent<RectTransform>();
            Image nci = nextCircleGo.AddComponent<Image>();
            nci.sprite = _ringSprite;
            nci.color = new Color(1f, 1f, 1f, 0.7f);
            nci.raycastTarget = false;

            GameObject safeCircleGo = new GameObject("SafeZone");
            safeCircleGo.transform.SetParent(_minimapRoot, false);
            _mapSafeCircle = safeCircleGo.AddComponent<RectTransform>();
            Image sci = safeCircleGo.AddComponent<Image>();
            sci.sprite = _ringSprite;
            sci.color = new Color(0.22f, 0.78f, 1f, 0.95f);
            sci.raycastTarget = false;

            GameObject playerDotGo = new GameObject("PlayerDot");
            playerDotGo.transform.SetParent(_minimapRoot, false);
            _mapPlayerDot = playerDotGo.AddComponent<RectTransform>();
            _mapPlayerDot.sizeDelta = new Vector2(14f, 14f);
            Image pdi = playerDotGo.AddComponent<Image>();
            pdi.sprite = _circleSprite;
            pdi.color = new Color(1f, 0.85f, 0.15f);
            pdi.raycastTarget = false;

            for (int i = 0; i < 6; i++)
            {
                GameObject blip = new GameObject("EnemyBlip");
                blip.transform.SetParent(_minimapRoot, false);
                RectTransform brt = blip.AddComponent<RectTransform>();
                brt.sizeDelta = new Vector2(9f, 9f);
                Image bi = blip.AddComponent<Image>();
                bi.sprite = _circleSprite;
                bi.color = Color.red;
                bi.raycastTarget = false;
                blip.SetActive(false);
                _mapEnemyBlips.Add(brt);
            }

            _zoneTimerText = CreateText("ZoneTimer", _hudPanel.transform, "ZONE 00:28", 24, new Color(0.45f, 0.88f, 1f), TextAnchor.MiddleCenter);
            SetRect(_zoneTimerText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -290f), new Vector2(230f, 38f));

            // Top-Right Alive + Kills + Kill Feed
            GameObject statsBox = CreatePanel("TopRightStats", _hudPanel.transform, new Color(0.05f, 0.08f, 0.12f, 0.72f));
            SetRect(statsBox.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-190f, -62f), new Vector2(320f, 76f));
            _aliveText = CreateText("Alive", statsBox.transform, "ALIVE 20", 30, new Color(1f, 0.82f, 0.2f), TextAnchor.MiddleLeft);
            SetRect(_aliveText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(90f, 0f), new Vector2(150f, 60f));
            _killsText = CreateText("Kills", statsBox.transform, "KILLS 0", 30, new Color(1f, 0.38f, 0.35f), TextAnchor.MiddleRight);
            SetRect(_killsText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-86f, 0f), new Vector2(150f, 60f));

            _killFeedText = CreateText("KillFeed", _hudPanel.transform, "", 22, new Color(0.95f, 0.95f, 0.95f), TextAnchor.UpperRight);
            SetRect(_killFeedText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-240f, -175f), new Vector2(440f, 130f));

            // Center Crosshair & Hit Popup & Announcements
            GameObject chGo = new GameObject("Crosshair");
            chGo.transform.SetParent(_hudPanel.transform, false);
            _crosshairImg = chGo.AddComponent<Image>();
            _crosshairImg.sprite = _ringSprite;
            _crosshairImg.color = new Color(1f, 1f, 1f, 0.88f);
            _crosshairImg.raycastTarget = false;
            SetRect(_crosshairImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));

            _hitPopupText = CreateText("HitPopup", _hudPanel.transform, "", 38, Color.yellow, TextAnchor.MiddleCenter);
            _hitPopupText.raycastTarget = false;
            SetRect(_hitPopupText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 56f), new Vector2(280f, 60f));

            _announceText = CreateText("Announcement", _hudPanel.transform, "", 36, new Color(1f, 0.85f, 0.2f), TextAnchor.MiddleCenter);
            _announceText.raycastTarget = false;
            SetRect(_announceText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(800f, 70f));

            _zoneWarnText = CreateText("ZoneWarn", _hudPanel.transform, "OUTSIDE SAFE ZONE!", 30, new Color(0.3f, 0.8f, 1f), TextAnchor.MiddleCenter);
            _zoneWarnText.raycastTarget = false;
            SetRect(_zoneWarnText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -165f), new Vector2(500f, 50f));
            _zoneWarnText.gameObject.SetActive(false);

            _speedText = CreateText("SpeedText", _hudPanel.transform, "", 34, new Color(0.35f, 0.95f, 0.65f), TextAnchor.MiddleCenter);
            _speedText.raycastTarget = false;
            SetRect(_speedText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 240f), new Vector2(280f, 50f));
            _speedText.gameObject.SetActive(false);

            // Reload / Heal Progress Bar
            _progressRoot = CreatePanel("ProgressRoot", _hudPanel.transform, new Color(0f, 0f, 0f, 0.7f));
            SetRect(_progressRoot.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -92f), new Vector2(260f, 34f));
            GameObject pFillGo = CreatePanel("ProgressFill", _progressRoot.transform, new Color(1f, 0.72f, 0.1f));
            _progressFill = pFillGo.GetComponent<Image>();
            SetRect(_progressFill.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, true);
            _progressText = CreateText("ProgressText", _progressRoot.transform, "RELOADING...", 20, Color.white, TextAnchor.MiddleCenter);
            SetRect(_progressText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, true);
            _progressRoot.SetActive(false);

            // Bottom-Center HP, Armor & Weapon Cards
            GameObject armorBg = CreatePanel("ArmorBg", _hudPanel.transform, new Color(0.1f, 0.1f, 0.14f, 0.8f));
            SetRect(armorBg.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(440f, 16f));
            GameObject armorFillGo = CreatePanel("ArmorFill", armorBg.transform, new Color(0.25f, 0.75f, 1f));
            _armorFill = armorFillGo.GetComponent<Image>();
            SetRect(_armorFill.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, true);

            GameObject hpBg = CreatePanel("HpBg", _hudPanel.transform, new Color(0.1f, 0.1f, 0.14f, 0.88f));
            SetRect(hpBg.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 114f), new Vector2(440f, 34f));
            GameObject hpFillGo = CreatePanel("HpFill", hpBg.transform, new Color(0.18f, 0.85f, 0.35f));
            _hpFill = hpFillGo.GetComponent<Image>();
            SetRect(_hpFill.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, true);
            _hpText = CreateText("HpText", hpBg.transform, "200 / 200", 22, Color.white, TextAnchor.MiddleCenter);
            SetRect(_hpText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, true);

            Button slot1 = CreateButton("Slot1", _hudPanel.transform, "1: M4 BLAZE", 22, new Color(0.12f, 0.16f, 0.22f, 0.88f), Color.white, () =>
            {
                if (BRPlayerController.Instance != null) BRPlayerController.Instance.SelectSlot(0);
            });
            SetRect(slot1.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-115f, 56f), new Vector2(215f, 64f));
            _weapon1Text = slot1.GetComponentInChildren<Text>();

            Button slot2 = CreateButton("Slot2", _hudPanel.transform, "2: M1887", 22, new Color(0.12f, 0.16f, 0.22f, 0.88f), Color.white, () =>
            {
                if (BRPlayerController.Instance != null) BRPlayerController.Instance.SelectSlot(1);
            });
            SetRect(slot2.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(115f, 56f), new Vector2(215f, 64f));
            _weapon2Text = slot2.GetComponentInChildren<Text>();

            _ammoMainText = CreateText("AmmoMain", _hudPanel.transform, "30 / 90", 30, new Color(1f, 0.88f, 0.28f), TextAnchor.MiddleCenter);
            SetRect(_ammoMainText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 182f), new Vector2(260f, 40f));

            Button medBtn = CreateButton("MedkitBtn", _hudPanel.transform, "MED\n(2)", 22, new Color(0.12f, 0.55f, 0.25f, 0.9f), Color.white, () =>
            {
                if (BRPlayerController.Instance != null) BRPlayerController.Instance.TriggerMedkit();
            });
            SetRect(medBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-310f, 92f), new Vector2(105f, 105f));
            _medkitText = medBtn.GetComponentInChildren<Text>();

            Button glooBtn = CreateButton("GlooBtn", _hudPanel.transform, "GLOO\n(2)", 22, new Color(0.12f, 0.52f, 0.78f, 0.9f), Color.white, () =>
            {
                if (BRPlayerController.Instance != null) BRPlayerController.Instance.TriggerGlooWall();
            });
            SetRect(glooBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(310f, 92f), new Vector2(105f, 105f));
            _glooText = glooBtn.GetComponentInChildren<Text>();

            // Vehicle Drive / Exit Button (appears near a Jeep or when driving)
            _vehicleBtn = CreateButton("VehicleBtn", _hudPanel.transform, "DRIVE JEEP", 24, new Color(0.95f, 0.58f, 0.12f, 0.95f), Color.white, () =>
            {
                if (BRPlayerController.Instance != null) BRPlayerController.Instance.ToggleVehicle();
            });
            SetRect(_vehicleBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 295f), new Vector2(240f, 70f));
            _vehicleBtnText = _vehicleBtn.GetComponentInChildren<Text>();
            _vehicleBtn.gameObject.SetActive(false);

            // Left Virtual Joystick
            GameObject joyBg = CreatePanel("JoystickBg", _hudPanel.transform, new Color(1f, 1f, 1f, 0.16f));
            Image joyImg = joyBg.GetComponent<Image>();
            joyImg.sprite = _circleSprite;
            SetRect(joyBg.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(205f, 195f), new Vector2(220f, 220f));

            GameObject joyKnob = CreatePanel("JoystickKnob", joyBg.transform, new Color(1f, 0.75f, 0.2f, 0.88f));
            Image knobImg = joyKnob.GetComponent<Image>();
            knobImg.sprite = _circleSprite;
            knobImg.raycastTarget = false;
            SetRect(joyKnob.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88f, 88f));

            _joystick = joyBg.AddComponent<BRVirtualJoystick>();
            _joystick.handle = joyKnob.GetComponent<RectTransform>();

            GameObject leftFire = CreateHoldButton("LeftFireBtn", _hudPanel.transform, "FIRE", 24, new Color(0.95f, 0.35f, 0.15f, 0.85f), holding =>
            {
                if (BRPlayerController.Instance != null) BRPlayerController.Instance.SetFiring(holding);
            });
            SetRect(leftFire.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(130f, 385f), new Vector2(115f, 115f));

            GameObject rightFire = CreateHoldButton("RightFireBtn", _hudPanel.transform, "FIRE", 32, new Color(1f, 0.28f, 0.12f, 0.92f), holding =>
            {
                if (BRPlayerController.Instance != null) BRPlayerController.Instance.SetFiring(holding);
            });
            SetRect(rightFire.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-190f, 210f), new Vector2(170f, 170f));

            Button adsBtn = CreateButton("AdsBtn", _hudPanel.transform, "SCOPE", 22, new Color(0.14f, 0.22f, 0.34f, 0.9f), Color.white, () =>
            {
                if (BRPlayerController.Instance != null) BRPlayerController.Instance.ToggleADS();
            });
            SetRect(adsBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-120f, 405f), new Vector2(110f, 110f));

            Button jumpBtn = CreateButton("JumpBtn", _hudPanel.transform, "JUMP", 22, new Color(0.18f, 0.22f, 0.28f, 0.88f), Color.white, () =>
            {
                if (BRPlayerController.Instance != null) BRPlayerController.Instance.TriggerJump();
            });
            SetRect(jumpBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-265f, 380f), new Vector2(100f, 100f));

            Button crouchBtn = CreateButton("CrouchBtn", _hudPanel.transform, "CROUCH", 19, new Color(0.18f, 0.22f, 0.28f, 0.88f), Color.white, () =>
            {
                if (BRPlayerController.Instance != null) BRPlayerController.Instance.ToggleCrouch();
            });
            SetRect(crouchBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-375f, 250f), new Vector2(96f, 96f));

            Button reloadBtn = CreateButton("ReloadBtn", _hudPanel.transform, "RELOAD", 20, new Color(0.18f, 0.22f, 0.28f, 0.88f), Color.white, () =>
            {
                if (BRPlayerController.Instance != null) BRPlayerController.Instance.TriggerReload();
            });
            SetRect(reloadBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-365f, 125f), new Vector2(96f, 96f));
        }

        private void BuildEndScreen(Transform parent)
        {
            _endPanel = CreatePanel("EndPanel", parent, new Color(0.02f, 0.03f, 0.06f, 0.86f));

            _endTitleText = CreateText("EndTitle", _endPanel.transform, "BOOYAH!", 96, new Color(1f, 0.82f, 0.14f), TextAnchor.MiddleCenter);
            SetRect(_endTitleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 175f), new Vector2(900f, 130f));

            _endStatsText = CreateText("EndStats", _endPanel.transform, "", 36, Color.white, TextAnchor.MiddleCenter);
            SetRect(_endStatsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(780f, 180f));

            Button retryBtn = CreateButton("RetryBtn", _endPanel.transform, "PLAY AGAIN", 36, new Color(1f, 0.52f, 0.08f), Color.white, () =>
            {
                if (BRGameManager.Instance != null) BRGameManager.Instance.StartMatch();
            });
            SetRect(retryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -175f), new Vector2(380f, 100f));
        }

        public void SetScreenMode(GameState state)
        {
            if (state == GameState.ParachuteDrop)
            {
                _killFeedLines.Clear();
                if (_killFeedText != null) _killFeedText.text = "";
            }
            if (_lobbyPanel != null) _lobbyPanel.SetActive(state == GameState.Lobby);
            if (_hudPanel != null) _hudPanel.SetActive(state == GameState.ParachuteDrop || state == GameState.Playing);
            if (_endPanel != null) _endPanel.SetActive(state == GameState.Victory || state == GameState.Defeat);
        }

        public void ShowEndStats(bool victory, int rank, int kills, float damage, float survivalSec)
        {
            SetScreenMode(victory ? GameState.Victory : GameState.Defeat);
            _endTitleText.text = victory ? "BOOYAH!" : $"ELIMINATED  #{rank}";
            _endTitleText.color = victory ? new Color(1f, 0.84f, 0.12f) : new Color(1f, 0.28f, 0.24f);
            int mins = Mathf.FloorToInt(survivalSec / 60f);
            int secs = Mathf.FloorToInt(survivalSec % 60f);
            _endStatsText.text = $"RANK: #{rank} / 20\nELIMINATIONS: {kills}\nDAMAGE DEALT: {Mathf.RoundToInt(damage)}\nSURVIVAL TIME: {mins:00}:{secs:00}";
        }

        public void ShowHitmarker(bool headshot, float dmg)
        {
            _hitPopupTimer = 0.55f;
            if (_hitPopupText != null)
            {
                _hitPopupText.text = (headshot ? "HEADSHOT " : "") + "-" + Mathf.RoundToInt(dmg);
                _hitPopupText.color = headshot ? new Color(1f, 0.85f, 0.12f) : new Color(1f, 0.35f, 0.32f);
            }
            if (_crosshairImg != null)
                _crosshairImg.color = headshot ? Color.yellow : Color.red;
        }

        public void AddKillFeed(string killer, string victim, bool headshot)
        {
            string tag = headshot ? " [HEADSHOT]" : "";
            _killFeedLines.Insert(0, $"{killer}  >>>  {victim}{tag}");
            if (_killFeedLines.Count > 4) _killFeedLines.RemoveAt(_killFeedLines.Count - 1);
            if (_killFeedText != null)
                _killFeedText.text = string.Join("\n", _killFeedLines);
        }

        public void ShowAnnouncement(string msg, Color col)
        {
            _announceTimer = 2.6f;
            if (_announceText != null)
            {
                _announceText.text = msg;
                _announceText.color = col;
            }
        }

        private void Update()
        {
            BRPlayerController player = BRPlayerController.Instance;
            BRGameManager gm = BRGameManager.Instance;
            if (gm == null || player == null) return;

            if (_joystick != null && _joystick.Value.sqrMagnitude > 0.001f)
                player.SetMoveInput(_joystick.Value);
            else if (_joystick != null && UnityEngine.InputSystem.Touchscreen.current != null)
                player.SetMoveInput(Vector2.zero);

            if (gm.CurrentState != GameState.ParachuteDrop && gm.CurrentState != GameState.Playing)
                return;

            _aliveText.text = "ALIVE " + gm.AliveCount;
            _killsText.text = "KILLS " + gm.PlayerKills;

            float hpFrac = Mathf.Clamp01(player.health / player.maxHealth);
            _hpFill.rectTransform.anchorMax = new Vector2(hpFrac, 1f);
            _hpFill.color = hpFrac < 0.3f ? new Color(0.95f, 0.22f, 0.2f) : new Color(0.18f, 0.85f, 0.35f);
            _hpText.text = $"{Mathf.CeilToInt(player.health)} / {Mathf.RoundToInt(player.maxHealth)}";
            _armorFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(player.armor / player.maxArmor), 1f);

            WeaponInstance w0 = player.Slots[0];
            WeaponInstance w1 = player.Slots[1];
            _weapon1Text.text = (player.ActiveSlot == 0 ? "▶ " : "") + w0.stats.displayName + $" ({w0.magAmmo})";
            _weapon2Text.text = (player.ActiveSlot == 1 ? "▶ " : "") + w1.stats.displayName + $" ({w1.magAmmo})";
            _ammoMainText.text = $"{player.CurrentWeapon.magAmmo} / {player.CurrentWeapon.reserveAmmo}";
            _medkitText.text = $"MED\n({player.medkits})";
            _glooText.text = $"GLOO\n({player.glooWalls})";

            // Vehicle button & speed display
            if (_vehicleBtn != null)
            {
                bool showVeh = !player.IsParachuting && (player.IsDriving || player.NearbyVehicle != null);
                _vehicleBtn.gameObject.SetActive(showVeh);
                if (showVeh)
                    _vehicleBtnText.text = player.IsDriving ? "EXIT JEEP" : "DRIVE JEEP";
            }
            if (_speedText != null)
            {
                _speedText.gameObject.SetActive(player.IsDriving);
                if (player.IsDriving)
                {
                    int kmh = Mathf.RoundToInt(Mathf.Abs(player.CurrentVehicle.CurrentSpeed) * 3.6f);
                    _speedText.text = $"{kmh} KM/H";
                }
            }

            if (_scopeOverlay != null)
                _scopeOverlay.gameObject.SetActive(player.IsADS && player.CurrentWeapon.stats.type == WeaponType.Sniper);

            if (player.IsReloading || player.IsHealing)
            {
                _progressRoot.SetActive(true);
                float p = player.IsReloading ? player.ReloadProgress : player.HealProgress;
                _progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(p), 1f);
                _progressFill.color = player.IsReloading ? new Color(1f, 0.72f, 0.1f) : new Color(0.2f, 0.92f, 0.45f);
                _progressText.text = player.IsReloading ? "RELOADING..." : "HEALING...";
            }
            else
            {
                _progressRoot.SetActive(false);
            }

            if (BRSafeZone.Instance != null)
            {
                BRSafeZone z = BRSafeZone.Instance;
                if (z.IsShrinking)
                    _zoneTimerText.text = "ZONE SHRINKING!";
                else
                {
                    int s = Mathf.CeilToInt(z.PhaseTimer);
                    _zoneTimerText.text = $"ZONE 00:{s:00}";
                }
                _zoneWarnText.gameObject.SetActive(!player.IsParachuting && !z.IsInsideZone(player.transform.position));
                UpdateMinimap(player, z);
            }

            if (_announceTimer > 0f)
            {
                _announceTimer -= Time.deltaTime;
                if (_announceTimer <= 0f && _announceText != null) _announceText.text = "";
            }
            if (_hitPopupTimer > 0f)
            {
                _hitPopupTimer -= Time.deltaTime;
                if (_hitPopupTimer <= 0f)
                {
                    if (_hitPopupText != null) _hitPopupText.text = "";
                    if (_crosshairImg != null) _crosshairImg.color = new Color(1f, 1f, 1f, 0.88f);
                }
            }
        }

        private void UpdateMinimap(BRPlayerController player, BRSafeZone z)
        {
            if (_minimapRoot == null) return;
            float mapSize = 230f;
            float worldSpan = 220f;
            float scale = mapSize / worldSpan;

            _mapPlayerDot.anchoredPosition = new Vector2(player.transform.position.x * scale, player.transform.position.z * scale);
            _mapSafeCircle.anchoredPosition = new Vector2(z.Center.x * scale, z.Center.z * scale);
            _mapSafeCircle.sizeDelta = Vector2.one * (z.CurrentRadius * 2f * scale);
            _mapNextCircle.anchoredPosition = new Vector2(z.NextCenter.x * scale, z.NextCenter.z * scale);
            _mapNextCircle.sizeDelta = Vector2.one * (z.NextRadius * 2f * scale);

            int bIdx = 0;
            for (int i = 0; i < BREnemyBot.AllBots.Count && bIdx < _mapEnemyBlips.Count; i++)
            {
                BREnemyBot b = BREnemyBot.AllBots[i];
                if (b == null || !b.IsAlive) continue;
                if (Vector3.Distance(b.transform.position, player.transform.position) < 62f)
                {
                    _mapEnemyBlips[bIdx].gameObject.SetActive(true);
                    _mapEnemyBlips[bIdx].anchoredPosition = new Vector2(b.transform.position.x * scale, b.transform.position.z * scale);
                    bIdx++;
                }
            }
            for (int i = bIdx; i < _mapEnemyBlips.Count; i++)
                _mapEnemyBlips[i].gameObject.SetActive(false);
        }

        private GameObject CreatePanel(string name, Transform parent, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = col;
            SetRect(go.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
            return go;
        }

        private Text CreateText(string name, Transform parent, string text, int size, Color col, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = col;
            t.alignment = align;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        private Button CreateButton(string name, Transform parent, string label, int fontSize, Color bgCol, Color textCol, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = bgCol;
            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            Text t = CreateText("Label", go.transform, label, fontSize, textCol, TextAnchor.MiddleCenter);
            SetRect(t.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
            return btn;
        }

        private GameObject CreateHoldButton(string name, Transform parent, string label, int fontSize, Color bgCol, System.Action<bool> onHold)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = _circleSprite;
            img.color = bgCol;
            BRHoldButton hb = go.AddComponent<BRHoldButton>();
            hb.OnHoldChanged = onHold;
            Text t = CreateText("Label", go.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter);
            t.raycastTarget = false;
            SetRect(t.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
            return go;
        }

        private void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, bool stretch = false)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            if (stretch)
            {
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }
    }
}