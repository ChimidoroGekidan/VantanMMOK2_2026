using System;

namespace FusionCasualMMO
{
    /// <summary>Stable ids for the elemental skill-tree nodes.</summary>
    [Fusion.PluginCodeExportSettings(Fusion.PluginExportOptions.Export)]
    public enum SkillNodeId
    {
        Burning = 0,
        BurnDuration = 1,
        BurnDamage = 2,
        Freezing = 3,
        FreezeDuration = 4,
        ShatterDamage = 5,
        Lifesteal = 6,
        LifestealPower = 7,
        Bloodlust = 8,
    }

    /// <summary>Rules shared by the client and Fusion server plugin.</summary>
    [Fusion.PluginCodeExportSettings(Fusion.PluginExportOptions.Export)]
    public static class SkillTreeRules
    {
        public const int NodeCount = 9;
        public const int RootMaxRank = 1;
        public const int UpgradeMaxRank = 3;
        public const int PointsPerRank = 1;

        public static int GetMaxRank(int skillIndex)
        {
            return IsRoot(skillIndex)
                ? RootMaxRank
                : int.MaxValue;
        }

        public static bool IsRoot(int skillIndex)
        {
            return skillIndex == (int)SkillNodeId.Burning
                || skillIndex == (int)SkillNodeId.Freezing
                || skillIndex == (int)SkillNodeId.Lifesteal;
        }

        public static int GetPrerequisiteIndex(int skillIndex)
        {
            if (skillIndex == (int)SkillNodeId.BurnDuration || skillIndex == (int)SkillNodeId.BurnDamage)
                return (int)SkillNodeId.Burning;
            if (skillIndex == (int)SkillNodeId.FreezeDuration || skillIndex == (int)SkillNodeId.ShatterDamage)
                return (int)SkillNodeId.Freezing;
            if (skillIndex == (int)SkillNodeId.LifestealPower || skillIndex == (int)SkillNodeId.Bloodlust)
                return (int)SkillNodeId.Lifesteal;
            return -1;
        }

        public static int GetStageNumber(int totalRanks)
        {
            long ranks = Math.Max(0L, totalRanks);
            int stage = (int)Math.Sqrt(ranks + 1L);
            while (GetRanksRequiredBeforeStage(stage + 1) <= ranks)
                stage++;
            while (stage > 1 && GetRanksRequiredBeforeStage(stage) > ranks)
                stage--;
            return Math.Max(1, stage);
        }

        public static int GetStageRankCap(int stage)
        {
            return Math.Max(1, UpgradeMaxRank + (stage - 1) * 2);
        }

        public static long GetRanksRequiredBeforeStage(int stage)
        {
            if (stage <= 1)
                return 0L;

            return (long)stage * stage - 1L;
        }

        public static int GetCurrentStageRank(int totalRanks)
        {
            int stage = GetStageNumber(totalRanks);
            long ranks = Math.Max(0L, totalRanks) - GetRanksRequiredBeforeStage(stage);
            return (int)Math.Max(0L, Math.Min(int.MaxValue, ranks));
        }

        public static long GetWeightedRanks(int totalRanks)
        {
            int stage = GetStageNumber(totalRanks);
            long completedStages = stage - 1L;
            long completedWeight = completedStages * (completedStages + 1L) * (4L * completedStages + 5L) / 6L;
            int currentStageRanks = GetCurrentStageRank(totalRanks);
            return completedWeight + (long)stage * currentStageRanks;
        }
    }
}
