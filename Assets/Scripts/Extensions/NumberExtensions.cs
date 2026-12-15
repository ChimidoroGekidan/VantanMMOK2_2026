namespace FusionCasualMMO
{
    /// <summary>
    /// 整数の「ビット」を読み書きする拡張メソッド集。
    /// 1つの数値の各ビット（0 か 1）を、それぞれ別の bool として使うために使う（例：Blackboard のフラグ）。
    /// </summary>
    public static class NumberExtensions
    {
        /// <summary>
        /// byte の bit 番目が 1 なら true を返す。
        /// </summary>
        public static bool IsBitSet(this byte flags, int bit)
        {
            // 1 << bit：bit 番目だけが 1 の数を作る（例：bit=2 → 0b100）。
            // & でその桁だけを取り出し、1 になっているか比べる
            return (flags & (1 << bit)) == (1 << bit);
        }

        /// <summary>
        /// byte の bit 番目を value（true＝1 / false＝0）にする。
        /// ref this：呼び出し元の変数そのものを書き換えられる拡張メソッド。
        /// </summary>
        public static byte SetBit(ref this byte flags, int bit, bool value)
        {
            // 1 にする：| （OR）でその桁を立てる
            if (value == true)
                return flags |= (byte)(1 << bit);

            // 0 にする：~ でその桁だけ 0 の数を作り、& （AND）でその桁を消す
            // unchecked：byte に収まらない部分を切り捨てても、エラーにしない
            return flags &= unchecked((byte)~(1 << bit));
        }

        /// <summary>
        /// int の bit 番目が 1 なら true を返す（byte 版と同じ考え方）。
        /// </summary>
        public static bool IsBitSet(this int flags, int bit)
        {
            return (flags & (1 << bit)) == (1 << bit);
        }

        /// <summary>
        /// int の bit 番目を value にする（byte 版と同じ考え方）。
        /// </summary>
        public static int SetBit(ref this int flags, int bit, bool value)
        {
            if (value == true)
                return flags |= 1 << bit;

            return flags &= ~(1 << bit);
        }
    }
}
