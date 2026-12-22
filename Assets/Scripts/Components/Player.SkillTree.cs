using Fusion;

namespace FusionCasualMMO
{
    public sealed partial class Player
    {
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _skillPoints { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _skillRanksMask { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _skillTreeRevision { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _burnDurationRanks { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _burnDamageRanks { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _freezeDurationRanks { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _shatterDamageRanks { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _lifestealPowerRanks { get; set; }
        [Networked(PluginAuthority = true, AllowPrediction = false), PluginCodeExportSettings(PluginExportOptions.Export)]
        private int _bloodlustRanks { get; set; }

        public int SkillPoints => _skillPoints;
        public int SkillTreeRevision => _skillTreeRevision;

        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public int GetSkillRank(SkillNodeId id)
        {
            switch (id)
            {
                case SkillNodeId.Burning: return _skillRanksMask & 1;
                case SkillNodeId.Freezing: return (_skillRanksMask >> 1) & 1;
                case SkillNodeId.Lifesteal: return (_skillRanksMask >> 2) & 1;
                case SkillNodeId.BurnDuration: return _burnDurationRanks;
                case SkillNodeId.BurnDamage: return _burnDamageRanks;
                case SkillNodeId.FreezeDuration: return _freezeDurationRanks;
                case SkillNodeId.ShatterDamage: return _shatterDamageRanks;
                case SkillNodeId.LifestealPower: return _lifestealPowerRanks;
                case SkillNodeId.Bloodlust: return _bloodlustRanks;
                default: return 0;
            }
        }

        public void RequestSkillUpgrade(SkillNodeId id)
        {
            if (HasPlayerData && HasStateAuthority)
                RPC_UpgradeSkill((int)id);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.StateAuthority, InvokeLocalMode = RpcInvokeLocalMode.ForwardToPlugin)]
        private void RPC_UpgradeSkill(int index)
        {
            TryUpgradeSkill(index);
        }
    }
}
