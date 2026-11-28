using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project.LarpCore
{
    [Serializable]
    public class GameBalanceConfig
    {
        public int StartingMoney = 150;
        public int BaseClerkSalary = 100;
        public int RentAndBills = 60;
        public int OversleepFatigueThreshold = 80;
        public int OversleepPenalty = 70;
        public int BankruptcyThreshold = -150;
        public int TraceGameOverThreshold = 100;
        public int MaxDataCenterLevel = 3;
    }

    [Serializable]
    public class KeyFragmentConfigDto
    {
        public string Id;
        public string TargetServerId;
        public int SlotIndex = 1;
        public string RawValue;
        public string DecodedValue;
        public string EncodingName = "Plain"; // Plain | Base64 | Hex | Rot13
        public string SourceUrl;
        public string Hint;
    }

    [Serializable]
    public class ShopItemConfigDto
    {
        public string Id;
        public string Title;
        public string Description;
        public int Cost = 50;
        public string TypeName = "CoffeeEnergy"; // DataCenterUpgrade | ClearLogsVpn | Printer3D | CoffeeEnergy
        public bool Repeatable;
    }

    [Serializable]
    public class GameContentConfig
    {
        public string SchemaVersion = "1.0";
        public string ConfigName = "Default";
        public GameBalanceConfig Balance = new GameBalanceConfig();
        public List<HackServerData> Servers = new List<HackServerData>();
        public List<KeyFragmentConfigDto> Fragments = new List<KeyFragmentConfigDto>();
        public List<ServicePageData> Pages = new List<ServicePageData>();
        public List<MailMessageData> Mail = new List<MailMessageData>();
        public List<FreelanceJobData> FreelanceJobs = new List<FreelanceJobData>();
        public List<ShopItemConfigDto> ShopItems = new List<ShopItemConfigDto>();
    }

    public class ContentValidationReport
    {
        public bool LoadedFromExternalFile;
        public bool UsedFallback;
        public string SourcePath = string.Empty;
        public string ConfigName = string.Empty;
        public int AcceptedServers;
        public int AcceptedFragments;
        public int AcceptedPages;
        public int AcceptedMail;
        public int AcceptedJobs;
        public int AcceptedShopItems;
        public readonly List<string> Warnings = new List<string>();
        public readonly List<string> Errors = new List<string>();

        public string BuildLogText()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== L.A.R.P. CORP. CONFIG VALIDATION REPORT ===");
            sb.AppendLine($"ConfigName : {ConfigName}");
            sb.AppendLine($"Source     : {(LoadedFromExternalFile ? SourcePath : "Built-in Fallback")}");
            sb.AppendLine($"Fallback   : {(UsedFallback ? "YES (error recovery)" : "NO")}");
            sb.AppendLine($"Loaded     : Servers={AcceptedServers}, Fragments={AcceptedFragments}, Pages={AcceptedPages}, Mail={AcceptedMail}, Jobs={AcceptedJobs}, Shop={AcceptedShopItems}");
            sb.AppendLine($"Errors     : {Errors.Count} | Warnings: {Warnings.Count}");
            if (Errors.Count > 0)
            {
                sb.AppendLine("\n[ERRORS]");
                foreach (var e in Errors) sb.AppendLine(" - " + e);
            }
            if (Warnings.Count > 0)
            {
                sb.AppendLine("\n[WARNINGS / SANITIZED VALUES]");
                foreach (var w in Warnings) sb.AppendLine(" - " + w);
            }
            if (Errors.Count == 0 && Warnings.Count == 0)
            {
                sb.AppendLine("\n[OK] Configuration passed validation with 0 errors and 0 warnings.");
            }
            return sb.ToString();
        }
    }

    public class GameContentLoadResult
    {
        public GameBalanceConfig Balance = new GameBalanceConfig();
        public List<HackServerData> Servers = new List<HackServerData>();
        public List<KeyFragmentData> Fragments = new List<KeyFragmentData>();
        public List<ServicePageData> Pages = new List<ServicePageData>();
        public List<MailMessageData> Mail = new List<MailMessageData>();
        public List<FreelanceJobData> FreelanceJobs = new List<FreelanceJobData>();
        public List<ShopItemData> ShopItems = new List<ShopItemData>();
        public ContentValidationReport Report = new ContentValidationReport();
    }
}
