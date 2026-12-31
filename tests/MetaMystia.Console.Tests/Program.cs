using MetaMystia.ConsoleSystem;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

var root = CommandRegistry.Complete("/toggle");
Check(root != null && root.Start == 7 && root.Items.Select(x => x.Label).OrderBy(x => x).SequenceEqual([" off", " on"]),
    "精确命令提供可选参数补全");
Check(root!.Items.All(x => !x.AppendSpace), "末尾参数补全不追加空格");
Check(CommandRegistry.CanExecuteWithoutArguments("/toggle"), "未选择候选时可执行可选参数命令");
Check(CommandRegistry.CanExecuteWithoutArguments("/toggle "), "末尾空格不影响默认执行");
Check(!CommandRegistry.CanExecuteWithoutArguments("/toggle on"), "带参数的命令不视为默认执行");
Check(!CommandRegistry.CanExecuteWithoutArguments("/pair"), "必填参数命令不能默认执行");
Check(CommandRegistry.Complete("/toggle on") == null, "已输入末尾候选时关闭补全");
Check(CommandRegistry.Complete("/toggle on ") == null, "末尾空格不重新打开补全");
var pair = CommandRegistry.Complete("/pair ");
Check(pair != null && pair.Items.All(x => x.AppendSpace), "后有参数时补全追加空格");
Check(pair!.Items.Any(x => x.Label == "one" && x.Detail == "first"), "显示候选项说明");
Check(CommandRegistry.Complete("/mp play ") == null, "无参数叶子命令末尾不显示补全");
Check(CommandRegistry.Complete("/number 42") == null, "已输入有效数值后关闭补全");
Check(CommandRegistry.Complete("/number nope") != null, "无效参数保留用法提示");
Check(CommandRegistry.Complete("/speed 4.3") == null, "自定义末尾参数不保留补全面板");
var engine = new CompletionEngine(CommandRegistry.Complete);
engine.Refresh("/toggle");
Check(engine.AcceptHighlighted(false) == "/toggle off", "确认可选参数时不追加空格");
Check(!engine.IsVisible, "确认末尾参数后关闭补全");
engine.Refresh("/catalog ");
Check(engine.Items.Single().Label == "Tea", "候选显示名称");
Check(engine.AcceptHighlighted(false) == "/catalog beverage 5", "确认候选时填入指定内容");
engine.Refresh("/catalog Tea");
Check(engine.Items.Count == 1 && engine.AcceptHighlighted(false) == "/catalog beverage 5", "名称完整时仍可填入不同的候选内容");
engine.Refresh("/catalog ");
Check(engine.Cycle(false) == "/catalog beverage 5", "Tab 填入指定内容");
var duplicates = CompletionFilter.Apply([new("Tea", "beverage 5") { InsertText = "beverage 5" },
    new("Tea", "food 6") { InsertText = "food 6" }], "Tea");
Check(duplicates.Count == 2, "不同填入内容的同名候选分别保留");
var cases = CompletionFilter.Apply([new("name", null) { InsertText = "Path/A" },
    new("NAME", null) { InsertText = "Path/a" }], "name");
Check(cases.Count == 2, "填入内容按大小写区分");
var optional = new CompletionEngine(_ => new CompletionResult(0, [new("10", null)], null) { SubmitWhenUnengaged = true });
optional.Refresh("test");
Check(optional.SubmitWhenUnengaged && !optional.IsEngaged, "补全可允许直接提交");
optional.Move(1);
Check(optional.IsEngaged, "选择候选后回车用于补全");
optional.Reset();
Check(!optional.SubmitWhenUnengaged, "重置清除提交状态");
var shown = new List<int>();
int boundaries = 0;
var pager = new ConsolePager();
pager.Open(2, shown.Add, () => boundaries++);
pager.Move(-1);
pager.Move(1);
pager.Move(1);
Check(shown.SequenceEqual([1]) && boundaries == 2, "翻页与边界提示");
pager.Reset();
pager.Move(-1);
Check(!pager.IsOpen && shown.Count == 1 && boundaries == 2, "退出后停止翻页");
Console.WriteLine("ALL PASS (console completion)");
