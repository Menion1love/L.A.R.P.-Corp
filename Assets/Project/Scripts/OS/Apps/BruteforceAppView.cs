using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Project.LarpCore;

namespace Project.LinuxOS
{
    public class BruteforceAppView : MonoBehaviour
    {
        private static readonly string[] SafeSignatures =
        {
            "TCP:443 // OPEN",
            "SSH:22 // PASS",
            "TLS:8443 // AUTH",
            "DNS:53 // ALLOW",
            "API:8080 // ROOT",
            "VPN:1194 // TUN"
        };

        private static readonly string[] TrapSignatures =
        {
            "TCP:445 // ICE",
            "SSH:2222 // TRAP",
            "TLS:8444 // LOCK",
            "UDP:5353 // DENY",
            "API:8081 // HONEY",
            "FW:9001 // TRACE",
            "SMB:139 // GUARD",
            "RDP:3389 // BLOCK"
        };

        private LarpDesktopOS _desktop;
        private RectTransform _serverSelectRow;
        private TextMeshProUGUI _serverInfoText;
        private TMP_InputField _keyInput;
        private Button _pasteKeyBtn;
        private Button _startBruteBtn;
        private Button _abortBtn;
        private TextMeshProUGUI _statusBanner;

        private Image _downloadFill;
        private TextMeshProUGUI _downloadLabel;
        private TextMeshProUGUI _timerText;
        private TextMeshProUGUI _targetSigText;
        private RectTransform _gridContainer;

        private string _selectedServerId = "srv_eye_01";
        private bool _isBreaching;
        private int _totalSteps = 4;
        private int _currentStep;
        private float _timeRemaining;
        private float _maxTime;
        private int _lastTickSecond = -1;
        private string _currentTargetSig;

        private class NodeCell
        {
            public int Col;
            public string Signature;
            public bool IsSafe;
            public Button Btn;
            public Image Bg;
            public TextMeshProUGUI Label;
            public bool Solved;
            public bool Failed;
        }

        private readonly List<NodeCell> _cells = new List<NodeCell>();

        public void Initialize(LarpDesktopOS desktop, RectTransform root)
        {
            var bg = root.GetComponent<Image>();
            if (bg != null) bg.color = UITheme.TerminalBg;

            _desktop = desktop;

            var v = root.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 10;
            v.padding = new RectOffset(14, 14, 12, 12);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            var title = UITheme.CreateText(root, "Title", "skyBREAK // BRUTEFORCE & FIREWALL BYPASS", 16, UITheme.TerminalGreen, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
            UITheme.AddLayout(title, prefHeight: 24);

            _serverSelectRow = UITheme.CreatePanel(root, "SrvRow", new Color(0, 0, 0, 0));
            UITheme.AddLayout(_serverSelectRow, prefHeight: 36);
            var sh = _serverSelectRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            sh.spacing = 8;
            sh.childControlWidth = true;
            sh.childControlHeight = true;
            sh.childForceExpandWidth = true;
            sh.childForceExpandHeight = true;

            var controlPanel = UITheme.CreatePanel(root, "ControlPanel", UITheme.HackerPanelBg);
            UITheme.AddLayout(controlPanel, prefHeight: 88);
            UITheme.AddBorder(controlPanel, UITheme.HackerBorder, 1f);
            var cv = controlPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            cv.spacing = 6;
            cv.padding = new RectOffset(12, 12, 8, 8);
            cv.childControlWidth = true;
            cv.childControlHeight = true;
            cv.childForceExpandWidth = true;
            cv.childForceExpandHeight = false;

            _serverInfoText = UITheme.CreateText(controlPanel, "SrvInfo", "", 13, UITheme.TextMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, monospace: true);
            UITheme.AddLayout(_serverInfoText, prefHeight: 22);

            var keyRow = UITheme.CreatePanel(controlPanel, "KeyRow", new Color(0, 0, 0, 0));
            UITheme.AddLayout(keyRow, prefHeight: 40);
            var kh = keyRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            kh.spacing = 8;
            kh.childControlWidth = true;
            kh.childControlHeight = true;
            kh.childForceExpandHeight = true;
            kh.childForceExpandWidth = false;

            _keyInput = UITheme.CreateInputField(keyRow, "KeyInput", "LARP-XXXX-ROOT", 15, lightStyle: false, monospace: true);
            UITheme.AddBorder(_keyInput, UITheme.HackerBorder, 1f);
            UITheme.AddLayout(_keyInput, flexWidth: 1);

            _pasteKeyBtn = UITheme.CreateButton(keyRow, "PasteBtn", "PASTE KEY", UITheme.HackerSteelBtn, Color.white, 13, PasteAssembledKey, monospace: true);
            UITheme.AddLayout(_pasteKeyBtn, prefWidth: 120);

            _startBruteBtn = UITheme.CreateButton(keyRow, "StartBtn", "EXECUTE BREACH", UITheme.WindowOrange, Color.white, 14, StartBreachAttempt, monospace: true);
            UITheme.AddLayout(_startBruteBtn, prefWidth: 175);

            _abortBtn = UITheme.CreateButton(keyRow, "AbortBtn", "ABORT", UITheme.AccentRed, Color.white, 13, EmergencyAbort, monospace: true);
            UITheme.AddLayout(_abortBtn, prefWidth: 100);

            var telemetryRow = UITheme.CreatePanel(root, "TelemetryRow", UITheme.HackerPanelBg);
            UITheme.AddLayout(telemetryRow, prefHeight: 44);
            UITheme.AddBorder(telemetryRow, UITheme.HackerBorder, 1f);
            var th = telemetryRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            th.spacing = 12;
            th.padding = new RectOffset(10, 10, 6, 6);
            th.childControlWidth = true;
            th.childControlHeight = true;
            th.childForceExpandHeight = true;
            th.childForceExpandWidth = false;

            var (barRoot, barFill, barLabel) = UITheme.CreateProgressBar(telemetryRow, "DownloadBar", UITheme.HackerFieldBg, UITheme.TerminalGreen, "DUMP: 0%", 14);
            UITheme.AddLayout(barRoot, flexWidth: 1);
            _downloadFill = barFill;
            _downloadLabel = barLabel;

            _timerText = UITheme.CreateText(telemetryRow, "Timer", "TTL --:--", 18, UITheme.AccentAmber, TextAlignmentOptions.Center, FontStyles.Bold, monospace: true);
            UITheme.AddLayout(_timerText, prefWidth: 165);

            var gamePanel = UITheme.CreatePanel(root, "BypassPanel", new Color(0.04f, 0.045f, 0.05f, 1f));
            UITheme.AddLayout(gamePanel, flexHeight: 1);
            UITheme.AddBorder(gamePanel, UITheme.HackerBorder, 1f);
            var gv = gamePanel.gameObject.AddComponent<VerticalLayoutGroup>();
            gv.spacing = 8;
            gv.padding = new RectOffset(14, 14, 10, 10);
            gv.childControlWidth = true;
            gv.childControlHeight = true;
            gv.childForceExpandWidth = true;
            gv.childForceExpandHeight = false;

            _statusBanner = UITheme.CreateText(gamePanel, "Banner", "> Ready. Paste assembled access key and execute breach.", 14, UITheme.TerminalGreen, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, monospace: true);
            UITheme.AddLayout(_statusBanner, prefHeight: 26);

            _targetSigText = UITheme.CreateText(gamePanel, "TargetSig", "", 16, UITheme.WindowOrange, TextAlignmentOptions.Center, FontStyles.Bold, monospace: true);
            UITheme.AddLayout(_targetSigText, prefHeight: 28);

            _gridContainer = UITheme.CreatePanel(gamePanel, "NodeGrid", new Color(0.03f, 0.035f, 0.04f, 1f));
            UITheme.AddLayout(_gridContainer, flexHeight: 1);
            var gh = _gridContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            gh.spacing = 12;
            gh.padding = new RectOffset(14, 14, 14, 14);
            gh.childControlWidth = true;
            gh.childControlHeight = true;
            gh.childForceExpandWidth = true;
            gh.childForceExpandHeight = true;

            Refresh();
        }

        public void SelectServer(string serverId)
        {
            if (_isBreaching) return;
            _selectedServerId = serverId;
            if (GameManager.Instance != null && GameManager.Instance.IsServerKeyComplete(serverId))
            {
                _keyInput.text = GameManager.Instance.GetAssembledKey(serverId);
            }
            Refresh();
        }

        private void Update()
        {
            if (!_isBreaching) return;

            var gm = GameManager.Instance;
            if (gm == null || gm.IsGameOver)
            {
                _isBreaching = false;
                Refresh();
                return;
            }

            _timeRemaining -= Time.deltaTime;
            int sec = Mathf.CeilToInt(Mathf.Max(0f, _timeRemaining));

            if (_timerText != null)
            {
                _timerText.text = $"TTL 00:{sec:00}";
                _timerText.color = sec <= 6 ? UITheme.AccentRed : (sec <= 12 ? UITheme.AccentAmber : UITheme.TerminalGreen);
            }

            if (sec <= 5 && sec > 0 && sec != _lastTickSecond)
            {
                _lastTickSecond = sec;
                AudioFeedbackManager.Instance?.PlayTimerTick();
            }

            if (_timeRemaining <= 0f)
            {
                _isBreaching = false;
                gm.AddTrace(22, "Истёк таймер обхода файрвола");
                _statusBanner.text = "<color=#D14343>> TIMEOUT! Firewall dropped socket (+22% Trace).</color>";
                _targetSigText.text = "";
                UITheme.SetBarFill(_downloadFill, 0f);
                _downloadLabel.text = "DUMP ABORTED (TIMEOUT)";
                Refresh();
            }
        }

        private void PasteAssembledKey()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (!gm.IsServerKeyComplete(_selectedServerId))
            {
                AudioFeedbackManager.Instance?.PlayErrorBuzzer();
                gm.PostToast("Ключ ещё не собран полностью! Сначала найдите и декодируйте все 3 фрагмента.");
                return;
            }

            _keyInput.text = gm.GetAssembledKey(_selectedServerId);
            gm.PostToast($"Ключ {_keyInput.text} вставлен в Bruteforce.");
        }

        private void StartBreachAttempt()
        {
            var gm = GameManager.Instance;
            if (gm == null || _isBreaching) return;

            if (PlayerState.Instance != null && !PlayerState.Instance.IsWifiConnected)
            {
                AudioFeedbackManager.Instance?.PlayErrorBuzzer();
                _statusBanner.text = "<color=#D14343>> ERROR: wlan0 offline. Подключитесь к Wi-Fi в таскбаре.</color>";
                return;
            }

            if (Day1StoryController.Instance != null && !Day1StoryController.Instance.CanStartBruteforceNow(out string tutBlock))
            {
                AudioFeedbackManager.Instance?.PlayErrorBuzzer();
                _statusBanner.text = $"<color=#D9682A>> {tutBlock}</color>";
                gm.PostToast(tutBlock);
                if (Day1StoryController.Instance.Stage == Day1Stage.TutorialTraceProxy)
                    _desktop?.OpenProxyWindow();
                return;
            }

            var srv = gm.Servers.FirstOrDefault(s => s.Id == _selectedServerId);
            if (!gm.CanStartHack(srv, out string blockReason))
            {
                AudioFeedbackManager.Instance?.PlayErrorBuzzer();
                _statusBanner.text = $"<color=#D14343>> {blockReason}</color>";
                gm.PostToast(blockReason);
                return;
            }

            string entered = (_keyInput.text ?? string.Empty).Trim();
            if (!string.Equals(entered, srv.RequiredKey, StringComparison.OrdinalIgnoreCase))
            {
                AudioFeedbackManager.Instance?.PlayErrorBuzzer();
                _statusBanner.text = "<color=#D14343>> AUTH REJECTED: неверный ключ. Проверьте Decoder.</color>";
                gm.PostToast("Неверный ключ доступа для выбранного сервера.");
                return;
            }

            _isBreaching = true;
            _totalSteps = Mathf.Clamp(3 + srv.Difficulty, 4, 5);
            _currentStep = 0;
            float tracePenaltySec = gm.Trace * 0.08f;
            _maxTime = Mathf.Clamp(32f - (srv.Difficulty - 1) * 4f - tracePenaltySec, 14f, 32f);
            _timeRemaining = _maxTime;
            _lastTickSecond = -1;

            UITheme.SetBarFill(_downloadFill, 0f);
            _downloadLabel.text = $"DUMP {srv.IpAddress}: 0% (0/{_totalSteps})";
            _statusBanner.text = "<color=#E69F38>> FIREWALL ACTIVE: route packet from START to ACCESS via open port.</color>";

            BuildMinigameGrid();
            UpdateActiveStepPrompt();
            RefreshControlsState();
        }

        private void EmergencyAbort()
        {
            if (!_isBreaching) return;
            _isBreaching = false;
            UITheme.ClearChildren(_gridContainer);
            _cells.Clear();
            UITheme.SetBarFill(_downloadFill, 0f);
            _downloadLabel.text = "SESSION DROPPED";
            _timerText.text = "TTL --:--";
            _targetSigText.text = "";
            _statusBanner.text = "<color=#D9682A>> ABORTED: socket closed cleanly. No Trace increase.</color>";
            GameManager.Instance?.PostToast("Аварийный сброс сессии выполнен. Тревога не выросла.");
            Refresh();
        }

        private void BuildMinigameGrid()
        {
            UITheme.ClearChildren(_gridContainer);
            _cells.Clear();

            var startCol = UITheme.CreatePanel(_gridContainer, "StartCol", new Color(0.08f, 0.16f, 0.10f, 1f));
            UITheme.AddBorder(startCol, UITheme.TerminalGreen, 1f);
            UITheme.AddLayout(startCol, prefWidth: 88);
            var startTxt = UITheme.CreateText(startCol, "Txt", "START\n>>", 16, UITheme.TerminalGreen, TextAlignmentOptions.Center, FontStyles.Bold, monospace: true);
            UITheme.StretchFill(startTxt.rectTransform);

            var rng = new System.Random();
            for (int col = 0; col < _totalSteps; col++)
            {
                var colPanel = UITheme.CreatePanel(_gridContainer, "Col_" + col, new Color(0.08f, 0.10f, 0.12f, 1f));
                UITheme.AddLayout(colPanel, flexWidth: 1);
                var colV = colPanel.gameObject.AddComponent<VerticalLayoutGroup>();
                colV.spacing = 10;
                colV.padding = new RectOffset(8, 8, 8, 8);
                colV.childControlWidth = true;
                colV.childControlHeight = true;
                colV.childForceExpandWidth = true;
                colV.childForceExpandHeight = true;

                var colHdr = UITheme.CreateText(colPanel, "Hdr", $"HOP 0{col + 1}", 12, UITheme.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold, monospace: true);
                UITheme.AddLayout(colHdr, prefHeight: 20);

                int safeRow = rng.Next(0, 3);
                string safeSig = SafeSignatures[rng.Next(0, SafeSignatures.Length)];
                var usedTraps = new HashSet<string>();

                for (int row = 0; row < 3; row++)
                {
                    bool isSafe = row == safeRow;
                    string sig;
                    if (isSafe)
                    {
                        sig = safeSig;
                    }
                    else
                    {
                        do { sig = TrapSignatures[rng.Next(0, TrapSignatures.Length)]; }
                        while (!usedTraps.Add(sig));
                    }

                    var nodeBtn = UITheme.CreateButton(colPanel, $"Node_{col}_{row}", sig, UITheme.HackerPanelBg, UITheme.TextPrimary, 13, null, monospace: true);
                    var cell = new NodeCell
                    {
                        Col = col,
                        Signature = sig,
                        IsSafe = isSafe,
                        Btn = nodeBtn,
                        Bg = nodeBtn.GetComponent<Image>(),
                        Label = nodeBtn.GetComponentInChildren<TextMeshProUGUI>()
                    };
                    _cells.Add(cell);

                    NodeCell captured = cell;
                    nodeBtn.onClick.AddListener(() => OnNodeClicked(captured));
                }
            }

            var endCol = UITheme.CreatePanel(_gridContainer, "AccessCol", new Color(0.16f, 0.10f, 0.06f, 1f));
            UITheme.AddBorder(endCol, UITheme.WindowOrange, 1f);
            UITheme.AddLayout(endCol, prefWidth: 92);
            var endTxt = UITheme.CreateText(endCol, "Txt", ">>\nROOT", 16, UITheme.WindowOrange, TextAlignmentOptions.Center, FontStyles.Bold, monospace: true);
            UITheme.StretchFill(endTxt.rectTransform);

            UpdateColumnVisuals();
        }

        private void UpdateActiveStepPrompt()
        {
            var safeCell = _cells.FirstOrDefault(c => c.Col == _currentStep && c.IsSafe);
            _currentTargetSig = safeCell != null ? safeCell.Signature : "";
            _targetSigText.text = $"HOP {_currentStep + 1}/{_totalSteps}  ->  SELECT PORT:  <color=#3DB861>[ {_currentTargetSig} ]</color>";
        }

        private void UpdateColumnVisuals()
        {
            foreach (var cell in _cells)
            {
                if (cell.Solved)
                {
                    cell.Bg.color = new Color(0.11f, 0.36f, 0.18f, 1f);
                    cell.Label.color = UITheme.TextPrimary;
                    cell.Btn.interactable = false;
                }
                else if (cell.Failed)
                {
                    cell.Bg.color = new Color(0.45f, 0.12f, 0.14f, 1f);
                    cell.Label.color = UITheme.TextPrimary;
                    cell.Btn.interactable = false;
                }
                else if (cell.Col == _currentStep)
                {
                    cell.Bg.color = UITheme.HackerSteelBtn;
                    cell.Label.color = Color.white;
                    cell.Btn.interactable = true;
                }
                else
                {
                    cell.Bg.color = new Color(0.09f, 0.11f, 0.13f, 0.9f);
                    cell.Label.color = UITheme.TextMuted;
                    cell.Btn.interactable = false;
                }
            }
        }

        private void OnNodeClicked(NodeCell cell)
        {
            if (!_isBreaching || cell.Col != _currentStep)
                return;

            var gm = GameManager.Instance;
            if (gm == null) return;

            if (cell.IsSafe)
            {
                cell.Solved = true;
                _currentStep++;
                AudioFeedbackManager.Instance?.PlayClueFound();

                float progress = (float)_currentStep / _totalSteps;
                UITheme.SetBarFill(_downloadFill, progress);
                _downloadLabel.text = $"DUMP: {Mathf.RoundToInt(progress * 100f)}% ({_currentStep}/{_totalSteps})";

                if (_currentStep >= _totalSteps)
                {
                    _isBreaching = false;
                    UpdateColumnVisuals();
                    _targetSigText.text = "<color=#3DB861>[OK] ACCESS GRANTED // RAW ARCHIVE SENT TO DATA CENTER</color>";
                    _statusBanner.text = "<color=#3DB861>> Breach complete. Open Data Center to parse archive.</color>";
                    _timerText.text = "DONE";
                    _timerText.color = UITheme.TerminalGreen;

                    gm.CompleteHackAndStartParsing(_selectedServerId);
                    RefreshControlsState();
                    return;
                }

                UpdateActiveStepPrompt();
                UpdateColumnVisuals();
            }
            else
            {
                cell.Failed = true;
                _timeRemaining = Mathf.Max(0.5f, _timeRemaining - 2f);
                gm.AddTrace(18, $"Ошибка узла ({cell.Signature})");
                _statusBanner.text = $"<color=#D14343>> ICE TRAP {cell.Signature}! Trace +18%, TTL -2s! Target: {_currentTargetSig}</color>";
                UpdateColumnVisuals();
            }
        }

        public void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null || _serverSelectRow == null) return;

            var visible = gm.Servers.Where(s => s.UnlockDay <= gm.Day).ToList();
            if (visible.All(s => s.Id != _selectedServerId))
                _selectedServerId = visible.FirstOrDefault()?.Id;

            UITheme.ClearChildren(_serverSelectRow);
            foreach (var srv in visible)
            {
                bool active = srv.Id == _selectedServerId;
                string tag = srv.IsHacked ? " [DUMPED]" : (gm.IsServerKeyComplete(srv.Id) ? " [KEY OK]" : " [LOCKED]");
                string idCopy = srv.Id;
                var btn = UITheme.CreateButton(
                    _serverSelectRow,
                    "BSrv_" + srv.Id,
                    srv.DisplayName + tag,
                    active ? UITheme.WindowOrange : UITheme.HackerSteelBtn,
                    Color.white,
                    13,
                    () =>
                    {
                        if (!_isBreaching)
                        {
                            _selectedServerId = idCopy;
                            _keyInput.text = gm.IsServerKeyComplete(idCopy) ? gm.GetAssembledKey(idCopy) : string.Empty;
                            Refresh();
                        }
                    },
                    monospace: true);
                btn.interactable = !_isBreaching;
            }

            var currentSrv = visible.FirstOrDefault(s => s.Id == _selectedServerId);
            if (currentSrv != null)
            {
                string keyState = gm.IsServerKeyComplete(currentSrv.Id)
                    ? $"<color=#3DB861>KEY: {gm.GetAssembledKey(currentSrv.Id)}</color>"
                    : "<color=#E69F38>KEY INCOMPLETE</color>";
                _serverInfoText.text = $"HOST {currentSrv.IpAddress}  |  SEC LV.{currentSrv.Difficulty}  |  FATIGUE +{currentSrv.FatigueCost}%  |  {keyState}";

                if (!_isBreaching && currentSrv.IsHacked)
                {
                    UITheme.ClearChildren(_gridContainer);
                    var doneBox = UITheme.CreatePanel(_gridContainer, "DoneBox", UITheme.HackerPanelBg);
                    UITheme.AddBorder(doneBox, UITheme.TerminalGreen, 1f);
                    var dv = doneBox.gameObject.AddComponent<VerticalLayoutGroup>();
                    dv.spacing = 12;
                    dv.padding = new RectOffset(24, 24, 24, 24);
                    dv.childAlignment = TextAnchor.MiddleCenter;
                    dv.childControlWidth = true;
                    dv.childControlHeight = true;
                    dv.childForceExpandWidth = false;

                    var txt = UITheme.CreateText(doneBox, "DoneInfo", $"[OK] {currentSrv.DisplayName} EXFILTRATED\nСырой архив передан в Домашний Дата-Центр.", 17, UITheme.TerminalGreen, TextAlignmentOptions.Center, FontStyles.Bold, monospace: true);
                    UITheme.AddLayout(txt, prefHeight: 58, prefWidth: 520);

                    var goDc = UITheme.CreateButton(doneBox, "GoDC", "OPEN DATA CENTER", UITheme.WindowOrange, Color.white, 15, () => _desktop.SwitchTab(LarpDesktopOS.AppTab.DataCenter), monospace: true);
                    UITheme.AddLayout(goDc, prefHeight: 42, prefWidth: 260);
                }
            }

            RefreshControlsState();
        }

        private void RefreshControlsState()
        {
            var gm = GameManager.Instance;
            var srv = gm?.Servers.FirstOrDefault(s => s.Id == _selectedServerId);
            bool alreadyHacked = srv != null && srv.IsHacked;

            if (_startBruteBtn != null) _startBruteBtn.interactable = !_isBreaching && !alreadyHacked;
            if (_pasteKeyBtn != null) _pasteKeyBtn.interactable = !_isBreaching && !alreadyHacked;
            if (_keyInput != null) _keyInput.interactable = !_isBreaching && !alreadyHacked;
            if (_abortBtn != null) _abortBtn.interactable = _isBreaching;
        }
    }
}
