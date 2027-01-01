using System;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace MetaMystia.SplitScreen;

public enum InputPacketKind { Keyboard, Gamepad, Release }

/// <summary>一次原始状态事件的内容，格式由设备布局决定。</summary>
[StructLayout(LayoutKind.Sequential)]
public unsafe struct InputPacket
{
    public const int MaxSize = 120;
    public InputPacketKind Kind;
    public int Size;
    public fixed byte Data[MaxSize];
}

/// <summary>两个进程共享的状态。每个字段只有一方写入。</summary>
[StructLayout(LayoutKind.Sequential)]
public unsafe struct SplitState
{
    // 1P 写入
    public long HostWindow;
    public int X, Y, Width, Height;
    public int Minimized;
    public int RaiseSequence;
    public int Quit;
    public int GamepadSequence;
    public fixed byte GamepadLayout[SplitLink.LayoutSize];
    public uint InputHead;
    // 2P 写入
    public long GuestWindow;
    public int GuestScene;
    public uint InputTail;
}

/// <summary>1P 与 2P 进程之间的共享内存。输入用环形缓冲逐个传事件，2P 掉帧时短按也不会丢失。</summary>
public sealed unsafe class SplitLink : IDisposable
{
    public const int LayoutSize = 96;
    private const int RingSize = 256;
    private const string Variable = "METAMYSTIA_SPLIT";

    private readonly MemoryMappedFile file;
    private readonly MemoryMappedViewAccessor view;
    private readonly byte* memory;

    public ref SplitState State => ref *(SplitState*)memory;
    private InputPacket* Ring => (InputPacket*)(memory + sizeof(SplitState));

    private SplitLink(MemoryMappedFile file)
    {
        this.file = file;
        view = file.CreateViewAccessor();
        view.SafeMemoryMappedViewHandle.AcquirePointer(ref memory);
    }

    public static SplitLink Create(string name) =>
        new(MemoryMappedFile.CreateNew(name, sizeof(SplitState) + sizeof(InputPacket) * RingSize));

    public static SplitLink Open(string name) => new(MemoryMappedFile.OpenExisting(name));

    public string GamepadLayout
    {
        get { fixed (byte* text = State.GamepadLayout) return Marshal.PtrToStringUTF8((IntPtr)text); }
        set
        {
            var bytes = Encoding.UTF8.GetBytes(value);
            fixed (byte* text = State.GamepadLayout)
            {
                new Span<byte>(text, LayoutSize).Clear();
                bytes.AsSpan(0, Math.Min(bytes.Length, LayoutSize - 1)).CopyTo(new Span<byte>(text, LayoutSize));
            }
            Volatile.Write(ref State.GamepadSequence, State.GamepadSequence + 1);
        }
    }

    public void Push(InputPacketKind kind, ReadOnlySpan<byte> data)
    {
        if (data.Length > InputPacket.MaxSize) return;
        // 2P 仍在启动或卡住时丢弃新事件，不覆盖尚未读取的内容。
        if (State.InputHead - Volatile.Read(ref State.InputTail) >= RingSize) return;
        var packet = Ring + State.InputHead % RingSize;
        packet->Kind = kind;
        packet->Size = data.Length;
        data.CopyTo(new Span<byte>(packet->Data, InputPacket.MaxSize));
        Volatile.Write(ref State.InputHead, State.InputHead + 1);
    }

    public bool TryPull(out InputPacket packet)
    {
        packet = default;
        if (Volatile.Read(ref State.InputHead) == State.InputTail) return false;
        packet = Ring[State.InputTail % RingSize];
        Volatile.Write(ref State.InputTail, State.InputTail + 1);
        return true;
    }

    public void Dispose()
    {
        view.SafeMemoryMappedViewHandle.ReleasePointer();
        view.Dispose();
        file.Dispose();
    }

    /// <summary>1P 传给 2P 的启动参数，经环境变量传递。</summary>
    public readonly record struct Launch(string LinkName, int HostProcess, int Port, string PlayerName)
    {
        public static Launch? Read()
        {
            var parts = Environment.GetEnvironmentVariable(Variable)?.Split('|', 4);
            return parts?.Length == 4 ? new Launch(parts[0], int.Parse(parts[1]), int.Parse(parts[2]), parts[3]) : null;
        }

        public void Write(System.Collections.Generic.IDictionary<string, string> environment) =>
            environment[Variable] = string.Join('|', LinkName, HostProcess, Port, PlayerName);
    }
}
