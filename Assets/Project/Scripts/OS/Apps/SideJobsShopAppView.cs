using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Project.LarpCore;

namespace Project.LinuxOS
{
    public class SideJobsShopAppView : MonoBehaviour
    {
        private enum MarketTab { ZeroDayMarket, Freelance }

        private MarketTab _activeTab = MarketTab.ZeroDayMarket;
        private RectTransform _listContent;
        private TextMeshProUGUI _balanceText;
        private Button _tabMarketBtn;
        private Button _tabJobsBtn;

        public void Initialize(LarpDesktopOS desktop, RectTransform root)
        {
            var outerV = root.gameObject.AddComponent<VerticalLayoutGroup>();
            outerV.spacing = 0;
            outerV.padding = new RectOffset(0, 0, 0, 0);
            outerV.childControlWidth = true;
            outerV.childControlHeight = true;
            outerV.childForceExpandWidth = true;
            outerV.childForceExpandHeight = false;

            var topBar = UITheme.CreatePanel(root, "MarketTopBar", UITheme.HackerPanelBg);
            UITheme.AddLayout(topBar, prefHeight: 42);
            var th = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            th.spacing = 6;
            th.padding = new RectOffset(10, 12, 5, 5);
            th.childControlWidth = true;
            th.childControlHeight = true;
            th.childForceExpandHeight = true;
            th.childForceExpandWidth = false;

            _tabMarketBtn = UITheme.CreateButton(topBar, "TabMarket", "zeroDay Market", UITheme.WindowOrange, Color.white, 15, () =>
            {
                _activeTab = MarketTab.ZeroDayMarket;
                Refresh();
            });
            UITheme.AddLayout(_tabMarketBtn, prefWidth: 170);

            _tabJobsBtn = UITheme.CreateButton(topBar, "TabJobs", "Freelance Board", UITheme.HackerSteelBtn, UITheme.TextPrimary, 15, () =>
            {
                _activeTab = MarketTab.Freelance;
                Refresh();
            });
            UITheme.AddLayout(_tabJobsBtn, prefWidth: 165);

            _balanceText = UITheme.CreateText(topBar, "Balance", "$0", 15, UITheme.TextPrimary, TextAlignmentOptions.MidlineRight, FontStyles.Bold, monospace: true);
            UITheme.AddLayout(_balanceText, flexWidth: 1);

            var accentRule = UITheme.CreatePanel(root, "AccentRule", UITheme.WindowOrange);
            UITheme.AddLayout(accentRule, prefHeight: 2);

            var (scroll, content) = UITheme.CreateVerticalScrollView(root, "CatalogScroll", UITheme.MarketRowBg, 0f, 0);
            UITheme.AddLayout(scroll, flexHeight: 1);
            UITheme.AttachOrangeScrollbar(scroll, 12f);
            _listContent = content;

            Refresh();
        }

        public void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null || _listContent == null) return;

            _balanceText.text = $"WALLET: <color=#D9682A>${gm.Money}</color>  |  DC Lv.{gm.DataCenterLevel}  |  FATIGUE {gm.Fatigue}%";

            UpdateTabVisual(_tabMarketBtn, _activeTab == MarketTab.ZeroDayMarket);
            UpdateTabVisual(_tabJobsBtn, _activeTab == MarketTab.Freelance);

            UITheme.ClearChildren(_listContent);

            if (_activeTab == MarketTab.ZeroDayMarket)
                BuildMarketRows(gm);
            else
                BuildFreelanceRows(gm);
        }

        private void UpdateTabVisual(Button btn, bool active)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img != null) img.color = active ? UITheme.WindowOrange : UITheme.HackerSteelBtn;
        }

        private void BuildMarketRows(GameManager gm)
        {
            foreach (var item in gm.ShopItems)
            {
                var row = UITheme.CreatePanel(_listContent, "Shop_" + item.Id, UITheme.MarketRowBg);
                UITheme.AddLayout(row, prefHeight: 122);

                var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 14;
                h.padding = new RectOffset(14, 14, 14, 14);
                h.childAlignment = TextAnchor.MiddleLeft;
                h.childControlWidth = true;
                h.childControlHeight = false;
                h.childForceExpandWidth = false;
                h.childForceExpandHeight = false;

                var tile = UITheme.CreatePanel(row, "IconTile", UITheme.MarketIconTile);
                UITheme.AddLayout(tile, prefWidth: 78, prefHeight: 78);
                UITheme.AddBorder(tile, UITheme.WindowOrange, 1.2f);

                var iconGo = new GameObject("Sprite", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(tile, false);
                var iconImg = iconGo.GetComponent<Image>();
                iconImg.sprite = OSIconFactory.GetMarketItemIcon(item.Id);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                UITheme.StretchFill(iconGo.GetComponent<RectTransform>(), 8, 8, 8, 8);

                var infoCol = UITheme.CreatePanel(row, "Info", new Color(0, 0, 0, 0));
                UITheme.AddLayout(infoCol, flexWidth: 1, prefHeight: 94);
                var iv = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
                iv.spacing = 3;
                iv.childControlWidth = true;
                iv.childControlHeight = true;
                iv.childForceExpandWidth = true;
                iv.childForceExpandHeight = false;

                var nameTxt = UITheme.CreateText(infoCol, "Name", item.Title, 19, UITheme.TextDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                UITheme.AddLayout(nameTxt, prefHeight: 24);

                var priceTxt = UITheme.CreateText(infoCol, "Price", $"<color=#D9682A><b>$</b></color> {item.Cost}", 17, UITheme.TextDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
                UITheme.AddLayout(priceTxt, prefHeight: 22);

                var descTxt = UITheme.CreateText(infoCol, "Desc", item.Description, 14, UITheme.TextDarkMuted, TextAlignmentOptions.TopLeft);
                UITheme.AddLayout(descTxt, flexHeight: 1);

                var rightCol = UITheme.CreatePanel(row, "ActionCol", new Color(0, 0, 0, 0));
                UITheme.AddLayout(rightCol, prefWidth: 126, prefHeight: 88);
                var rv = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
                rv.childAlignment = TextAnchor.UpperCenter;
                rv.childControlWidth = true;
                rv.childControlHeight = true;
                rv.childForceExpandWidth = true;
                rv.childForceExpandHeight = false;

                if (!item.Repeatable && item.Purchased)
                {
                    var ownedBox = UITheme.CreatePanel(rightCol, "Owned", UITheme.MarketOwnedBg);
                    UITheme.AddLayout(ownedBox, prefHeight: 38);
                    var ownedLbl = UITheme.CreateText(ownedBox, "Lbl", "OWNED", 16, Color.white, TextAlignmentOptions.Center, FontStyles.Italic | FontStyles.Bold);
                    UITheme.StretchFill(ownedLbl.rectTransform);
                }
                else
                {
                    bool canAfford = gm.Money >= item.Cost;
                    string iId = item.Id;
                    var buyBtn = UITheme.CreateButton(
                        rightCol,
                        "BuyBtn",
                        canAfford ? "BUY" : $"${item.Cost}",
                        canAfford ? UITheme.WindowOrange : UITheme.MarketOwnedBg,
                        Color.white,
                        16,
                        () =>
                        {
                            if (!gm.PurchaseShopItem(iId, out string reason))
                            {
                                AudioFeedbackManager.Instance?.PlayErrorBuzzer();
                                gm.PostToast(reason);
                            }
                            Refresh();
                        });
                    UITheme.AddLayout(buyBtn, prefHeight: 38);
                }

                var sep = UITheme.CreatePanel(_listContent, "Sep_" + item.Id, UITheme.WindowOrange);
                UITheme.AddLayout(sep, prefHeight: 1.5f);
            }
        }

        private void BuildFreelanceRows(GameManager gm)
        {
            foreach (var job in gm.FreelanceJobs.Where(j => j.UnlockDay <= gm.Day))
            {
                var row = UITheme.CreatePanel(_listContent, "Job_" + job.Id, UITheme.MarketRowBg);
                UITheme.AddLayout(row, prefHeight: 124);

                var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 14;
                h.padding = new RectOffset(14, 14, 14, 14);
                h.childAlignment = TextAnchor.MiddleLeft;
                h.childControlWidth = true;
                h.childControlHeight = false;
                h.childForceExpandWidth = false;
                h.childForceExpandHeight = false;

                var tile = UITheme.CreatePanel(row, "JobTile", UITheme.MarketIconTile);
                UITheme.AddLayout(tile, prefWidth: 78, prefHeight: 78);
                UITheme.AddBorder(tile, job.RequiresPrinter3D ? UITheme.WindowOrange : UITheme.HackerBorder, 1.2f);

                var iconGo = new GameObject("Sprite", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(tile, false);
                var iconImg = iconGo.GetComponent<Image>();
                iconImg.sprite = OSIconFactory.GetMarketItemIcon(job.RequiresPrinter3D ? "printer_3d" : "contract");
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                UITheme.StretchFill(iconGo.GetComponent<RectTransform>(), 8, 8, 8, 8);

                var infoCol = UITheme.CreatePanel(row, "Info", new Color(0, 0, 0, 0));
                UITheme.AddLayout(infoCol, flexWidth: 1, prefHeight: 96);
                var iv = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
                iv.spacing = 3;
                iv.childControlWidth = true;
                iv.childControlHeight = true;
                iv.childForceExpandWidth = true;
                iv.childForceExpandHeight = false;

                string tag = job.RequiresPrinter3D ? "  [3D-PRINTER]" : "";
                var nameTxt = UITheme.CreateText(infoCol, "Name", $"{job.Title}{tag}", 18, UITheme.TextDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                UITheme.AddLayout(nameTxt, prefHeight: 24);

                var rewardTxt = UITheme.CreateText(infoCol, "Reward",
                    $"<color=#238A3E><b>+${job.RewardMoney}</b></color>   <color=#636B74>|  FATIGUE +{job.FatigueCost}%  |  {job.Client}</color>",
                    14, UITheme.TextDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, monospace: true);
                UITheme.AddLayout(rewardTxt, prefHeight: 20);

                var descTxt = UITheme.CreateText(infoCol, "Desc", job.Description, 14, UITheme.TextDarkMuted, TextAlignmentOptions.TopLeft);
                UITheme.AddLayout(descTxt, flexHeight: 1);

                var rightCol = UITheme.CreatePanel(row, "ActionCol", new Color(0, 0, 0, 0));
                UITheme.AddLayout(rightCol, prefWidth: 126, prefHeight: 88);
                var rv = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
                rv.childAlignment = TextAnchor.UpperCenter;
                rv.childControlWidth = true;
                rv.childControlHeight = true;
                rv.childForceExpandWidth = true;
                rv.childForceExpandHeight = false;

                if (job.IsCompleted)
                {
                    var doneBox = UITheme.CreatePanel(rightCol, "Done", UITheme.MarketOwnedBg);
                    UITheme.AddLayout(doneBox, prefHeight: 38);
                    var doneLbl = UITheme.CreateText(doneBox, "Lbl", "PAID", 16, Color.white, TextAlignmentOptions.Center, FontStyles.Italic | FontStyles.Bold);
                    UITheme.StretchFill(doneLbl.rectTransform);
                }
                else
                {
                    bool locked = job.RequiresPrinter3D && !gm.HasPrinter3D;
                    string jId = job.Id;
                    var btn = UITheme.CreateButton(
                        rightCol,
                        "AcceptBtn",
                        locked ? "NEED 3D" : "EXECUTE",
                        locked ? UITheme.MarketOwnedBg : UITheme.WindowOrange,
                        Color.white,
                        15,
                        () =>
                        {
                            if (!gm.CompleteFreelanceJob(jId, out string reason))
                            {
                                AudioFeedbackManager.Instance?.PlayErrorBuzzer();
                                gm.PostToast(reason);
                            }
                            Refresh();
                        });
                    btn.interactable = !locked;
                    UITheme.AddLayout(btn, prefHeight: 38);
                }

                var sep = UITheme.CreatePanel(_listContent, "Sep_" + job.Id, UITheme.WindowOrange);
                UITheme.AddLayout(sep, prefHeight: 1.5f);
            }
        }
    }
}
