using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// Fusion プラグイン（サーバー側）で、ネットワークオブジェクトの最大移動速度をチェックするためのコンポーネント。
    /// </summary>
    // 目的：チート（速度改造）対策。サーバーが「この速さを超えて動いたらおかしい」と判定できるようにする。
    public class SpeedValidation : NetworkBehaviour
    {
        // PluginCodeExportSettings：この値をサーバープラグイン側にも書き出す
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float MaxSpeed = 20.0f; // 許される最大の移動速度（1秒あたりの距離）

        // 実際のチェック処理は Fusion プラグイン側のソリューションに実装されている。
    }
}
