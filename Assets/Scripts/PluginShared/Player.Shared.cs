namespace FusionCasualMMO
{
    /// <summary>
    /// Player クラスの一部のコードは、Unity のクライアントとカスタムプラグイン（サーバー側）とで共有されている。
    /// こうすることで、カスタムプラグインを使うかどうかにかかわらず、同じ動作になる。
    /// </summary>
    // partial：1つのクラスを複数のファイルに分けて書ける。残りは Components/Player.cs にある。
    public partial class Player
    {
        /// <summary>
        /// 経験値を加え、必要な量に達したらレベルを上げる。
        /// </summary>
        public void AddXP(int xp)
        {
            // カスタムプラグインを使う場合、経験値の獲得とレベルアップはプラグイン側で直接処理される。
            // [Networked] 属性で AllowPrediction を false にしているので、クライアント側ではこのプロパティは変更されない。
            _xp += xp;

            // 今のレベルで、次のレベルに必要な経験値を調べる
            var levelData = _progressData.GetLevelData(_level);
            if (_xp >= levelData.XP)
            {
                // レベルアップ
                // （必要な経験値ぶんを引き、余りは次のレベルに持ち越す）
                _xp -= levelData.XP;
                _level++;
                _skillPoints += SkillTreeRules.PointsPerRank;

                // レベルアップするとプレイヤーのHPが回復する
                Health.Heal(1000);
            }
        }

        /// <summary>
        /// 自分がとどめを刺したことが確定したときに呼ばれる（Health.RPC_ConfirmKill から）。
        /// </summary>
        public void OnKillConfirmed(Agent victim)
        {
            // 倒した相手が敵でなければ何もしない
            // （is not Enemy enemy：Enemy 型でなければ true。Enemy 型なら enemy という名前で使える）
            if (victim is not Enemy enemy)
                return;

            // 敵NPCを倒したときの報酬を処理する
            AddXP(enemy.KillXP);
        }

        /// <summary>Applies a skill purchase after validating points, rank limits, and prerequisites.</summary>
        [Fusion.PluginCodeExportSettings(Fusion.PluginExportOptions.Export)]
        public void TryUpgradeSkill(int skillIndex)
        {
            if (skillIndex < 0 || skillIndex >= SkillTreeRules.NodeCount)
                return;

            var skillId = (SkillNodeId)skillIndex;
            int currentRank = GetSkillRank(skillId);
            int prerequisiteIndex = SkillTreeRules.GetPrerequisiteIndex(skillIndex);

            if (_skillPoints < SkillTreeRules.PointsPerRank
                || currentRank >= SkillTreeRules.GetMaxRank(skillIndex)
                || (prerequisiteIndex >= 0 && GetSkillRank((SkillNodeId)prerequisiteIndex) == 0))
            {
                return;
            }

            if (SkillTreeRules.IsRoot(skillIndex))
            {
                int shift = skillIndex * 2;
                _skillRanksMask = (_skillRanksMask & ~(0x3 << shift)) | ((currentRank + 1) << shift);
            }
            else if (skillId == SkillNodeId.BurnDuration)
                _burnDurationRanks++;
            else if (skillId == SkillNodeId.BurnDamage)
                _burnDamageRanks++;
            else if (skillId == SkillNodeId.FreezeDuration)
                _freezeDurationRanks++;
            else if (skillId == SkillNodeId.ShatterDamage)
                _shatterDamageRanks++;
            else if (skillId == SkillNodeId.LifestealPower)
                _lifestealPowerRanks++;
            else if (skillId == SkillNodeId.Bloodlust)
                _bloodlustRanks++;

            _skillPoints -= SkillTreeRules.PointsPerRank;
            _skillTreeRevision++;
        }
    }
}
