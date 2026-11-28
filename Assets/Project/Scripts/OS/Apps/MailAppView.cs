using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Project.LarpCore;

namespace Project.LinuxOS
{
    public class MailAppView : MonoBehaviour
    {
        private RectTransform _listContent;
        private TextMeshProUGUI _senderText;
        private TextMeshProUGUI _subjectText;
        private TextMeshProUGUI _bodyText;
        private RectTransform _actionsContainer;
        private string _selectedMailId;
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

            var leftPanel = UITheme.CreatePanel(root, "MailListPanel", UITheme.LightSidebarBg);
            UITheme.AddLayout(leftPanel, prefWidth: 280);
            var leftVlg = leftPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            leftVlg.spacing = 6;
            leftVlg.padding = new RectOffset(10, 10, 10, 10);
            leftVlg.childControlWidth = true;
            leftVlg.childControlHeight = true;
            leftVlg.childForceExpandWidth = true;
            leftVlg.childForceExpandHeight = false;

            var header = UITheme.CreateText(leftPanel, "Header", "INBOX // MAIL SPOOL", 13, UITheme.TextDarkMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
            UITheme.AddLayout(header, prefHeight: 24);

            var (scroll, content) = UITheme.CreateVerticalScrollView(leftPanel, "MailScroll", UITheme.LightWindowBg, 6f, 6);
            UITheme.AddLayout(scroll, flexHeight: 1);
            UITheme.AddBorder(scroll, UITheme.LightDivider, 1f);
            UITheme.AttachOrangeScrollbar(scroll, 10f);
            _listContent = content;

            var rightPanel = UITheme.CreatePanel(root, "MailReaderPanel", UITheme.LightWindowBg);
            UITheme.AddLayout(rightPanel, flexWidth: 1);
            var rightVlg = rightPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            rightVlg.spacing = 8;
            rightVlg.padding = new RectOffset(16, 16, 14, 14);
            rightVlg.childControlWidth = true;
            rightVlg.childControlHeight = true;
            rightVlg.childForceExpandWidth = true;
            rightVlg.childForceExpandHeight = false;

            _subjectText = UITheme.CreateText(rightPanel, "Subject", "Выберите сообщение", 21, UITheme.TextDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UITheme.AddLayout(_subjectText, prefHeight: 32);

            _senderText = UITheme.CreateText(rightPanel, "Sender", "", 13, UITheme.TextDarkMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, monospace: true);
            UITheme.AddLayout(_senderText, prefHeight: 22);

            var divider = UITheme.CreatePanel(rightPanel, "Divider", UITheme.WindowOrange);
            UITheme.AddLayout(divider, prefHeight: 2);

            var bodyCard = UITheme.CreatePanel(rightPanel, "BodyCard", Color.white);
            UITheme.AddBorder(bodyCard, UITheme.LightDivider, 1f);
            UITheme.AddLayout(bodyCard, flexHeight: 1);
            _bodyText = UITheme.CreateText(bodyCard, "BodyText", "", 16, UITheme.TextDark, TextAlignmentOptions.TopLeft);
            UITheme.StretchFill(_bodyText.rectTransform, 16, 14, 16, 14);

            _actionsContainer = UITheme.CreatePanel(rightPanel, "Actions", new Color(0, 0, 0, 0));
            UITheme.AddLayout(_actionsContainer, prefHeight: 46);
            var actHlg = _actionsContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            actHlg.spacing = 10;
            actHlg.childControlWidth = true;
            actHlg.childControlHeight = true;
            actHlg.childForceExpandHeight = true;
            actHlg.childForceExpandWidth = false;

            Refresh();
        }

        public void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null || _listContent == null) return;

            var visibleMail = gm.Mail.Where(m => m.DayReceived <= gm.Day).ToList();
            if (string.IsNullOrEmpty(_selectedMailId) || visibleMail.All(m => m.Id != _selectedMailId))
            {
                _selectedMailId = visibleMail.FirstOrDefault()?.Id;
            }

            UITheme.ClearChildren(_listContent);
            foreach (var msg in visibleMail)
            {
                bool selected = msg.Id == _selectedMailId;
                Color bg = selected ? Color.white : UITheme.MarketRowBg;
                var card = UITheme.CreatePanel(_listContent, "Mail_" + msg.Id, bg);
                UITheme.AddLayout(card, prefHeight: 74);
                UITheme.AddBorder(card, selected ? UITheme.WindowOrange : UITheme.LightDivider, selected ? 1.5f : 1f);

                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card.GetComponent<Image>();
                string idCopy = msg.Id;
                btn.onClick.AddListener(() =>
                {
                    AudioFeedbackManager.Instance?.PlayClick();
                    _selectedMailId = idCopy;
                    gm.MarkMailRead(idCopy);
                    Refresh();
                });

                var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(10, 10, 7, 7);
                vlg.spacing = 3;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;

                string badge = !msg.IsRead
                    ? "<color=#D9682A>[NEW]</color> "
                    : (msg.HasTicketAction && !msg.TicketCompleted ? "<color=#2D5B7A>[TICKET]</color> " : "");

                var t1 = UITheme.CreateText(card, "Sender", $"{badge}{msg.SenderName}", 15, UITheme.TextDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                UITheme.AddLayout(t1, prefHeight: 22);

                var t2 = UITheme.CreateText(card, "Subject", msg.Subject, 13, UITheme.TextDarkMuted, TextAlignmentOptions.TopLeft);
                UITheme.AddLayout(t2, flexHeight: 1);
            }

            var active = visibleMail.FirstOrDefault(m => m.Id == _selectedMailId);
            UITheme.ClearChildren(_actionsContainer);

            if (active == null)
            {
                _subjectText.text = "Нет сообщений";
                _senderText.text = "";
                _bodyText.text = "";
                return;
            }

            gm.MarkMailRead(active.Id);
            _subjectText.text = active.Subject;
            _senderText.text = $"FROM: {active.SenderName} <{active.SenderRole}>  |  DAY {active.DayReceived}";
            _bodyText.text = active.Body + (active.TicketCompleted ? $"\n\n<color=#1F8739><b>[DONE] {active.TicketResultNote}</b></color>" : "");

            if (active.HasTicketAction && !active.TicketCompleted)
            {
                string idCopy = active.Id;
                var ticketBtn = UITheme.CreateButton(
                    _actionsContainer,
                    "CompleteTicketBtn",
                    active.TicketButtonLabel,
                    UITheme.HackerSteelBtn,
                    Color.white,
                    15,
                    () =>
                    {
                        gm.CompleteMailTicket(idCopy);
                        Refresh();
                    });
                UITheme.AddLayout(ticketBtn, prefWidth: 340);
            }

            if (!string.IsNullOrEmpty(active.LinkedUrl))
            {
                string urlCopy = active.LinkedUrl;
                var linkBtn = UITheme.CreateButton(
                    _actionsContainer,
                    "OpenLinkBtn",
                    $"OPEN -> {urlCopy}",
                    UITheme.WindowOrange,
                    Color.white,
                    14,
                    () => _desktop.OpenBrowserAtUrl(urlCopy),
                    monospace: true);
                UITheme.AddLayout(linkBtn, prefWidth: 360);
            }
        }
    }
}
