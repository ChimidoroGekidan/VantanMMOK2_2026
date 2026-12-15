namespace FusionCasualMMO
{
    using UnityEngine;

    /// <summary>
    /// アプリ全体の設定。起動時のコマンドライン引数から読み込む（主にバッチモードの負荷テスト用）。
    /// </summary>
    public static class ApplicationSettings
    {
        public static bool   IsBatchMode; // 画面なしのバッチモードで動いているか
        public static bool   HasSessionName;
        public static string SessionName; // 参加するセッション名（-sessionName）
        public static bool   HasPlayerNamePrefix;
        public static string PlayerNamePrefix; // プレイヤー名の先頭に付ける文字（-playerNamePrefix）
        public static bool   HasClients;
        public static bool   RunPlayerAI; // AI に操作させるか（-bot）
        public static int    Clients; // 同時に動かすクライアント数（-clients）
        public static bool   HasFrameRate;
        public static int    FrameRate; // フレームレートの上限（-fps）

        /// <summary>
        /// static コンストラクター：このクラスが初めて使われるときに1回だけ実行され、引数を読み込む。
        /// </summary>
        static ApplicationSettings()
        {
            IsBatchMode         = Application.isBatchMode;
            HasSessionName      = ApplicationUtility.GetCommandLineArgument("-sessionName", out SessionName);
            HasClients          = ApplicationUtility.GetCommandLineArgument("-clients", out Clients);
            HasFrameRate        = ApplicationUtility.GetCommandLineArgument("-fps", out FrameRate);
            RunPlayerAI         = ApplicationUtility.HasCommandLineArgument("-bot");
            HasPlayerNamePrefix = ApplicationUtility.GetCommandLineArgument("-playerNamePrefix", out PlayerNamePrefix);
        }
    }
}
