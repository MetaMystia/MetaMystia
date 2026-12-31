#nullable enable
using MetaMystia.ConsoleSystem;

static class ConsoleHistoryChecks
{
    public static void Run(Action<bool, string> check)
    {
        var history = new ConsoleHistory(3);
        history.Add("/mp");
        history.Previous("");
        check(history.IsBrowsing, "清除前可以浏览历史");

        history.Clear();
        check(history.Items.Count == 0 && !history.IsBrowsing && history.Previous("") == null,
            "清除历史后丢弃全部记录并退出浏览状态");
    }
}
