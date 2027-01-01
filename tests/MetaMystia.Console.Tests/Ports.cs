using System.CommandLine;
using System.CommandLine.Completions;

namespace MetaMystia
{
    internal static class Log { internal static void Error(string message) { } }
}

namespace MetaMystia.UI
{
    internal enum Language { English }
    internal static class L10n { internal static Language Language => Language.English; }
    internal enum TextId
    {
        ConsoleUnknownCommand, HelpHeader, ConsoleHelpHint, ConsoleUsage, ConsoleErrUnrecognized,
        ConsoleErrInvalidValue, ConsoleErrMissingArgument, ConsoleErrMissingSubcommand,
        ConsoleErrExtraArgument, ConsoleErrBadFormat
    }
    internal static class TextExtensions { internal static string Get(this TextId id, params object[] args) => id.ToString(); }
}

namespace MetaMystia.ConsoleSystem.Commands
{
    internal static class GeneralCommands
    {
        internal static void Register(RootCommand root)
        {
            var state = new Argument<string>("state", () => "") { Arity = ArgumentArity.ZeroOrOne }
                .AddCompletions("on", "off");
            var toggle = new Command("toggle") { state };
            toggle.SetHandler(() => { });
            root.AddCommand(toggle);

            var multiplier = new Argument<string>("multiplier", () => "") { Arity = ArgumentArity.ZeroOrOne }
                .AddCompletions("reset", "1", "2");
            var speed = new Command("speed") { multiplier };
            speed.SetHandler(() => { });
            root.AddCommand(speed);

            var first = new Argument<string>("first").AddCompletions(
                (CompletionContext _) => [new CompletionItem("one", detail: "first"), new CompletionItem("two")]);
            var pair = new Command("pair") { first, new Argument<string>("second") };
            pair.SetHandler(() => { });
            root.AddCommand(pair);

            var item = new Argument<string>("item").AddCompletions(
                (CompletionContext _) => [new CompletionItem("Tea", insertText: "beverage 5", detail: "beverage 5")]);
            var catalog = new Command("catalog") { item };
            catalog.SetHandler(() => { });
            root.AddCommand(catalog);

            var number = new Command("number") { new Argument<int>("value") };
            number.SetHandler(() => { });
            root.AddCommand(number);

            var mp = new Command("mp");
            var play = new Command("play");
            play.SetHandler(() => { });
            mp.AddCommand(play);
            root.AddCommand(mp);
        }
    }
    internal static class GetCommands { internal static void Register(RootCommand root) { } }
    internal static class MpCommands { internal static void Register(RootCommand root) { } }
    internal static class SplitCommands { internal static void Register(RootCommand root) { } }
    internal static class SkinCommands { internal static void Register(RootCommand root) { } }
    internal static class DebugCommands { internal static void Register(RootCommand root) { } }
    internal static class LinkCommands { internal static void Register(RootCommand root) { } }
    internal static class ResourceExCommands { internal static void Register(RootCommand root) { } }
    internal static class LiveCommands { internal static void Register(RootCommand root) { } }
    internal static class EmoteCommands { internal static void Register(RootCommand root) { } }
    internal static class CheatCommands { internal static void Register(RootCommand root) { } }
}
