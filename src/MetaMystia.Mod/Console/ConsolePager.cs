#nullable enable
using System;

namespace MetaMystia.ConsoleSystem;

internal sealed class ConsolePager
{
    private Action<int>? _showPage;
    private Action? _showBoundary;
    private int _pages;
    private int _page;

    public bool IsOpen => _showPage != null;

    public void Open(int pages, Action<int> showPage, Action showBoundary)
    {
        _pages = pages;
        _page = 0;
        _showPage = showPage;
        _showBoundary = showBoundary;
    }

    public void Move(int direction)
    {
        if (_showPage == null) return;
        int next = _page + direction;
        if (next < 0 || next >= _pages) { _showBoundary?.Invoke(); return; }
        _page = next;
        _showPage(_page);
    }

    public void Reset()
    {
        _showPage = null;
        _showBoundary = null;
    }
}
