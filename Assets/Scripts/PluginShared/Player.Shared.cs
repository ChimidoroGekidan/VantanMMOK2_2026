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
    }
}
