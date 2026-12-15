namespace FusionCasualMMO
{
    /// <summary>
    /// 文字列用の拡張メソッド集。
    /// </summary>
    public static class StringExtensions
    {
        /// <summary>
        /// 文字列が null でも空（""）でもなければ true を返す。
        /// 例：name.HasValue() と書ける。
        /// （@this：this は C# の予約語なので、変数名として使うために @ を付けている）
        /// </summary>
        public static bool HasValue(this string @this)
        {
            return string.IsNullOrEmpty(@this) == false;
        }
    }
}
