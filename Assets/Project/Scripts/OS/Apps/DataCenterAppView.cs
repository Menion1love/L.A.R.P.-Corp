using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Project.LarpCore;

namespace Project.LinuxOS
{
    public class DataCenterAppView : MonoBehaviour
    {
        private LarpDesktopOS _desktop;
        private TextMeshProUGUI _dcLevelText;
        private RectTransform _contentRoot;

        private readonly Dictionary<string, (Image fill, TextMeshProUGUI label)> _liveParseBars =
            new Dictionary<string, (Image, TextMeshProUGUI)>();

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

            var headerRow = UITheme.CreatePanel(root, "DCHeader", UITheme.HackerFieldBg);
            UITheme.AddLayout(headerRow, prefHeight: 50);
            UITheme.AddBorder(headerRow, UITheme.HackerBorder, 1f);
            var hh = headerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hh.spacing = 12;
            hh.padding = new RectOffset(14, 10, 7, 7);
            hh.childControlWidth = true;
            hh.childControlHeight = true;
            hh.childForceExpandHeight = true;
            hh.childForceExpandWidth = false;

            _dcLevelText = UITheme.CreateText(headerRow, "DCLvl", "DATA CENTER // NODE LV.1 (x1)", 16, UITheme.TerminalGreen, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
            UITheme.AddLayout(_dcLevelText, flexWidth: 1);

            var upgBtn = UITheme.CreateButton(headerRow, "UpgBtn", "UPGRADE HARDWARE", UITheme.HackerSteelBtn, UITheme.TextPrimary, 14, () => _desktop.SwitchTab(LarpDesktopOS.AppTab.SideJobsShop));
            UITheme.AddLayout(upgBtn, prefWidth: 185);

            var (scroll, content) = UITheme.CreateVerticalScrollView(root, "DCScroll", new Color(0.11f, 0.13f, 0.16f, 1f), 14f, 14);
            UITheme.AddLayout(scroll, flexHeight: 1);
            UITheme.AttachOrangeScrollbar(scroll, 11f);
            _contentRoot = content;

            Refresh();
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || _liveParseBars.Count == 0) return;

            foreach (var job in gm.ParseJobs)
            {
                if (!job.Completed && _liveParseBars.TryGetValue(job.ServerId, out var bar))
                {
                    float p = job.Progress;
                    float left = Mathf.Max(0f, job.Duration - job.Elapsed);
                    UITheme.SetBarFill(bar.fill, p);
                    bar.label.text = $"PARSING ARCHIVE: {Mathf.RoundToInt(p * 100f)}%  ({left:0.0}s remaining)";
                }
            }
        }

        public void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null || _contentRoot == null) return;

            _dcLevelText.text = $"LOCAL DATA CENTER  //  TIER {gm.DataCenterLevel}/3  |  PARSE SPEED x{gm.GetParseSpeedMultiplier():0}";

            UITheme.ClearChildren(_contentRoot);
            _liveParseBars.Clear();

            var activeJobs = gm.ParseJobs.Where(j => !j.Completed).ToList();
            var parsedServers = gm.Servers.Where(s => s.IsParsed).ToList();

            if (activeJobs.Count == 0 && parsedServers.Count == 0)
            {
                var emptyCard = UITheme.CreatePanel(_contentRoot, "EmptyCard", UITheme.HackerFieldBg);
                UITheme.AddLayout(emptyCard, prefHeight: 170);
                UITheme.AddBorder(emptyCard, UITheme.HackerBorder, 1f);
                var ev = emptyCard.gameObject.AddComponent<VerticalLayoutGroup>();
                ev.spacing = 14;
                ev.padding = new RectOffset(24, 24, 24, 24);
                ev.childAlignment = TextAnchor.MiddleCenter;
                ev.childControlWidth = true;
                ev.childControlHeight = true;
                ev.childForceExpandWidth = false;

                var emptyTxt = UITheme.CreateText(emptyCard, "EmptyTxt",
                    "Очередь парсинга пуста.\nВзломайте корпоративный сервер в Bruteforce, чтобы скачать сырой архив.",
                    16, UITheme.TextMuted, TextAlignmentOptions.Center, monospace: true);
                UITheme.AddLayout(emptyTxt, prefHeight: 62, prefWidth: 560);

                var goBrute = UITheme.CreateButton(emptyCard, "GoBrute", "OPEN BRUTEFORCE", UITheme.WindowOrange, Color.white, 15, () => _desktop.SwitchTab(LarpDesktopOS.AppTab.Bruteforce));
                UITheme.AddLayout(goBrute, prefHeight: 40, prefWidth: 220);
                return;
            }

            if (activeJobs.Count > 0)
            {
                var secHdr = UITheme.CreateText(_contentRoot, "ParsingHdr", "ACTIVE DECRYPTION QUEUE", 13, UITheme.WindowOrange, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
                UITheme.AddLayout(secHdr, prefHeight: 22);

                foreach (var job in activeJobs)
                {
                    var card = UITheme.CreatePanel(_contentRoot, "Job_" + job.ServerId, UITheme.HackerFieldBg);
                    UITheme.AddLayout(card, prefHeight: 86);
                    UITheme.AddBorder(card, UITheme.HackerBorder, 1f);
                    var cv = card.gameObject.AddComponent<VerticalLayoutGroup>();
                    cv.spacing = 8;
                    cv.padding = new RectOffset(14, 14, 10, 10);
                    cv.childControlWidth = true;
                    cv.childControlHeight = true;

                    var t = UITheme.CreateText(card, "Name", $"[EXTRACTING] {job.ServerName}", 15, UITheme.TextPrimary, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
                    UITheme.AddLayout(t, prefHeight: 24);

                    var (bRoot, bFill, bLbl) = UITheme.CreateProgressBar(card, "Bar", new Color(0.12f, 0.14f, 0.17f, 1f), UITheme.WindowOrange, "PARSING...", 14);
                    UITheme.AddLayout(bRoot, prefHeight: 30);
                    UITheme.SetBarFill(bFill, job.Progress);

                    _liveParseBars[job.ServerId] = (bFill, bLbl);
                }
            }

            if (parsedServers.Count > 0)
            {
                var secHdr2 = UITheme.CreateText(_contentRoot, "ReadyHdr", "INTELLIGENCE DOSSIERS // DISPOSITION", 13, UITheme.TerminalGreen, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
                UITheme.AddLayout(secHdr2, prefHeight: 22);

                foreach (var srv in parsedServers)
                {
                    var paper = UITheme.CreatePanel(_contentRoot, "Report_" + srv.Id, UITheme.DossierPaperBg);
                    UITheme.AddLayout(paper, prefHeight: srv.IsDecided ? 215 : 310);
                    UITheme.AddBorder(paper, new Color(0.10f, 0.11f, 0.13f, 1f), 1.5f);

                    var pv = paper.gameObject.AddComponent<VerticalLayoutGroup>();
                    pv.spacing = 8;
                    pv.padding = new RectOffset(22, 22, 16, 16);
                    pv.childControlWidth = true;
                    pv.childControlHeight = true;
                    pv.childForceExpandWidth = true;
                    pv.childForceExpandHeight = false;

                    var header = UITheme.CreateText(paper, "RepTitle", "CLASSIFIED ARCHIVE REPORT", 19, UITheme.TextDark, TextAlignmentOptions.Center, FontStyles.Bold, monospace: true);
                    UITheme.AddLayout(header, prefHeight: 28);

                    var rule = UITheme.CreatePanel(paper, "Rule", new Color(0.22f, 0.24f, 0.27f, 0.45f));
                    UITheme.AddLayout(rule, prefHeight: 1.5f);

                    string statusStr = srv.IsDecided ? "FILED" : "PENDING ACTION";
                    var meta = UITheme.CreateText(
                        paper,
                        "Meta",
                        $"ARCHIVE: <b>{srv.EvidenceTitle}</b>\nSOURCE: {srv.DisplayName} ({srv.IpAddress})    |    STATUS: {statusStr}",
                        13,
                        UITheme.TextDarkMuted,
                        TextAlignmentOptions.TopLeft,
                        FontStyles.Normal,
                        monospace: true);
                    UITheme.AddLayout(meta, prefHeight: 38);

                    var rule2 = UITheme.CreatePanel(paper, "Rule2", new Color(0.22f, 0.24f, 0.27f, 0.25f));
                    UITheme.AddLayout(rule2, prefHeight: 1f);

                    var repBody = UITheme.CreateText(paper, "RepBody", $"REPORT:\n{srv.EvidenceSummary}", 15, UITheme.TextDark, TextAlignmentOptions.TopLeft, FontStyles.Normal, monospace: true);
                    UITheme.AddLayout(repBody, prefHeight: 82);

                    if (!srv.IsDecided)
                    {
                        var btnRow = UITheme.CreatePanel(paper, "ChoiceRow", new Color(0, 0, 0, 0));
                        UITheme.AddLayout(btnRow, prefHeight: 82);
                        var bh = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                        bh.spacing = 10;
                        bh.childControlWidth = true;
                        bh.childControlHeight = true;
                        bh.childForceExpandWidth = true;
                        bh.childForceExpandHeight = true;

                        string sId = srv.Id;

                        CreateDossierActionBox(btnRow, "BtnDossier", "DOSSIER (МИЕ)", "+25 Досье (Суд)", new Color(0.18f, 0.34f, 0.48f, 1f), () =>
                        {
                            gm.ApplyMoralChoice(sId, MoralBranch.Dossier);
                            Refresh();
                        });

                        CreateDossierActionBox(btnRow, "BtnBlog", "LEAK TO BLOG", "+25 Фолловеры | +$90 | +5% Trace", UITheme.WindowOrange, () =>
                        {
                            gm.ApplyMoralChoice(sId, MoralBranch.Blog);
                            Refresh();
                        });

                        CreateDossierActionBox(btnRow, "BtnBoss", "HAND TO BOSS", "+25 Авторитет | +$110 | -15% Trace", new Color(0.22f, 0.25f, 0.29f, 1f), () =>
                        {
                            gm.ApplyMoralChoice(sId, MoralBranch.Boss);
                            Refresh();
                        });
                    }
                    else
                    {
                        string branchTxt = srv.ChosenBranch switch
                        {
                            MoralBranch.Dossier => "[FILED] Передано Мие в судебное ДОСЬЕ.",
                            MoralBranch.Blog => "[PUBLISHED] Опубликовано в анонимном БЛОГЕ.",
                            MoralBranch.Boss => "[REPORTED] Передано шефу СБ Маркусу Стоуну.",
                            _ => ""
                        };

                        var stamp = UITheme.CreatePanel(paper, "Stamp", UITheme.DossierBoxBg);
                        UITheme.AddLayout(stamp, prefHeight: 34);
                        UITheme.AddBorder(stamp, new Color(0.20f, 0.50f, 0.28f, 1f), 1.2f);
                        var done = UITheme.CreateText(stamp, "DoneChoice", branchTxt, 14, new Color(0.11f, 0.40f, 0.20f, 1f), TextAlignmentOptions.Center, FontStyles.Bold, monospace: true);
                        UITheme.StretchFill(done.rectTransform, 8, 2, 8, 2);
                    }
                }
            }
        }

        private static void CreateDossierActionBox(Transform parent, string name, string title, string subtitle, Color borderColor, System.Action onClick)
        {
            var box = UITheme.CreatePanel(parent, name, UITheme.DossierBoxBg);
            UITheme.AddBorder(box, borderColor, 1.5f);

            var btn = box.gameObject.AddComponent<Button>();
            btn.targetGraphic = box.GetComponent<Image>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.94f, 0.96f, 1f);
            colors.pressedColor = new Color(0.82f, 0.84f, 0.86f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() =>
            {
                AudioFeedbackManager.Instance?.PlayClick();
                onClick?.Invoke();
            });

            var v = box.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(8, 8, 10, 8);
            v.spacing = 4;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            var t1 = UITheme.CreateText(box, "T1", title, 14, borderColor, TextAlignmentOptions.Center, FontStyles.Bold, monospace: true);
            UITheme.AddLayout(t1, prefHeight: 24);

            var t2 = UITheme.CreateText(box, "T2", subtitle, 12, UITheme.TextDarkMuted, TextAlignmentOptions.Center);
            UITheme.AddLayout(t2, flexHeight: 1);
        }
    }
}
