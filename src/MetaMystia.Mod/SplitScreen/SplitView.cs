using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.U2D;

using Common.UI;
using DEYU.AdpUISystem.Managers;

namespace MetaMystia.SplitScreen;

/// <summary>
/// 半屏窗口的画面。游戏固定按 16:9 画框显示，窄窗口上下是黑边；
/// 白天自由活动时改为填满窗口：世界相机按窗口比例取景，HUD 的贴边元素移到窗口边缘。
/// 面板仍是原版的居中布局。剧情镜头按 16:9 设计；营业的 HUD 是一圈完整的边框，且需要一眼看到所有桌位，两者都保持画框。
/// </summary>
public static class SplitView
{
    private const float FrameWidth = 1280f, FrameHeight = 720f, PixelsPerUnit = 48f;
    // 参考高度越大视野越高、角色越小。1080p 半屏时正好按原始像素显示。
    private const int MaxViewHeight = 1080;

    private static readonly List<Action> restore = [];
    private static PixelPerfectCamera camera;
    private static (int Width, int Height) applied;

    public static void Update()
    {
        bool fill = (SplitHost.Active || SplitGuest.Active) && GameFlow.CharactersReady && !GameFlow.InStory
            && GameFlow.LocalScene == Scene.DayScene
            && Screen.width * FrameHeight < Screen.height * FrameWidth;
        if (fill && camera != null && applied == (Screen.width, Screen.height)) return;
        if (applied != default) Restore();
        if (fill) Apply();
    }

    private static void Apply()
    {
        applied = (Screen.width, Screen.height);
        float aspect = (float)Screen.width / Screen.height;
        int viewHeight = Math.Min(Screen.height, MaxViewHeight);

        camera = Camera.main.GetComponent<PixelPerfectCamera>();
        var pixelCamera = camera;
        camera.refResolutionY = viewHeight;
        camera.refResolutionX = Mathf.FloorToInt(viewHeight * aspect);
        restore.Add(() =>
        {
            if (pixelCamera == null) return;
            pixelCamera.refResolutionX = (int)FrameWidth;
            pixelCamera.refResolutionY = (int)FrameHeight;
        });

        var virtualCamera = DayScene.SceneManager.Instance.virtualCamera;
        float size = virtualCamera.m_Lens.OrthographicSize;
        SetSize(viewHeight / 2f / PixelsPerUnit);
        restore.Add(() => { if (virtualCamera != null) SetSize(size); });

        var frame = AdpUIPanelManager.Instance.transform.Find("RootCanvas/MainWindow");
        foreach (var name in new[] { "UpperBorder", "BottomBorder" }) Hide(frame.Find(name).gameObject);

        foreach (var canvas in UnityEngine.Object.FindObjectsOfType<Canvas>())
            if (canvas.name == "Canvas" && canvas.transform.Find("MainWindow") is { } window) ExpandHud(window.Cast<RectTransform>());
        Log.Info($"Split view {Screen.width}x{Screen.height}, view height {viewHeight}");

        void SetSize(float value)
        {
            var lens = virtualCamera.m_Lens;
            lens.OrthographicSize = value;
            virtualCamera.m_Lens = lens;
        }
    }

    /// <summary>HUD 根容器撑满画布；其中锚点在中心的元素按原来贴着画框的哪条边移动。</summary>
    private static void ExpandHud(RectTransform root)
    {
        // 画布按宽度缩放。此时画布尺寸可能还没有随窗口更新，直接由窗口比例计算。
        float extra = (FrameWidth * Screen.height / Screen.width - FrameHeight) / 2f;
        root.sizeDelta = new(FrameWidth, FrameHeight + extra * 2);
        restore.Add(() => { if (root != null) root.sizeDelta = new(FrameWidth, FrameHeight); });
        for (int i = 0; i < root.childCount; i++)
        {
            var child = root.GetChild(i).Cast<RectTransform>();
            if (child.name == "CinematicEffect") { Hide(child.gameObject); continue; }
            if (child.anchorMin.y != 0.5f || child.anchorMax.y != 0.5f) continue;
            float bottom = child.anchoredPosition.y - child.rect.height * child.pivot.y;
            bool top = bottom + child.rect.height > FrameHeight / 2 - 40, low = bottom < -FrameHeight / 2 + 40;
            if (top == low) continue;
            var shift = new Vector2(0, top ? extra : -extra);
            child.anchoredPosition += shift;
            restore.Add(() => { if (child != null) child.anchoredPosition -= shift; });
        }
    }

    private static void Hide(GameObject target)
    {
        target.SetActive(false);
        restore.Add(() => { if (target != null) target.SetActive(true); });
    }

    private static void Restore()
    {
        foreach (var action in restore) action();
        restore.Clear();
        applied = default;
        camera = null;
    }
}
