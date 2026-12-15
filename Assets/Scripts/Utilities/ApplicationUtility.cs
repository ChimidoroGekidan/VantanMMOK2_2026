namespace FusionCasualMMO
{
    using System;

    /// <summary>
    /// アプリケーションのコマンドライン引数を扱うためのユーティリティクラス。
    /// コマンドライン引数があるかを調べたり、いろいろな型で値を取り出したりするメソッドを提供する。
    /// </summary>
    public static class ApplicationUtility
    {
        /// <summary>
        /// 指定した名前の引数（例：-bot）があれば true。
        /// </summary>
        public static bool HasCommandLineArgument(string name)
        {
            // 起動時に渡された引数をすべて取得し、順番に調べる
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length; ++i)
            {
                if (arguments[i] == name)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 指定した名前の引数の、次の値を文字列で取り出す（例：-sessionName abc → "abc"）。
        /// </summary>
        public static bool GetCommandLineArgument(string name, out string argument)
        {
            // 起動時に渡された引数をすべて取得し、順番に調べる
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length; ++i)
            {
                if (arguments[i] == name && arguments.Length > (i + 1))
                {
                    argument = arguments[i + 1];
                    return true;
                }
            }

            argument = default;
            return false;
        }

        /// <summary>
        /// 指定した名前の引数の、次の値を整数で取り出す（例：-clients 10 → 10）。
        /// </summary>
        public static bool GetCommandLineArgument(string name, out int argument)
        {
            // 起動時に渡された引数をすべて取得し、順番に調べる
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length; ++i)
            {
                if (arguments[i] == name && arguments.Length > (i + 1) && int.TryParse(arguments[i + 1], out int parsedArgument) == true)
                {
                    argument = parsedArgument;
                    return true;
                }
            }

            argument = default;
            return false;
        }
    }
}
