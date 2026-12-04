#nullable enable
using System.Collections.Generic;

using MetaMystia.ConsoleSystem;

namespace MetaMystia.ConsoleSystem
{
    public readonly record struct Suggestion(string Label, string? Detail);
    public sealed record CompletionResult(int Start, List<Suggestion> Items, string? Usage);
}

static class ConsoleCompletionChecks
{
    public static void Run(Action<bool, string> check)
    {
        var completion = new CompletionEngine(text => text == "/"
            ? new CompletionResult(1, [new("help", null), new("mp", null)], null)
            : null);

        completion.Refresh("/");
        check(completion.CanNavigate(browsingHistory: false), "输入斜杠后方向键进入补全导航");
        check(completion.AcceptHighlighted(browsingHistory: false) == "/help ", "高亮候选可以直接填入输入框");

        completion.Refresh("/");
        completion.Move(1);
        check(completion.Selected == 1, "输入斜杠后方向键可以移动到下一候选");
        check(!completion.CanNavigate(browsingHistory: true), "浏览历史时方向键不选择补全");
        check(completion.AcceptHighlighted(browsingHistory: true) == null, "浏览历史时不能填入补全候选");
    }
}
