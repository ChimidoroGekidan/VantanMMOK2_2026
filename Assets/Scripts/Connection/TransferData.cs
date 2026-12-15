using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// プレイヤーをあるセッションから別のセッションへ転送するのに必要なデータ。
    /// ポータルに入ったときに RemotePortal が作り、ConnectionManager が保管し、行き先で GameManager が読む。
    /// </summary>
    public class TransferData
    {
        // 移動元（今いる場所）のセッション名とシーン名。戻ってくるときに使う
        public string             OriginSessionName;
        public string             OriginSceneName;
        // 持っていくプレイヤーの状態（レベル、HP など）
        public PlayerTransferData PlayerData;

        // 移動先のセッション名とシーン
        public string             TargetSessionName;
        public SceneRef           TargetScene;
        // 移動先で出てくるポータルの ID
        public string             TargetPortalId;
    }

    /// <summary>
    /// セッションを転送する間も引き継ぐ、プレイヤーの状態データ。
    /// </summary>
    public class PlayerTransferData
    {
        public int     Level;            // レベル
        public int     XP;               // 経験値
        public int     CurrentHealth;    // 今の HP
        public int     Coins;            // 所持コイン
        public int     SkillPoints;      // 未使用のスキルポイント
        public int     SkillRanksMask;   // 能力開放ノードのランク
        public int     BurnDurationRanks; // 枝ごとの累計強化回数
        public int     BurnDamageRanks;
        public int     FreezeDurationRanks;
        public int     ShatterDamageRanks;
        public int     LifestealPowerRanks;
        public int     BloodlustRanks;
        public float[] AbilityCooldowns; // 各アビリティのクールダウンの残り秒数
    }
}
