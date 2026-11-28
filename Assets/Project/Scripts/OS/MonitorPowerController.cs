using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;
using Project.LarpCore;

namespace Project.LinuxOS
{
    public class MonitorPowerController : MonoBehaviour
    {
        public enum PowerState
        {
            Off,
            Booting,
            Login,
            LoggingIn,
            Desktop
        }

        [Header("Screen UI")]
        [SerializeField] private Image _screenDisplay;
        [SerializeField] private GameObject _powerButtonObject;
        [SerializeField] private Button _powerButton;

        [Header("Legacy Video Hooks")]
        [SerializeField] private RawImage _bootVideoScreen;
        [SerializeField] private VideoPlayer _videoPlayer;
        [SerializeField] private VideoClip _bootVideoClip;

        [Header("Legacy Login Hooks")]
        [SerializeField] private GameObject _loginScreen;
        [SerializeField] private Button _loginButton;
        [SerializeField] private RawImage _loginSpinnerVideo;
        [SerializeField] private VideoClip _loginSpinnerClip;

        [Header("State Colors")]
        [SerializeField] private Color _offColor = new Color(0.025f, 0.028f, 0.032f, 1f);
        [SerializeField] private Color _desktopColor = new Color(0.05f, 0.07f, 0.09f, 1f);

        [Header("Desktop Container")]
        [SerializeField] private GameObject _desktopContent;

        private PowerState _currentState = PowerState.Off;
        private LarpDesktopOS _desktopOS;

        private GameObject _customPowerOverlay;
        private GameObject _bootConsoleOverlay;
        private TextMeshProUGUI _bootConsoleText;
        private GameObject _customLoginOverlay;
        private TextMeshProUGUI _loginClockText;
        private GameObject _loginButtonsRow;
        private GameObject _loginProgressBlock;
        private Image _loginProgressFill;
        private TextMeshProUGUI _loginProgressLabel;

        private Coroutine _sequenceCoroutine;
        private bool _uiBuilt;

        private static readonly string[] BootLines =
        {
            "<color=#D9682A>L.A.R.P. CORP WORKSTATION UEFI v4.12.0 (x86_64)</color>",
            "<color=#7E8794>CPU: Xeon E-2246G @ 3.60GHz  |  MEM: 16384 MB ECC OK</color>",
            "<color=#7E8794>NVMe0: LARP-SYS-256GB [LUKS2 AES-XTS-512]</color>",
            "",
            "[ <color=#3DB861>OK</color> ] Mounted /boot/efi and verified kernel signature.",
            "[ <color=#3DB861>OK</color> ] Started udev Kernel Device Manager.",
            "[ <color=#3DB861>OK</color> ] Mounted /home/nullptr (ext4, rw, relatime).",
            "[ <color=#3DB861>OK</color> ] Reached target Local File Systems.",
            "[ <color=#3DB861>OK</color> ] Started NetworkManager (wlan0 interface ready).",
            "[ <color=#3DB861>OK</color> ] Started LARP-Proxy Routing Daemon.",
            "[ <color=#3DB861>OK</color> ] Started TraceWatchdog Intrusion Sensor.",
            "[ <color=#3DB861>OK</color> ] Initialized zeroDay local socket & mail spool.",
            "[ <color=#3DB861>OK</color> ] Starting L.A.R.P. Display Manager (tty7)..."
        };

        public PowerState CurrentState => _currentState;
        public event Action<PowerState> OnPowerStateChanged;

        private void Awake()
        {
            if (_powerButton != null)
                _powerButton.onClick.AddListener(TurnOn);

            if (_loginButton != null)
                _loginButton.onClick.AddListener(StartLoginSequence);

            if (_videoPlayer != null)
                _videoPlayer.Stop();
        }

        private void Start()
        {
            EnsureDesktopCreated();
            EnsureCustomBootUi();
            HideLegacyMedia();
            TurnOff();
        }

        private void Update()
        {
            if (_currentState == PowerState.Login && _loginClockText != null && PlayerState.Instance != null)
            {
                var ps = PlayerState.Instance;
                _loginClockText.text = $"{ps.CurrentHour:00}:{ps.CurrentMinute:00}  |  DAY {ps.CurrentDay}";
            }

            if (PlayerStateController.Instance == null || !PlayerStateController.Instance.IsAtComputer)
                return;

            if (Keyboard.current == null)
                return;

            if (_currentState == PowerState.Booting)
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
                {
                    StopSequence();
                    SetState(PowerState.Login);
                }
            }
            else if (_currentState == PowerState.Login)
            {
                if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
                {
                    StartLoginSequence();
                }
            }
            else if (_currentState == PowerState.LoggingIn)
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    StopSequence();
                    SetState(PowerState.Desktop);
                }
            }
        }

        private void OnDestroy()
        {
            StopSequence();

            if (_powerButton != null)
                _powerButton.onClick.RemoveListener(TurnOn);

            if (_loginButton != null)
                _loginButton.onClick.RemoveListener(StartLoginSequence);
        }

        private void HideLegacyMedia()
        {
            if (_powerButtonObject != null) _powerButtonObject.SetActive(false);
            if (_bootVideoScreen != null) _bootVideoScreen.gameObject.SetActive(false);
            if (_loginScreen != null) _loginScreen.SetActive(false);
            if (_loginSpinnerVideo != null) _loginSpinnerVideo.gameObject.SetActive(false);
            if (_videoPlayer != null)
            {
                _videoPlayer.Stop();
                _videoPlayer.enabled = false;
            }
        }

        private void EnsureDesktopCreated()
        {
            if (_desktopContent == null)
            {
                Transform canvasParent = _screenDisplay != null ? _screenDisplay.transform.parent : transform;
                var desktopGo = new GameObject("LarpDesktopOS", typeof(RectTransform));
                desktopGo.transform.SetParent(canvasParent, false);
                var rt = desktopGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                _desktopContent = desktopGo;
                _desktopOS = desktopGo.AddComponent<LarpDesktopOS>();
            }
            else
            {
                _desktopOS = _desktopContent.GetComponent<LarpDesktopOS>();
                if (_desktopOS == null)
                    _desktopOS = _desktopContent.AddComponent<LarpDesktopOS>();
            }
        }

        private void EnsureCustomBootUi()
        {
            if (_uiBuilt)
                return;

            Transform canvasParent = _screenDisplay != null ? _screenDisplay.transform.parent : transform;
            if (canvasParent == null)
                return;

            _uiBuilt = true;
            BuildPowerOverlay(canvasParent);
            BuildBootConsoleOverlay(canvasParent);
            BuildLoginOverlay(canvasParent);
        }

        private void BuildPowerOverlay(Transform parent)
        {
            var overlayRt = UITheme.CreatePanel(parent, "PowerStandbyOverlay", new Color(0.03f, 0.035f, 0.04f, 1f));
            _customPowerOverlay = overlayRt.gameObject;
            StretchFull(overlayRt);

            var ledRt = UITheme.CreatePanel(overlayRt, "StandbyLed", new Color(0.85f, 0.41f, 0.16f, 0.75f));
            ledRt.anchorMin = new Vector2(1f, 0f);
            ledRt.anchorMax = new Vector2(1f, 0f);
            ledRt.pivot = new Vector2(1f, 0f);
            ledRt.anchoredPosition = new Vector2(-24f, 20f);
            ledRt.sizeDelta = new Vector2(8f, 8f);

            var standbyTxt = UITheme.CreateText(overlayRt, "StandbyTxt", "NO SIGNAL  |  STANDBY", 12,
                new Color(0.38f, 0.42f, 0.48f, 1f), TextAlignmentOptions.BottomRight, FontStyles.Normal, monospace: true);
            var stRt = standbyTxt.rectTransform;
            stRt.anchorMin = new Vector2(1f, 0f);
            stRt.anchorMax = new Vector2(1f, 0f);
            stRt.pivot = new Vector2(1f, 0f);
            stRt.anchoredPosition = new Vector2(-40f, 15f);
            stRt.sizeDelta = new Vector2(260f, 20f);

            var btnRt = UITheme.CreatePanel(overlayRt, "PowerButtonFrame", new Color(0.10f, 0.11f, 0.13f, 1f));
            btnRt.anchorMin = new Vector2(0.5f, 0.5f);
            btnRt.anchorMax = new Vector2(0.5f, 0.5f);
            btnRt.pivot = new Vector2(0.5f, 0.5f);
            btnRt.sizeDelta = new Vector2(240f, 76f);

            var outline = btnRt.gameObject.AddComponent<Outline>();
            outline.effectColor = UITheme.WindowOrange;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var btn = btnRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = btnRt.GetComponent<Image>();
            var colors = btn.colors;
            colors.normalColor = new Color(0.10f, 0.11f, 0.13f, 1f);
            colors.highlightedColor = new Color(0.16f, 0.18f, 0.21f, 1f);
            colors.pressedColor = new Color(0.08f, 0.09f, 0.10f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(TurnOn);

            var iconGo = new GameObject("PowerIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(btnRt, false);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = OSIconFactory.GetPowerIcon(UITheme.WindowOrange);
            iconImg.raycastTarget = false;
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(24f, 0f);
            iconRt.sizeDelta = new Vector2(30f, 30f);

            var label = UITheme.CreateText(btnRt, "PowerLbl", "POWER ON", 20, UITheme.TextPrimary,
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            label.raycastTarget = false;
            var lRt = label.rectTransform;
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(1f, 1f);
            lRt.offsetMin = new Vector2(68f, 16f);
            lRt.offsetMax = new Vector2(-16f, -8f);

            var sub = UITheme.CreateText(btnRt, "PowerSub", "L.A.R.P. WS-04", 11, UITheme.TextMuted,
                TextAlignmentOptions.BottomLeft, FontStyles.Normal, monospace: true);
            sub.raycastTarget = false;
            var sRt = sub.rectTransform;
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 0f);
            sRt.pivot = new Vector2(0.5f, 0f);
            sRt.offsetMin = new Vector2(68f, 10f);
            sRt.offsetMax = new Vector2(-16f, 26f);
        }

        private void BuildBootConsoleOverlay(Transform parent)
        {
            var overlayRt = UITheme.CreatePanel(parent, "BootConsoleOverlay", new Color(0.035f, 0.04f, 0.045f, 1f));
            _bootConsoleOverlay = overlayRt.gameObject;
            StretchFull(overlayRt);

            var skipBtn = overlayRt.gameObject.AddComponent<Button>();
            skipBtn.transition = Selectable.Transition.None;
            skipBtn.onClick.AddListener(() =>
            {
                if (_currentState == PowerState.Booting)
                {
                    StopSequence();
                    SetState(PowerState.Login);
                }
            });

            _bootConsoleText = UITheme.CreateText(overlayRt, "BootLogText", "", 16,
                new Color(0.84f, 0.87f, 0.90f, 1f), TextAlignmentOptions.TopLeft, FontStyles.Normal, monospace: true);
            _bootConsoleText.raycastTarget = false;
            _bootConsoleText.lineSpacing = 8f;
            var textRt = _bootConsoleText.rectTransform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(44f, 52f);
            textRt.offsetMax = new Vector2(-44f, -38f);

            var hint = UITheme.CreateText(overlayRt, "SkipHint", "[SPACE / CLICK] SKIP POST", 12,
                new Color(0.42f, 0.47f, 0.53f, 1f), TextAlignmentOptions.BottomRight, FontStyles.Normal, monospace: true);
            hint.raycastTarget = false;
            var hRt = hint.rectTransform;
            hRt.anchorMin = new Vector2(0f, 0f);
            hRt.anchorMax = new Vector2(1f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.offsetMin = new Vector2(44f, 16f);
            hRt.offsetMax = new Vector2(-44f, 36f);
        }

        private void BuildLoginOverlay(Transform parent)
        {
            var overlayRt = UITheme.CreatePanel(parent, "LinuxLoginOverlay", new Color(0.16f, 0.20f, 0.24f, 1f));
            _customLoginOverlay = overlayRt.gameObject;
            StretchFull(overlayRt);

            var tbRt = UITheme.CreatePanel(overlayRt, "LoginTopBar", UITheme.TaskbarBg);
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.sizeDelta = new Vector2(0f, 34f);

            var hostLbl = UITheme.CreateText(tbRt, "HostLbl", "L.A.R.P. OS 2.4 LTS  (tty7)", 13,
                UITheme.TextMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, monospace: true);
            var hlRt = hostLbl.rectTransform;
            hlRt.anchorMin = new Vector2(0f, 0f);
            hlRt.anchorMax = new Vector2(0.5f, 1f);
            hlRt.offsetMin = new Vector2(16f, 0f);
            hlRt.offsetMax = Vector2.zero;

            _loginClockText = UITheme.CreateText(tbRt, "ClockLbl", "18:00  |  DAY 1", 13,
                UITheme.TextPrimary, TextAlignmentOptions.MidlineRight, FontStyles.Normal, monospace: true);
            var clRt = _loginClockText.rectTransform;
            clRt.anchorMin = new Vector2(0.5f, 0f);
            clRt.anchorMax = new Vector2(1f, 1f);
            clRt.offsetMin = Vector2.zero;
            clRt.offsetMax = new Vector2(-16f, 0f);

            var cardRt = UITheme.CreatePanel(overlayRt, "LoginCard", new Color(0.11f, 0.13f, 0.16f, 1f));
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(440f, 290f);

            var cardOutline = cardRt.gameObject.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.04f, 0.05f, 0.06f, 1f);
            cardOutline.effectDistance = new Vector2(2f, -2f);

            var abRt = UITheme.CreatePanel(cardRt, "CardAccent", UITheme.WindowOrange);
            abRt.anchorMin = new Vector2(0f, 1f);
            abRt.anchorMax = new Vector2(1f, 1f);
            abRt.pivot = new Vector2(0.5f, 1f);
            abRt.sizeDelta = new Vector2(0f, 4f);

            var title = UITheme.CreateText(cardRt, "LoginTitle", "WORKSTATION AUTH", 20, UITheme.TextPrimary,
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            var tRt = title.rectTransform;
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -22f);
            tRt.sizeDelta = new Vector2(-48f, 28f);

            var sub = UITheme.CreateText(cardRt, "LoginSub", "LOCAL ACCESS & ROOT PROTOCOL CORP.", 11,
                UITheme.WindowOrange, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, monospace: true);
            var sRt = sub.rectTransform;
            sRt.anchorMin = new Vector2(0f, 1f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.pivot = new Vector2(0.5f, 1f);
            sRt.anchoredPosition = new Vector2(0f, -48f);
            sRt.sizeDelta = new Vector2(-48f, 18f);

            CreateLoginField(cardRt, "ACCOUNT", "nullptr@larp-ws04", -82f);
            CreateLoginField(cardRt, "AUTH KEY", "****************", -144f);

            _loginButtonsRow = new GameObject("ButtonsRow", typeof(RectTransform));
            _loginButtonsRow.transform.SetParent(cardRt, false);
            var brRt = _loginButtonsRow.GetComponent<RectTransform>();
            brRt.anchorMin = new Vector2(0f, 0f);
            brRt.anchorMax = new Vector2(1f, 0f);
            brRt.pivot = new Vector2(0.5f, 0f);
            brRt.anchoredPosition = new Vector2(0f, 24f);
            brRt.sizeDelta = new Vector2(-48f, 40f);

            var hlg = _loginButtonsRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var signInBtn = UITheme.CreateButton(_loginButtonsRow.transform, "SignInBtn", "SIGN IN", UITheme.WindowOrange, Color.white, 15, StartLoginSequence);
            var signInLe = signInBtn.gameObject.AddComponent<LayoutElement>();
            signInLe.flexibleWidth = 2.2f;

            var shutBtn = UITheme.CreateButton(_loginButtonsRow.transform, "ShutdownBtn", "POWER OFF", new Color(0.20f, 0.23f, 0.27f, 1f), UITheme.TextMuted, 13, TurnOff);
            var shutLe = shutBtn.gameObject.AddComponent<LayoutElement>();
            shutLe.flexibleWidth = 1f;

            _loginProgressBlock = new GameObject("ProgressBlock", typeof(RectTransform));
            _loginProgressBlock.transform.SetParent(cardRt, false);
            var pbRt = _loginProgressBlock.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0f, 0f);
            pbRt.anchorMax = new Vector2(1f, 0f);
            pbRt.pivot = new Vector2(0.5f, 0f);
            pbRt.anchoredPosition = new Vector2(0f, 24f);
            pbRt.sizeDelta = new Vector2(-48f, 40f);

            _loginProgressLabel = UITheme.CreateText(_loginProgressBlock.transform, "ProgressLbl", "AUTHENTICATING...", 12,
                UITheme.TerminalGreen, TextAlignmentOptions.TopLeft, FontStyles.Normal, monospace: true);
            var plRt = _loginProgressLabel.rectTransform;
            plRt.anchorMin = new Vector2(0f, 0.5f);
            plRt.anchorMax = new Vector2(1f, 1f);
            plRt.offsetMin = Vector2.zero;
            plRt.offsetMax = Vector2.zero;

            var trRt = UITheme.CreatePanel(_loginProgressBlock.transform, "ProgressTrack", new Color(0.05f, 0.06f, 0.07f, 1f));
            trRt.anchorMin = new Vector2(0f, 0f);
            trRt.anchorMax = new Vector2(1f, 0f);
            trRt.pivot = new Vector2(0.5f, 0f);
            trRt.anchoredPosition = new Vector2(0f, 4f);
            trRt.sizeDelta = new Vector2(0f, 10f);

            var fRt = UITheme.CreatePanel(trRt, "ProgressFill", UITheme.WindowOrange);
            _loginProgressFill = fRt.GetComponent<Image>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(0f, 1f);
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;

            _loginProgressBlock.SetActive(false);
        }

        private static void CreateLoginField(Transform parent, string label, string value, float yTop)
        {
            var lbl = UITheme.CreateText(parent, label + "_Lbl", label, 11, UITheme.TextMuted,
                TextAlignmentOptions.MidlineLeft, FontStyles.Normal, monospace: true);
            var lRt = lbl.rectTransform;
            lRt.anchorMin = new Vector2(0f, 1f);
            lRt.anchorMax = new Vector2(1f, 1f);
            lRt.pivot = new Vector2(0.5f, 1f);
            lRt.anchoredPosition = new Vector2(0f, yTop);
            lRt.sizeDelta = new Vector2(-48f, 16f);

            var bRt = UITheme.CreatePanel(parent, label + "_Box", new Color(0.05f, 0.06f, 0.075f, 1f));
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(0.5f, 1f);
            bRt.anchoredPosition = new Vector2(0f, yTop - 18f);
            bRt.sizeDelta = new Vector2(-48f, 34f);

            var outline = bRt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.22f, 0.25f, 0.30f, 1f);
            outline.effectDistance = new Vector2(1f, -1f);

            var valTxt = UITheme.CreateText(bRt, label + "_Val", value, 14, UITheme.TextPrimary,
                TextAlignmentOptions.MidlineLeft, FontStyles.Normal, monospace: true);
            var vRt = valTxt.rectTransform;
            vRt.anchorMin = Vector2.zero;
            vRt.anchorMax = Vector2.one;
            vRt.offsetMin = new Vector2(12f, 0f);
            vRt.offsetMax = new Vector2(-12f, 0f);
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public void RefreshPowerButtonVisibility(bool isAtComputer)
        {
            EnsureCustomBootUi();
            if (_powerButtonObject != null)
                _powerButtonObject.SetActive(false);

            if (_customPowerOverlay != null)
            {
                bool shouldShow = (_currentState == PowerState.Off) && isAtComputer;
                _customPowerOverlay.SetActive(shouldShow);
            }
        }

        public void TurnOn()
        {
            if (_currentState != PowerState.Off)
                return;

            AudioFeedbackManager.Instance?.PlayClick();
            SetState(PowerState.Booting);
            StopSequence();
            _sequenceCoroutine = StartCoroutine(RunBootConsoleRoutine());
        }

        public void StartLoginSequence()
        {
            if (_currentState != PowerState.Login)
                return;

            AudioFeedbackManager.Instance?.PlayClick();
            SetState(PowerState.LoggingIn);
            StopSequence();
            _sequenceCoroutine = StartCoroutine(RunLoginProgressRoutine());
        }

        public void TurnOff()
        {
            StopSequence();
            SetState(PowerState.Off);
        }

        private void StopSequence()
        {
            if (_sequenceCoroutine != null)
            {
                StopCoroutine(_sequenceCoroutine);
                _sequenceCoroutine = null;
            }
        }

        private IEnumerator RunBootConsoleRoutine()
        {
            var sb = new StringBuilder();
            if (_bootConsoleText != null)
                _bootConsoleText.text = "";

            for (int i = 0; i < BootLines.Length; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(BootLines[i]);

                if (_bootConsoleText != null)
                    _bootConsoleText.text = sb.ToString();

                float delay = i < 3 ? 0.12f : 0.10f;
                yield return new WaitForSecondsRealtime(delay);
            }

            yield return new WaitForSecondsRealtime(0.25f);
            _sequenceCoroutine = null;
            SetState(PowerState.Login);
        }

        private IEnumerator RunLoginProgressRoutine()
        {
            const float duration = 0.55f;
            float elapsed = 0f;
            RectTransform fillRt = _loginProgressFill != null ? _loginProgressFill.rectTransform : null;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / duration);

                if (fillRt != null)
                    fillRt.anchorMax = new Vector2(p, 1f);

                if (_loginProgressLabel != null)
                {
                    if (p < 0.45f)
                        _loginProgressLabel.text = "VERIFYING TOKEN...";
                    else if (p < 0.85f)
                        _loginProgressLabel.text = "MOUNTING /home/nullptr...";
                    else
                        _loginProgressLabel.text = "STARTING DESKTOP SESSION...";
                }

                yield return null;
            }

            _sequenceCoroutine = null;
            SetState(PowerState.Desktop);
        }

        private void SetState(PowerState newState)
        {
            _currentState = newState;
            EnsureDesktopCreated();
            EnsureCustomBootUi();
            HideLegacyMedia();

            bool atPC = PlayerStateController.Instance != null && PlayerStateController.Instance.IsAtComputer;

            switch (_currentState)
            {
                case PowerState.Off:
                    if (_screenDisplay != null) _screenDisplay.color = _offColor;
                    if (_customPowerOverlay != null) _customPowerOverlay.SetActive(atPC);
                    if (_bootConsoleOverlay != null) _bootConsoleOverlay.SetActive(false);
                    if (_customLoginOverlay != null) _customLoginOverlay.SetActive(false);
                    if (_desktopContent != null) _desktopContent.SetActive(false);
                    break;

                case PowerState.Booting:
                    if (_screenDisplay != null) _screenDisplay.color = _offColor;
                    if (_customPowerOverlay != null) _customPowerOverlay.SetActive(false);
                    if (_bootConsoleOverlay != null) _bootConsoleOverlay.SetActive(true);
                    if (_customLoginOverlay != null) _customLoginOverlay.SetActive(false);
                    if (_desktopContent != null) _desktopContent.SetActive(false);
                    break;

                case PowerState.Login:
                    if (_customPowerOverlay != null) _customPowerOverlay.SetActive(false);
                    if (_bootConsoleOverlay != null) _bootConsoleOverlay.SetActive(false);
                    if (_customLoginOverlay != null) _customLoginOverlay.SetActive(true);
                    if (_loginButtonsRow != null) _loginButtonsRow.SetActive(true);
                    if (_loginProgressBlock != null) _loginProgressBlock.SetActive(false);
                    if (_desktopContent != null) _desktopContent.SetActive(false);
                    break;

                case PowerState.LoggingIn:
                    if (_customPowerOverlay != null) _customPowerOverlay.SetActive(false);
                    if (_bootConsoleOverlay != null) _bootConsoleOverlay.SetActive(false);
                    if (_customLoginOverlay != null) _customLoginOverlay.SetActive(true);
                    if (_loginButtonsRow != null) _loginButtonsRow.SetActive(false);
                    if (_loginProgressBlock != null) _loginProgressBlock.SetActive(true);
                    if (_desktopContent != null) _desktopContent.SetActive(false);
                    break;

                case PowerState.Desktop:
                    if (_screenDisplay != null) _screenDisplay.color = _desktopColor;
                    if (_customPowerOverlay != null) _customPowerOverlay.SetActive(false);
                    if (_bootConsoleOverlay != null) _bootConsoleOverlay.SetActive(false);
                    if (_customLoginOverlay != null) _customLoginOverlay.SetActive(false);
                    if (_desktopContent != null)
                    {
                        _desktopContent.SetActive(true);
                        _desktopOS?.OnDesktopShown();
                    }
                    AudioFeedbackManager.Instance?.PlayNotification();
                    break;
            }

            PlayerState.Instance?.SetComputerPowerState(_currentState);
            OnPowerStateChanged?.Invoke(_currentState);
        }
    }
}
