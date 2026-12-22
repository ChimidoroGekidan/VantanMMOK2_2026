using System;
using Fusion;

namespace FusionCasualMMO
{
    [PluginCodeExportSettings(PluginExportOptions.Export)]
    public enum SkillNodeId
    {
        Burning, BurnDuration, BurnDamage, Freezing, FreezeDuration,
        ShatterDamage, Lifesteal, LifestealPower, Bloodlust
    }

    [PluginCodeExportSettings(PluginExportOptions.Export)]
    public static class SkillTreeRules
    {
        public const int NodeCount = 9;
        public const int PointsPerRank = 1;
        public const int PointsPerLevel = 1;
        public static bool IsRoot(int i) => i == 0 || i == 3 || i == 6;
        public static int GetPrerequisiteIndex(int i) => IsRoot(i) ? -1 : (i / 3) * 3;
        public static int GetMaxRank(int i) => IsRoot(i) ? 1 : int.MaxValue;
        public static int GetStageNumber(int ranks)
        {
            long n = Math.Max(0, ranks);
            int stage = (int)Math.Sqrt(n + 1);
            return Math.Max(1, stage);
        }
        public static int GetStageRankCap(int stage) => Math.Max(1, stage) * 2 + 1;
        public static int GetCurrentStageRank(int ranks)
        {
            long stage = GetStageNumber(ranks);
            return (int)(Math.Max(0, ranks) - (stage * stage - 1));
        }
    }
}
