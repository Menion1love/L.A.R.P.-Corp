using System;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Project.LarpCore;

namespace Project.LinuxOS
{
    public class BrowserAppView : MonoBehaviour
    {
        private RectTransform _bookmarksContent;
        private TextMeshProUGUI _urlText;
        private TextMeshProUGUI _pageTitleText;
        private TextMeshProUGUI _pageBodyText;
        private Image _contentCardBg;
        private TMP_InputField _searchInput;
        private Button _toggleSourceBtn;
        private TextMeshProUGUI _toggleSourceLabel;
        private RectTransform _interactiveArea;
        private TextMeshProUGUI _searchStatusText;

        private string _currentUrl;
        private bool _viewSourceMode;
        private string _searchQuery = string.Empty;
        private LarpDesktopOS _desktop;

        public void Initialize(LarpDesktopOS desktop, RectTransform root)
        {
            var bg = root.GetComponent<Image>();
            if (bg != null) bg.color = UITheme.LightToolbarBg;

            _desktop = desktop;

            var hlg = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 2;
            hlg.padding = new RectOffset(0, 0, 0, 0);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;
            hlg.childForceExpandWidth = false;

            var leftPanel = UITheme.CreatePanel(root, "BookmarksPanel", UITheme.LightSidebarBg);
            UITheme.AddLayout(leftPanel, prefWidth: 255);
            var lv = leftPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            lv.spacing = 6;
            lv.padding = new RectOffset(10, 10, 10, 10);
            lv.childControlWidth = true;
            lv.childControlHeight = true;
            lv.childForceExpandWidth = true;
            lv.childForceExpandHeight = false;

            var bmTitle = UITheme.CreateText(leftPanel, "Title", "INTRANET BOOKMARKS", 13, UITheme.TextDarkMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
            UITheme.AddLayout(bmTitle, prefHeight: 24);

            var (scroll, content) = UITheme.CreateVerticalScrollView(leftPanel, "PagesScroll", UITheme.LightWindowBg, 6, 6);
            UITheme.AddLayout(scroll, flexHeight: 1);
            UITheme.AddBorder(scroll, UITheme.LightDivider, 1f);
            UITheme.AttachOrangeScrollbar(scroll, 10f);
            _bookmarksContent = content;

            var rightPanel = UITheme.CreatePanel(root, "BrowserMain", UITheme.LightWindowBg);
            UITheme.AddLayout(rightPanel, flexWidth: 1);
            var rv = rightPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            rv.spacing = 6;
            rv.padding = new RectOffset(10, 10, 8, 8);
            rv.childControlWidth = true;
            rv.childControlHeight = true;
            rv.childForceExpandWidth = true;
            rv.childForceExpandHeight = false;

            var addressRow = UITheme.CreatePanel(rightPanel, "AddressRow", UITheme.LightToolbarBg);
            UITheme.AddLayout(addressRow, prefHeight: 40);
            UITheme.AddBorder(addressRow, UITheme.LightDivider, 1f);
            var addrH = addressRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            addrH.spacing = 6;
            addrH.padding = new RectOffset(8, 6, 5, 5);
            addrH.childControlWidth = true;
            addrH.childControlHeight = true;
            addrH.childForceExpandHeight = true;
            addrH.childForceExpandWidth = false;

            var urlBox = UITheme.CreatePanel(addressRow, "UrlBox", Color.white);
            UITheme.AddLayout(urlBox, flexWidth: 1);
            UITheme.AddBorder(urlBox, UITheme.LightDivider, 1f);
            _urlText = UITheme.CreateText(urlBox, "Url", "https://intranet.larp.corp/", 14, UITheme.TextDark, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, monospace: true);
            UITheme.StretchFill(_urlText.rectTransform, 10, 0, 10, 0);

            _toggleSourceBtn = UITheme.CreateButton(
                addressRow,
                "SourceBtn",
                "</> SOURCE",
                UITheme.WindowOrange,
                Color.white,
                13,
                () =>
                {
                    _viewSourceMode = !_viewSourceMode;
                    Refresh();
                },
                monospace: true);
            UITheme.AddLayout(_toggleSourceBtn, prefWidth: 120);
            _toggleSourceLabel = _toggleSourceBtn.GetComponentInChildren<TextMeshProUGUI>();

            var popoutSrcBtn = UITheme.CreateButton(
                addressRow,
                "PopoutSourceBtn",
                "Source Viewer",
                UITheme.HackerPanelBg,
                Color.white,
                13,
                () =>
                {
                    var p = GameManager.Instance?.Pages.FirstOrDefault(x => x.Url == _currentUrl);
                    if (p != null)
                        _desktop?.OpenTextViewer("Source Viewer", p.Url, p.HtmlSource);
                },
                monospace: true);
            UITheme.AddLayout(popoutSrcBtn, prefWidth: 120);

            var searchRow = UITheme.CreatePanel(rightPanel, "SearchRow", UITheme.LightSidebarBg);
            UITheme.AddLayout(searchRow, prefHeight: 36);
            var sh = searchRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            sh.spacing = 6;
            sh.padding = new RectOffset(8, 6, 4, 4);
            sh.childControlWidth = true;
            sh.childControlHeight = true;
            sh.childForceExpandHeight = true;
            sh.childForceExpandWidth = false;

            var sLbl = UITheme.CreateText(searchRow, "SLbl", "FIND:", 12, UITheme.TextDarkMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
            UITheme.AddLayout(sLbl, prefWidth: 48);

            _searchInput = UITheme.CreateInputField(searchRow, "SearchInput", "KEY, BASE64, HEX...", 14, lightStyle: true, monospace: true);
            UITheme.AddLayout(_searchInput, flexWidth: 1);
            _searchInput.onValueChanged.AddListener(val =>
            {
                _searchQuery = val ?? string.Empty;
                RefreshPageContent();
            });

            var quickKeyBtn = UITheme.CreateButton(searchRow, "QKey", "KEY", UITheme.HackerSteelBtn, Color.white, 13, () =>
            {
                _searchInput.text = "KEY";
                _viewSourceMode = true;
                Refresh();
            }, monospace: true);
            UITheme.AddLayout(quickKeyBtn, prefWidth: 64);

            var clearBtn = UITheme.CreateButton(searchRow, "QClear", "CLEAR", UITheme.MarketOwnedBg, Color.white, 13, () =>
            {
                _searchInput.text = string.Empty;
                RefreshPageContent();
            }, monospace: true);
            UITheme.AddLayout(clearBtn, prefWidth: 68);

            _searchStatusText = UITheme.CreateText(rightPanel, "SearchStatus", "", 13, UITheme.TextDarkMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, monospace: true);
            UITheme.AddLayout(_searchStatusText, prefHeight: 20);

            var contentCard = UITheme.CreatePanel(rightPanel, "PageContentCard", Color.white);
            _contentCardBg = contentCard.GetComponent<Image>();
            UITheme.AddBorder(contentCard, UITheme.LightDivider, 1f);
            UITheme.AddLayout(contentCard, flexHeight: 1);
            var cv = contentCard.gameObject.AddComponent<VerticalLayoutGroup>();
            cv.spacing = 10;
            cv.padding = new RectOffset(18, 18, 14, 14);
            cv.childControlWidth = true;
            cv.childControlHeight = true;
            cv.childForceExpandWidth = true;
            cv.childForceExpandHeight = false;

            _pageTitleText = UITheme.CreateText(contentCard, "PageTitle", "", 20, UITheme.TextDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UITheme.AddLayout(_pageTitleText, prefHeight: 30);

            _pageBodyText = UITheme.CreateText(contentCard, "PageBody", "", 16, UITheme.TextDark, TextAlignmentOptions.TopLeft);
            UITheme.AddLayout(_pageBodyText, flexHeight: 1);

            _interactiveArea = UITheme.CreatePanel(rightPanel, "InteractiveArea", UITheme.HackerPanelBg);
            UITheme.AddLayout(_interactiveArea, prefHeight: 62);
            var iaH = _interactiveArea.gameObject.AddComponent<HorizontalLayoutGroup>();
            iaH.spacing = 10;
            iaH.padding = new RectOffset(12, 12, 9, 9);
            iaH.childControlWidth = true;
            iaH.childControlHeight = true;
            iaH.childForceExpandHeight = true;
            iaH.childForceExpandWidth = false;

            Refresh();
        }

        public void OpenUrl(string url)
        {
            _currentUrl = url;
            _viewSourceMode = false;
            Refresh();
        }

        public void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null || _bookmarksContent == null) return;

            var pages = gm.Pages.Where(p => p.UnlockDay <= gm.Day).ToList();
            if (string.IsNullOrEmpty(_currentUrl) || pages.All(p => p.Url != _currentUrl))
            {
                _currentUrl = pages.FirstOrDefault()?.Url;
            }

            UITheme.ClearChildren(_bookmarksContent);
            foreach (var page in pages)
            {
                var frag = gm.Fragments.FirstOrDefault(f => f.Id == page.FragmentId);
                bool found = frag != null && frag.IsFound;
                bool selected = page.Url == _currentUrl;

                Color cardBg = selected ? Color.white : UITheme.MarketRowBg;
                var card = UITheme.CreatePanel(_bookmarksContent, "Page_" + page.Url, cardBg);
                UITheme.AddLayout(card, prefHeight: 64);
                UITheme.AddBorder(card, selected ? UITheme.WindowOrange : UITheme.LightDivider, selected ? 1.5f : 1f);

                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card.GetComponent<Image>();
                string u = page.Url;
                btn.onClick.AddListener(() =>
                {
                    AudioFeedbackManager.Instance?.PlayClick();
                    _currentUrl = u;
                    _viewSourceMode = false;
                    Refresh();
                });

                var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
                v.padding = new RectOffset(10, 10, 6, 6);
                v.spacing = 2;
                v.childControlWidth = true;
                v.childControlHeight = true;

                string statusTag = found ? "<color=#1F8739>[OK]</color>" : "<color=#D9682A>[NEW]</color>";
                var t1 = UITheme.CreateText(card, "T1", $"{statusTag} {page.Title}", 14, UITheme.TextDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                UITheme.AddLayout(t1, prefHeight: 24);

                var t2 = UITheme.CreateText(card, "T2", page.Url, 12, UITheme.TextDarkMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, monospace: true);
                UITheme.AddLayout(t2, prefHeight: 18);
            }

            RefreshPageContent();
        }

        private void RefreshPageContent()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            var page = gm.Pages.FirstOrDefault(p => p.Url == _currentUrl);
            if (page == null) return;

            if (PlayerState.Instance != null && !PlayerState.Instance.IsWifiConnected)
            {
                _contentCardBg.color = Color.white;
                _pageTitleText.color = UITheme.TextDark;
                _pageBodyText.color = UITheme.TextDark;
                _pageBodyText.font = UITheme.GetUiFont();

                _urlText.text = $"https://{page.Url}  [OFFLINE]";
                _pageTitleText.text = "Нет подключения к интернету";
                _pageBodyText.text =
                    "Не удалось загрузить страницу корпоративного интранета.\n\n" +
                    "Откройте значок <b>Wi-Fi</b> в правом верхнем углу таскбара и подключитесь к доступной открытой сети без пароля.";
                _searchStatusText.text = "wlan0 disconnected";
                UITheme.ClearChildren(_interactiveArea);
                var offlineTxt = UITheme.CreateText(_interactiveArea, "OfflineHint", "Подключитесь к Wi-Fi в правом верхнем углу панели задач.", 14, UITheme.AccentAmber, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, monospace: true);
                UITheme.AddLayout(offlineTxt, flexWidth: 1);
                return;
            }

            var frag = gm.Fragments.FirstOrDefault(f => f.Id == page.FragmentId);

            _urlText.text = $"https://{page.Url}" + (_viewSourceMode ? "  [view-source]" : "");
            _toggleSourceLabel.text = _viewSourceMode ? "PAGE VIEW" : "</> SOURCE";

            _contentCardBg.color = _viewSourceMode ? UITheme.TerminalBg : Color.white;
            _pageTitleText.color = _viewSourceMode ? UITheme.WindowOrange : UITheme.TextDark;
            _pageBodyText.color = _viewSourceMode ? new Color(0.84f, 0.87f, 0.90f, 1f) : UITheme.TextDark;
            _pageBodyText.font = _viewSourceMode ? UITheme.GetMonoFont() : UITheme.GetUiFont();
            _pageBodyText.fontSize = _viewSourceMode ? 14f : 16f;

            string rawDisplay = _viewSourceMode
                ? EscapeHtmlForRichText(page.HtmlSource)
                : $"{page.Subtitle}\n\n{page.VisibleBody}" +
                  (page.InteractiveRevealed ? $"\n\n<color=#1F8739><b>> {page.InteractiveBlockRevealText}</b></color>" : "");

            int matches = 0;
            if (!string.IsNullOrWhiteSpace(_searchQuery))
            {
                string escapedQuery = Regex.Escape(_searchQuery.Trim());
                rawDisplay = Regex.Replace(
                    rawDisplay,
                    escapedQuery,
                    m =>
                    {
                        matches++;
                        return $"<mark=#D9682A55><color=#D9682A><b>{m.Value}</b></color></mark>";
                    },
                    RegexOptions.IgnoreCase);
                _searchStatusText.text = matches > 0
                    ? $"MATCHES FOR \"{_searchQuery}\": {matches}"
                    : $"NO MATCHES FOR \"{_searchQuery}\" — TRY </> SOURCE";
            }
            else
            {
                _searchStatusText.text = _viewSourceMode
                    ? "VIEW-SOURCE ACTIVE  //  INSPECT <!-- KEY_PART ... --> COMMENTS"
                    : "INTRANET DOCUMENT  //  USE </> SOURCE OR CLICK INTERACTIVE BLOCKS";
            }

            _pageTitleText.text = _viewSourceMode ? $"view-source://{page.Url}" : page.Title;
            _pageBodyText.text = rawDisplay;

            UITheme.ClearChildren(_interactiveArea);

            if (frag == null)
                return;

            if (frag.IsFound)
            {
                var doneTxt = UITheme.CreateText(
                    _interactiveArea,
                    "DoneTxt",
                    $"<color=#3DB861>[OK] FRAGMENT #{frag.SlotIndex} ({frag.RawValue}) EXTRACTED</color>",
                    14,
                    UITheme.TerminalGreen,
                    TextAlignmentOptions.MidlineLeft,
                    FontStyles.Bold,
                    monospace: true);
                UITheme.AddLayout(doneTxt, flexWidth: 1);

                var goDecoder = UITheme.CreateButton(
                    _interactiveArea,
                    "GoDecoderBtn",
                    "OPEN DECODER",
                    UITheme.WindowOrange,
                    Color.white,
                    14,
                    () => _desktop.SwitchTab(LarpDesktopOS.AppTab.Decoder),
                    monospace: true);
                UITheme.AddLayout(goDecoder, prefWidth: 175);
                return;
            }

            if (page.HasInteractiveHiddenBlock && !page.InteractiveRevealed && !_viewSourceMode)
            {
                var revealBtn = UITheme.CreateButton(
                    _interactiveArea,
                    "RevealBtn",
                    page.InteractiveBlockLabel,
                    UITheme.WindowOrange,
                    Color.white,
                    15,
                    () =>
                    {
                        page.InteractiveRevealed = true;
                        gm.DiscoverFragment(frag.Id);
                        Refresh();
                    });
                UITheme.AddLayout(revealBtn, flexWidth: 1);
            }
            else if (_viewSourceMode || page.InteractiveRevealed)
            {
                var hintTxt = UITheme.CreateText(
                    _interactiveArea,
                    "ClueDetected",
                    $"KEY PART #{frag.SlotIndex}: <color=#E69F38><b>{frag.RawValue}</b></color> ({KeyDecoderUtil.GetEncodingLabel(frag.Encoding)})",
                    14,
                    UITheme.TextPrimary,
                    TextAlignmentOptions.MidlineLeft,
                    FontStyles.Normal,
                    monospace: true);
                UITheme.AddLayout(hintTxt, flexWidth: 1);

                var grabBtn = UITheme.CreateButton(
                    _interactiveArea,
                    "GrabKeyBtn",
                    "EXTRACT TO DECODER",
                    UITheme.WindowOrange,
                    Color.white,
                    14,
                    () =>
                    {
                        gm.DiscoverFragment(frag.Id);
                        Refresh();
                    },
                    monospace: true);
                UITheme.AddLayout(grabBtn, prefWidth: 215);
            }
            else
            {
                var tipTxt = UITheme.CreateText(
                    _interactiveArea,
                    "TipSource",
                    "На видимой части страницы ключа нет. Откройте </> SOURCE для проверки HTML-тегов.",
                    14,
                    UITheme.TextMuted);
                UITheme.AddLayout(tipTxt, flexWidth: 1);

                var openSrcBtn = UITheme.CreateButton(
                    _interactiveArea,
                    "OpenSrcQuick",
                    "</> VIEW SOURCE",
                    UITheme.HackerSteelBtn,
                    Color.white,
                    14,
                    () =>
                    {
                        _viewSourceMode = true;
                        Refresh();
                    },
                    monospace: true);
                UITheme.AddLayout(openSrcBtn, prefWidth: 170);
            }
        }

        private static string EscapeHtmlForRichText(string html)
        {
            if (string.IsNullOrEmpty(html)) return string.Empty;
            string safe = html.Replace("<", "&lt;").Replace(">", "&gt;");
            safe = Regex.Replace(safe, @"&lt;!--(.*?)--&gt;", "<color=#3DB861>&lt;!--$1--&gt;</color>");
            return safe;
        }
    }
}
