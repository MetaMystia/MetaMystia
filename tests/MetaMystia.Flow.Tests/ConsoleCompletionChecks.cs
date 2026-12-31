#nullable enable
using System.Collections.Generic;

using MetaMystia.ConsoleSystem;

namespace MetaMystia.ConsoleSystem
{
    public readonly record struct Suggestion(string Label, string? Detail, bool AppendSpace = true)
    {
        public string? InsertText { get; init; }
    }
    public sealed record CompletionResult(int Start, List<Suggestion> Items, string? Usage)
    {
        public bool SubmitWhenUnengaged { get; init; }
    }
}

static class ConsoleCompletionChecks
{
    public static void Run(Action<bool, string> check)
    {
        var completion = new CompletionEngine(text => text == "/"
            ? new CompletionResult(1, [new("help", null, false), new("mp", null, true)], null)
            : null);

        completion.Refresh("/");
        check(completion.CanNavigate(browsingHistory: false), "输入斜杠后方向键进入补全导航");
        check(completion.AcceptHighlighted(browsingHistory: false) == "/help", "无后续内容的命令不补空格");

        completion.Refresh("/");
        completion.Move(1);
        check(completion.Selected == 1, "输入斜杠后方向键可以移动到下一候选");
        check(!completion.CanNavigate(browsingHistory: true), "浏览历史时方向键不选择补全");
        check(completion.AcceptHighlighted(browsingHistory: true) == null, "浏览历史时不能填入补全候选");
        check(completion.AcceptHighlighted(browsingHistory: false) == "/mp ", "需要后续输入的命令补空格");

        var terminal = new CompletionEngine(text => text switch
        {
            "/mp " => new CompletionResult(4, [new("start", null, true), new("play", null, false)], null),
            _ => null
        });
        terminal.Refresh("/mp ");
        terminal.Move(1);
        check(terminal.Cycle(reverse: false) == "/mp play", "Tab 可轮换到叶子命令");
        check(terminal.AcceptHighlighted(browsingHistory: false) == "/mp play", "确认已应用的叶子命令");
        check(!terminal.HasItems, "确认已应用的叶子命令后关闭补全");

        var exact = CompletionFilter.Apply([new("play", null, false), new("maxplayers", null, true)], "play");
        check(exact.Count == 0, "精确命令匹配时不再显示包含匹配");
    }
}
