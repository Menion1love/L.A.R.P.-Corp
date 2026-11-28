using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Project.LarpCore;

namespace Project.LinuxOS
{
    public class DecoderAppView : MonoBehaviour
    {
        private RectTransform _serverTabsRow;
        private RectTransform _slotsRow;
        private TextMeshProUGUI _assembledKeyText;
        private Button _goBruteforceBtn;
        private RectTransform _decoderWorkArea;
        private TextMeshProUGUI _decoderOutputText;

        private string _selectedServerId = "srv_eye_01";
        private string _selectedFragmentId;
        private LarpDesktopOS _desktop;

        public void Initialize(LarpDesktopOS desktop, RectTransform root)
        {
            var bg = root.GetComponent<Image>();
            if (bg != null) bg.color = UITheme.HackerPanelBg;

            _desktop = desktop;

            var v = root.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 10;
            v.padding = new RectOffset(14, 14, 12, 12);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            var title = UITheme.CreateText(root, "Title", "KEY ASSEMBLER // CRYPTO DECODER", 16, UITheme.WindowOrange, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
            UITheme.AddLayout(title, prefHeight: 24);

            _serverTabsRow = UITheme.CreatePanel(root, "ServerTabs", new Color(0, 0, 0, 0));
            UITheme.AddLayout(_serverTabsRow, prefHeight: 38);
            var stH = _serverTabsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            stH.spacing = 8;
            stH.childControlWidth = true;
            stH.childControlHeight = true;
            stH.childForceExpandHeight = true;
            stH.childForceExpandWidth = true;

            _slotsRow = UITheme.CreatePanel(root, "KeySlots", new Color(0, 0, 0, 0));
            UITheme.AddLayout(_slotsRow, prefHeight: 136);
            var slH = _slotsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            slH.spacing = 10;
            slH.childControlWidth = true;
            slH.childControlHeight = true;
            slH.childForceExpandHeight = true;
            slH.childForceExpandWidth = true;

            var resultRow = UITheme.CreatePanel(root, "AssembledRow", UITheme.HackerFieldBg);
            UITheme.AddLayout(resultRow, prefHeight: 54);
            UITheme.AddBorder(resultRow, UITheme.HackerBorder, 1f);
            var rH = resultRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rH.spacing = 12;
            rH.padding = new RectOffset(14, 10, 7, 7);
            rH.childControlWidth = true;
            rH.childControlHeight = true;
            rH.childForceExpandHeight = true;
            rH.childForceExpandWidth = false;

            _assembledKeyText = UITheme.CreateText(resultRow, "AssembledKey", "KEY BUFFER: ????-????-????", 18, UITheme.AccentAmber, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
            UITheme.AddLayout(_assembledKeyText, flexWidth: 1);

            _goBruteforceBtn = UITheme.CreateButton(
                resultRow,
                "GoBruteBtn",
                "SEND TO BRUTEFORCE",
                UITheme.WindowOrange,
                Color.white,
                14,
                () => _desktop.OpenBruteforceForServer(_selectedServerId));
            UITheme.AddLayout(_goBruteforceBtn, prefWidth: 210);

            _decoderWorkArea = UITheme.CreatePanel(root, "DecoderArea", UITheme.HackerFieldBg);
            UITheme.AddLayout(_decoderWorkArea, flexHeight: 1);
            UITheme.AddBorder(_decoderWorkArea, UITheme.HackerBorder, 1f);
            var dv = _decoderWorkArea.gameObject.AddComponent<VerticalLayoutGroup>();
            dv.spacing = 10;
            dv.padding = new RectOffset(16, 16, 14, 14);
            dv.childControlWidth = true;
            dv.childControlHeight = true;
            dv.childForceExpandWidth = true;
            dv.childForceExpandHeight = false;

            Refresh();
        }

        public void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null || _serverTabsRow == null) return;

            var visibleServers = gm.Servers.Where(s => s.UnlockDay <= gm.Day).ToList();
            if (visibleServers.All(s => s.Id != _selectedServerId))
                _selectedServerId = visibleServers.FirstOrDefault()?.Id;

            UITheme.ClearChildren(_serverTabsRow);
            foreach (var srv in visibleServers)
            {
                bool active = srv.Id == _selectedServerId;
                string mark = srv.IsHacked ? " [DONE]" : (gm.IsServerKeyComplete(srv.Id) ? " [READY]" : "");
                string idCopy = srv.Id;
                UITheme.CreateButton(
                    _serverTabsRow,
                    "SrvTab_" + srv.Id,
                    srv.DisplayName + mark,
                    active ? UITheme.WindowOrange : UITheme.HackerSteelBtn,
                    Color.white,
                    14,
                    () =>
                    {
                        _selectedServerId = idCopy;
                        _selectedFragmentId = null;
                        Refresh();
                    },
                    monospace: true);
            }

            var frags = gm.GetFragmentsForServer(_selectedServerId);
            if (string.IsNullOrEmpty(_selectedFragmentId) || frags.All(f => f.Id != _selectedFragmentId))
            {
                _selectedFragmentId = frags.FirstOrDefault(f => f.IsFound && !f.IsDecoded)?.Id ?? frags.FirstOrDefault()?.Id;
            }

            UITheme.ClearChildren(_slotsRow);
            foreach (var frag in frags)
            {
                bool isSel = frag.Id == _selectedFragmentId;
                Color cardBg = UITheme.HackerFieldBg;
                Color border = !frag.IsFound
                    ? new Color(0.22f, 0.25f, 0.29f, 1f)
                    : (frag.IsDecoded ? UITheme.TerminalGreen : (isSel ? UITheme.WindowOrange : UITheme.HackerBorder));

                var slotCard = UITheme.CreatePanel(_slotsRow, "Slot_" + frag.SlotIndex, cardBg);
                UITheme.AddBorder(slotCard, border, isSel ? 1.8f : 1f);

                var btn = slotCard.gameObject.AddComponent<Button>();
                btn.targetGraphic = slotCard.GetComponent<Image>();
                string fId = frag.Id;
                btn.onClick.AddListener(() =>
                {
                    AudioFeedbackManager.Instance?.PlayClick();
                    _selectedFragmentId = fId;
                    Refresh();
                });

                var sv = slotCard.gameObject.AddComponent<VerticalLayoutGroup>();
                sv.spacing = 6;
                sv.padding = new RectOffset(12, 12, 10, 10);
                sv.childControlWidth = true;
                sv.childControlHeight = true;

                string stateTxt = !frag.IsFound
                    ? "<color=#D14343>MISSING</color>"
                    : (frag.IsDecoded ? "<color=#3DB861>DECODED</color>" : "<color=#D9682A>ENCRYPTED</color>");

                var h1 = UITheme.CreateText(slotCard, "H1", $"SLOT #{frag.SlotIndex}  |  {stateTxt}", 13, UITheme.TextPrimary, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
                UITheme.AddLayout(h1, prefHeight: 22);

                string valStr = !frag.IsFound
                    ? "Source:\n" + frag.SourceUrl
                    : (frag.IsDecoded ? $"VALUE:\n<color=#3DB861><b>{frag.DecodedValue}</b></color>" : $"RAW:\n<color=#E69F38><b>{frag.RawValue}</b></color>");

                var h2 = UITheme.CreateText(slotCard, "H2", valStr, 15, frag.IsFound ? UITheme.TextPrimary : UITheme.TextMuted, TextAlignmentOptions.TopLeft, FontStyles.Normal, monospace: true);
                UITheme.AddLayout(h2, flexHeight: 1);
            }

            bool complete = gm.IsServerKeyComplete(_selectedServerId);
            string assembled = gm.GetAssembledKey(_selectedServerId);
            _assembledKeyText.text = $"KEY BUFFER:  {assembled}";
            _assembledKeyText.color = complete ? UITheme.TerminalGreen : UITheme.AccentAmber;
            _goBruteforceBtn.interactable = complete;

            UITheme.ClearChildren(_decoderWorkArea);
            var activeFrag = frags.FirstOrDefault(f => f.Id == _selectedFragmentId);

            var decHeader = UITheme.CreateText(_decoderWorkArea, "DecHdr", "CIPHER WORKBENCH", 13, UITheme.TextMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
            UITheme.AddLayout(decHeader, prefHeight: 20);

            var story = Day1StoryController.Instance;
            if (story != null && story.Stage == Day1Stage.TutorialFatigueEnergyDrink)
            {
                var alert = UITheme.CreatePanel(_decoderWorkArea, "FatigueAlert", new Color(0.24f, 0.11f, 0.06f, 1f));
                UITheme.AddLayout(alert, prefHeight: 54);
                UITheme.AddBorder(alert, UITheme.WindowOrange, 1.5f);
                var ah = alert.gameObject.AddComponent<HorizontalLayoutGroup>();
                ah.spacing = 10;
                ah.padding = new RectOffset(12, 10, 8, 8);
                ah.childControlWidth = true;
                ah.childControlHeight = true;
                ah.childForceExpandHeight = true;
                ah.childForceExpandWidth = false;

                var aTxt = UITheme.CreateText(alert, "ATxt", "УСТАЛОСТЬ 85%! Встаньте от ПК и выпейте энергетик на столе в гостиной.", 14, UITheme.TextPrimary, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                UITheme.AddLayout(aTxt, flexWidth: 1);

                var standBtn = UITheme.CreateButton(alert, "StandBtn", "ВСТАТЬ ОТ ПК (ESC)", UITheme.WindowOrange, Color.white, 13, () => PlayerStateController.Instance?.ExitComputer(), monospace: true);
                UITheme.AddLayout(standBtn, prefWidth: 185);
            }
            else if (story != null && story.Stage == Day1Stage.TutorialTraceProxy)
            {
                var alert = UITheme.CreatePanel(_decoderWorkArea, "TraceAlert", new Color(0.24f, 0.11f, 0.06f, 1f));
                UITheme.AddLayout(alert, prefHeight: 54);
                UITheme.AddBorder(alert, UITheme.WindowOrange, 1.5f);
                var ah = alert.gameObject.AddComponent<HorizontalLayoutGroup>();
                ah.spacing = 10;
                ah.padding = new RectOffset(12, 10, 8, 8);
                ah.childControlWidth = true;
                ah.childControlHeight = true;
                ah.childForceExpandHeight = true;
                ah.childForceExpandWidth = false;

                var aTxt = UITheme.CreateText(alert, "ATxt", "TRACE 45%! Сначала смените IP через RootKit // Proxy.", 14, UITheme.TextPrimary, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                UITheme.AddLayout(aTxt, flexWidth: 1);

                var proxyBtn = UITheme.CreateButton(alert, "ProxyBtn", "OPEN PROXY", UITheme.WindowOrange, Color.white, 13, () => _desktop.OpenProxyWindow(), monospace: true);
                UITheme.AddLayout(proxyBtn, prefWidth: 145);
            }

            if (activeFrag == null || !activeFrag.IsFound)
            {
                var notFound = UITheme.CreateText(
                    _decoderWorkArea,
                    "NF",
                    activeFrag == null
                        ? "Выберите сервер выше."
                        : $"Фрагмент #{activeFrag.SlotIndex} ещё не найден.\nОткройте в Браузере: <b>{activeFrag.SourceUrl}</b>\nПодсказка: {activeFrag.Hint}",
                    15,
                    UITheme.TextMuted,
                    TextAlignmentOptions.TopLeft,
                    FontStyles.Normal,
                    monospace: true);
                UITheme.AddLayout(notFound, prefHeight: 74);

                if (activeFrag != null)
                {
                    string u = activeFrag.SourceUrl;
                    var openPageBtn = UITheme.CreateButton(
                        _decoderWorkArea,
                        "OpenPageBtn",
                        $"OPEN IN BROWSER  ->  {u}",
                        UITheme.HackerSteelBtn,
                        Color.white,
                        14,
                        () => _desktop.OpenBrowserAtUrl(u),
                        monospace: true);
                    UITheme.AddLayout(openPageBtn, prefHeight: 38, prefWidth: 380);
                }
                return;
            }

            if (activeFrag.IsDecoded)
            {
                var doneInfo = UITheme.CreateText(
                    _decoderWorkArea,
                    "DoneInfo",
                    $"<color=#3DB861>[OK] FRAGMENT #{activeFrag.SlotIndex} DECODED</color>\nINPUT:  {activeFrag.RawValue}\nOUTPUT: <b>{activeFrag.DecodedValue}</b>",
                    15,
                    UITheme.TextPrimary,
                    TextAlignmentOptions.TopLeft,
                    FontStyles.Normal,
                    monospace: true);
                UITheme.AddLayout(doneInfo, prefHeight: 62);

                var nextMissing = frags.FirstOrDefault(f => !f.IsFound);
                var nextEncrypted = frags.FirstOrDefault(f => f.IsFound && !f.IsDecoded);
                if (nextEncrypted != null)
                {
                    string nextId = nextEncrypted.Id;
                    var nextBtn = UITheme.CreateButton(_decoderWorkArea, "NextEncBtn", $"NEXT ENCRYPTED: SLOT #{nextEncrypted.SlotIndex}", UITheme.HackerSteelBtn, Color.white, 14, () =>
                    {
                        _selectedFragmentId = nextId;
                        Refresh();
                    }, monospace: true);
                    UITheme.AddLayout(nextBtn, prefHeight: 36, prefWidth: 320);
                }
                else if (nextMissing != null)
                {
                    string u = nextMissing.SourceUrl;
                    var openMissingBtn = UITheme.CreateButton(_decoderWorkArea, "NextMissBtn", $"FIND SLOT #{nextMissing.SlotIndex} -> {u}", UITheme.HackerSteelBtn, Color.white, 14, () => _desktop.OpenBrowserAtUrl(u), monospace: true);
                    UITheme.AddLayout(openMissingBtn, prefHeight: 36, prefWidth: 420);
                }
                return;
            }

            var fragInfo = UITheme.CreateText(
                _decoderWorkArea,
                "FragInfo",
                $"INPUT (SLOT #{activeFrag.SlotIndex}):  <color=#E69F38><b>{activeFrag.RawValue}</b></color>\nHINT: {activeFrag.Hint}",
                15,
                UITheme.TextPrimary,
                TextAlignmentOptions.TopLeft,
                FontStyles.Normal,
                monospace: true);
            UITheme.AddLayout(fragInfo, prefHeight: 50);

            var btnRow = UITheme.CreatePanel(_decoderWorkArea, "AlgoRow", new Color(0, 0, 0, 0));
            UITheme.AddLayout(btnRow, prefHeight: 42);
            var bh = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            bh.spacing = 10;
            bh.childControlWidth = true;
            bh.childControlHeight = true;
            bh.childForceExpandWidth = true;
            bh.childForceExpandHeight = true;

            _decoderOutputText = UITheme.CreateText(_decoderWorkArea, "DecOut", "> Select cipher algorithm above...", 14, UITheme.TextMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, monospace: true);
            UITheme.AddLayout(_decoderOutputText, prefHeight: 30);

            void AddAlgoBtn(KeyEncoding enc, string titleStr)
            {
                string fId = activeFrag.Id;
                UITheme.CreateButton(btnRow, "Algo_" + enc, titleStr, UITheme.HackerSteelBtn, Color.white, 15, () =>
                {
                    bool ok = gm.TryDecodeFragment(fId, enc, out string decodedOut);
                    if (ok)
                    {
                        Refresh();
                    }
                    else if (_decoderOutputText != null)
                    {
                        _decoderOutputText.color = UITheme.AccentRed;
                        _decoderOutputText.text = $"> [{enc}] FAILED -> \"{decodedOut}\" — неверный формат.";
                    }
                }, monospace: true);
            }

            AddAlgoBtn(KeyEncoding.Base64, "DECODE BASE64");
            AddAlgoBtn(KeyEncoding.Hex, "DECODE HEX");
            AddAlgoBtn(KeyEncoding.Rot13, "DECODE ROT13");
        }
    }
}
