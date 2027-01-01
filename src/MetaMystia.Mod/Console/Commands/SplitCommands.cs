using System;
using System.CommandLine;
using System.Linq;

using MetaMystia.SplitScreen;
using MetaMystia.UI;

namespace MetaMystia.ConsoleSystem.Commands;

public static class SplitCommands
{
    public static void Register(RootCommand root)
    {
        var split = new Command("split", TextId.CmdDescSplit.Get());
        var start = new Command("start", TextId.SplitDescStart.Get());
        start.SetHandler(() => SplitHost.Start(copy: false));
        split.AddCommand(start);
        var copy = new Command("copy", TextId.SplitDescCopy.Get());
        copy.SetHandler(() => SplitHost.Start(copy: true));
        split.AddCommand(copy);
        var stop = new Command("stop", TextId.SplitDescStop.Get());
        stop.SetHandler(SplitHost.Stop);
        split.AddCommand(stop);
        var swap = new Command("swap", TextId.SplitDescSwap.Get());
        swap.SetHandler(SplitHost.Swap);
        split.AddCommand(swap);
        var input = new Command("input", TextId.SplitDescInput.Get());
        var mode = new Argument<string>("mode").FromAmong(Enum.GetNames<SplitInputMode>().Select(n => n.ToLowerInvariant()).ToArray());
        input.AddArgument(mode);
        input.SetHandler(ctx => SplitInput.Mode = Enum.Parse<SplitInputMode>(ctx.ParseResult.GetValueForArgument(mode), true));
        split.AddCommand(input);
        root.AddCommand(split);
    }
}
