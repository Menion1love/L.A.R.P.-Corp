using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project.LarpCore
{
    public static class GameContentValidator
    {
        public static GameContentLoadResult ValidateAndBuild(GameContentConfig raw, ContentValidationReport report)
        {
            var result = new GameContentLoadResult { Report = report };

            if (raw == null)
            {
                report.Errors.Add("Root GameContentConfig is null.");
                return result;
            }

            report.ConfigName = string.IsNullOrWhiteSpace(raw.ConfigName) ? "Unnamed" : raw.ConfigName.Trim();

                  var bal = raw.Balance ?? new GameBalanceConfig();
            if (bal.StartingMoney < 0)
            {
                report.Warnings.Add($"Balance.StartingMoney ({bal.StartingMoney}) < 0 -> clamped to 0.");
                bal.StartingMoney = 0;
            }
            if (bal.BaseClerkSalary < 0)
            {
                report.Warnings.Add($"Balance.BaseClerkSalary ({bal.BaseClerkSalary}) < 0 -> clamped to 0.");
                bal.BaseClerkSalary = 0;
            }
            if (bal.RentAndBills < 0)
            {
                report.Warnings.Add($"Balance.RentAndBills ({bal.RentAndBills}) < 0 -> clamped to 0.");
                bal.RentAndBills = 0;
            }
            if (bal.OversleepFatigueThreshold < 40 || bal.OversleepFatigueThreshold > 100)
            {
                report.Warnings.Add($"Balance.OversleepFatigueThreshold ({bal.OversleepFatigueThreshold}) out of [40..100] -> clamped.");
                bal.OversleepFatigueThreshold = Mathf.Clamp(bal.OversleepFatigueThreshold, 40, 100);
            }
            if (bal.OversleepPenalty < 0)
            {
                report.Warnings.Add($"Balance.OversleepPenalty ({bal.OversleepPenalty}) < 0 -> clamped to 0.");
                bal.OversleepPenalty = 0;
            }
            if (bal.TraceGameOverThreshold < 50 || bal.TraceGameOverThreshold > 100)
            {
                report.Warnings.Add($"Balance.TraceGameOverThreshold ({bal.TraceGameOverThreshold}) out of [50..100] -> clamped.");
                bal.TraceGameOverThreshold = Mathf.Clamp(bal.TraceGameOverThreshold, 50, 100);
            }
            bal.MaxDataCenterLevel = Mathf.Clamp(bal.MaxDataCenterLevel, 1, 5);
            result.Balance = bal;

                  var validServerIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (raw.Servers != null)
            {
                foreach (var s in raw.Servers)
                {
                    if (s == null || string.IsNullOrWhiteSpace(s.Id))
                    {
                        report.Warnings.Add("Skipped server entry with empty Id.");
                        continue;
                    }
                    if (!validServerIds.Add(s.Id))
                    {
                        report.Warnings.Add($"Skipped duplicate server Id '{s.Id}'.");
                        continue;
                    }

                    int clampedDiff = Mathf.Clamp(s.Difficulty, 1, 3);
                    if (clampedDiff != s.Difficulty)
                        report.Warnings.Add($"Server '{s.Id}': Difficulty {s.Difficulty} clamped to {clampedDiff}.");

                    int clampedFat = Mathf.Clamp(s.FatigueCost, 0, 100);
                    if (clampedFat != s.FatigueCost)
                        report.Warnings.Add($"Server '{s.Id}': FatigueCost {s.FatigueCost} clamped to {clampedFat}.");

                    float clampedParse = Mathf.Clamp(s.BaseParseSeconds, 1.5f, 120f);
                    if (!Mathf.Approximately(clampedParse, s.BaseParseSeconds))
                        report.Warnings.Add($"Server '{s.Id}': BaseParseSeconds {s.BaseParseSeconds} clamped to {clampedParse}.");

                    int unlockDay = Mathf.Max(1, s.UnlockDay);

                    result.Servers.Add(new HackServerData
                    {
                        Id = s.Id.Trim(),
                        DisplayName = string.IsNullOrWhiteSpace(s.DisplayName) ? s.Id : s.DisplayName.Trim(),
                        IpAddress = string.IsNullOrWhiteSpace(s.IpAddress) ? "10.0.0.1" : s.IpAddress.Trim(),
                        Description = s.Description ?? string.Empty,
                        RequiredKey = string.IsNullOrWhiteSpace(s.RequiredKey) ? "DEFAULT-KEY" : s.RequiredKey.Trim(),
                        Difficulty = clampedDiff,
                        FatigueCost = clampedFat,
                        BaseParseSeconds = clampedParse,
                        UnlockDay = unlockDay,
                        EvidenceTitle = string.IsNullOrWhiteSpace(s.EvidenceTitle) ? $"Архив {s.Id}" : s.EvidenceTitle.Trim(),
                        EvidenceSummary = string.IsNullOrWhiteSpace(s.EvidenceSummary) ? "Секретные данные корпорации." : s.EvidenceSummary.Trim()
                    });
                }
            }

                  var validFragIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (raw.Fragments != null)
            {
                foreach (var f in raw.Fragments)
                {
                    if (f == null || string.IsNullOrWhiteSpace(f.Id))
                    {
                        report.Warnings.Add("Skipped fragment with empty Id.");
                        continue;
                    }
                    if (!validFragIds.Add(f.Id))
                    {
                        report.Warnings.Add($"Skipped duplicate fragment Id '{f.Id}'.");
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(f.TargetServerId) || !validServerIds.Contains(f.TargetServerId))
                    {
                        report.Warnings.Add($"Skipped fragment '{f.Id}': broken TargetServerId '{f.TargetServerId}'.");
                        continue;
                    }

                    if (!Enum.TryParse<KeyEncoding>(f.EncodingName, true, out var encoding))
                    {
                        report.Warnings.Add($"Fragment '{f.Id}': unknown encoding '{f.EncodingName}' -> fallback to Plain.");
                        encoding = KeyEncoding.Plain;
                    }

                    string rawVal = string.IsNullOrWhiteSpace(f.RawValue) ? "PART" : f.RawValue.Trim();
                    string decodedVal = string.IsNullOrWhiteSpace(f.DecodedValue)
                        ? KeyDecoderUtil.Decode(rawVal, encoding)
                        : f.DecodedValue.Trim();

                    result.Fragments.Add(new KeyFragmentData
                    {
                        Id = f.Id.Trim(),
                        TargetServerId = f.TargetServerId.Trim(),
                        SlotIndex = Mathf.Clamp(f.SlotIndex, 1, 3),
                        RawValue = rawVal,
                        DecodedValue = decodedVal,
                        Encoding = encoding,
                        SourceUrl = f.SourceUrl ?? string.Empty,
                        Hint = f.Hint ?? string.Empty,
                        IsFound = false,
                        IsDecoded = encoding == KeyEncoding.Plain
                    });
                }
            }

                  var usedUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (raw.Pages != null)
            {
                foreach (var p in raw.Pages)
                {
                    if (p == null || string.IsNullOrWhiteSpace(p.Url))
                    {
                        report.Warnings.Add("Skipped service page with empty Url.");
                        continue;
                    }
                    if (!usedUrls.Add(p.Url))
                    {
                        report.Warnings.Add($"Skipped duplicate page Url '{p.Url}'.");
                        continue;
                    }
                    if (!string.IsNullOrWhiteSpace(p.FragmentId) && !validFragIds.Contains(p.FragmentId))
                    {
                        report.Warnings.Add($"Page '{p.Url}': references unknown FragmentId '{p.FragmentId}' -> cleared link.");
                    }

                    result.Pages.Add(new ServicePageData
                    {
                        Url = p.Url.Trim(),
                        Title = string.IsNullOrWhiteSpace(p.Title) ? p.Url : p.Title.Trim(),
                        Subtitle = p.Subtitle ?? string.Empty,
                        VisibleBody = p.VisibleBody ?? string.Empty,
                        HasInteractiveHiddenBlock = p.HasInteractiveHiddenBlock,
                        InteractiveBlockLabel = p.InteractiveBlockLabel ?? "[!] Раскрыть блок",
                        InteractiveBlockRevealText = p.InteractiveBlockRevealText ?? string.Empty,
                        HtmlSource = p.HtmlSource ?? "<html><body></body></html>",
                        FragmentId = (!string.IsNullOrWhiteSpace(p.FragmentId) && validFragIds.Contains(p.FragmentId)) ? p.FragmentId.Trim() : string.Empty,
                        UnlockDay = Mathf.Max(1, p.UnlockDay),
                        IsUnlocked = true,
                        InteractiveRevealed = false
                    });
                }
            }

                  var usedMailIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (raw.Mail != null)
            {
                foreach (var m in raw.Mail)
                {
                    if (m == null || string.IsNullOrWhiteSpace(m.Id) || !usedMailIds.Add(m.Id))
                        continue;

                    result.Mail.Add(new MailMessageData
                    {
                        Id = m.Id.Trim(),
                        SenderName = string.IsNullOrWhiteSpace(m.SenderName) ? "Unknown" : m.SenderName.Trim(),
                        SenderRole = m.SenderRole ?? string.Empty,
                        Subject = string.IsNullOrWhiteSpace(m.Subject) ? "(Без темы)" : m.Subject.Trim(),
                        Body = m.Body ?? string.Empty,
                        DayReceived = Mathf.Max(1, m.DayReceived),
                        HasTicketAction = m.HasTicketAction,
                        TicketButtonLabel = m.TicketButtonLabel ?? "Выполнить тикет",
                        TicketRewardMoney = Mathf.Max(0, m.TicketRewardMoney),
                        TicketRewardAuthority = Mathf.Max(0, m.TicketRewardAuthority),
                        TicketFatigueCost = Mathf.Clamp(m.TicketFatigueCost, 0, 50),
                        TicketResultNote = m.TicketResultNote ?? "Тикет выполнен.",
                        LinkedUrl = m.LinkedUrl ?? string.Empty
                    });
                }
            }

                  var usedJobIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (raw.FreelanceJobs != null)
            {
                foreach (var j in raw.FreelanceJobs)
                {
                    if (j == null || string.IsNullOrWhiteSpace(j.Id) || !usedJobIds.Add(j.Id))
                        continue;

                    int rew = Mathf.Max(0, j.RewardMoney);
                    if (rew != j.RewardMoney)
                        report.Warnings.Add($"Job '{j.Id}': negative RewardMoney ({j.RewardMoney}) clamped to 0.");

                    result.FreelanceJobs.Add(new FreelanceJobData
                    {
                        Id = j.Id.Trim(),
                        Title = string.IsNullOrWhiteSpace(j.Title) ? j.Id : j.Title.Trim(),
                        Client = j.Client ?? "Заказчик",
                        Description = j.Description ?? string.Empty,
                        RewardMoney = rew,
                        FatigueCost = Mathf.Clamp(j.FatigueCost, 0, 100),
                        RequiresPrinter3D = j.RequiresPrinter3D,
                        UnlockDay = Mathf.Max(1, j.UnlockDay)
                    });
                }
            }

                  var usedShopIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (raw.ShopItems != null)
            {
                foreach (var item in raw.ShopItems)
                {
                    if (item == null || string.IsNullOrWhiteSpace(item.Id) || !usedShopIds.Add(item.Id))
                        continue;

                    if (!Enum.TryParse<UpgradeType>(item.TypeName, true, out var upgType))
                    {
                        report.Warnings.Add($"ShopItem '{item.Id}': unknown TypeName '{item.TypeName}' -> fallback to CoffeeEnergy.");
                        upgType = UpgradeType.CoffeeEnergy;
                    }

                    int cost = Mathf.Max(0, item.Cost);
                    if (cost != item.Cost)
                        report.Warnings.Add($"ShopItem '{item.Id}': negative Cost ({item.Cost}) clamped to 0.");

                    result.ShopItems.Add(new ShopItemData
                    {
                        Id = item.Id.Trim(),
                        Title = string.IsNullOrWhiteSpace(item.Title) ? item.Id : item.Title.Trim(),
                        Description = item.Description ?? string.Empty,
                        Cost = cost,
                        Type = upgType,
                        Repeatable = item.Repeatable
                    });
                }
            }

            report.AcceptedServers = result.Servers.Count;
            report.AcceptedFragments = result.Fragments.Count;
            report.AcceptedPages = result.Pages.Count;
            report.AcceptedMail = result.Mail.Count;
            report.AcceptedJobs = result.FreelanceJobs.Count;
            report.AcceptedShopItems = result.ShopItems.Count;

            return result;
        }
    }
}
