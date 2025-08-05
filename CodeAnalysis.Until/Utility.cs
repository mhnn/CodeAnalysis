using Spectre.Console;

namespace CodeAnalysis.Until
{
    public class Utility
    {
        /// <summary>
        /// 渲染进度条
        /// </summary>
        /// <param name="current">当前进度</param>
        /// <param name="total">总进度</param>
        /// <param name="operation">当前操作说明</param>
        /// <param name="line">渲染到的行</param>
        public static void DisplayProgress(int current, int total, string operation, int line = 0)
        {
            Console.CursorVisible = false;
            double progress = (double)(current + 1) / total;
            int barWidth = 20;
            int pos = (int)(barWidth * progress);
            string progressBar = new string('▉', pos) + new string(' ', barWidth - pos);

            // 保存当前光标位置
            var (left, top) = Console.GetCursorPosition();

            // 移动光标到指定行
            Console.SetCursorPosition(0, top - line);
            Console.Write(new string(' ', Console.WindowWidth));
            Console.Write($"\r[{progressBar}] {current + 1}/{total} ({progress:P0}) - {operation}");
            
            // 还原光标位置
            Console.SetCursorPosition(left, top);

            if (current + 1 == total)
            {
                Console.CursorVisible = true;
            }
        }

        /// <summary>
        /// 输出异常信息
        /// </summary>
        /// <param name="ex">异常</param>
        public static void DisplayException(Exception ex)
        {
            AnsiConsole.WriteException(ex);
        }
    }
}
