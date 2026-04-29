using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasScaler))]
public class FixedPixelCanvas : MonoBehaviour
{
    [SerializeField] private Vector2 fixedResolution = new Vector2(1334, 750);
    [SerializeField] private Color letterboxColor = Color.black;
    private CanvasScaler canvasScaler;
    private RectTransform contentRect;
    private Vector2 lastScreenSize;
    private Image letterboxImage;
    private Canvas contentCanvas;

    void Awake()
    {
        // 创建黑边背景
        CreateLetterboxBackground();

        // 初始化内容Canvas
        contentCanvas = GetComponent<Canvas>();
        canvasScaler = GetComponent<CanvasScaler>();
        contentRect = GetComponent<RectTransform>();

        // 强制设置Canvas属性
        contentCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        contentCanvas.sortingOrder = 0;

        // 关键设置：固定Canvas自身尺寸为目标分辨率
        contentRect.sizeDelta = fixedResolution;
        contentRect.anchorMin = new Vector2(0.5f, 0.5f);
        contentRect.anchorMax = new Vector2(0.5f, 0.5f);
        contentRect.pivot = new Vector2(0.5f, 0.5f);
        contentRect.anchoredPosition = Vector2.zero;

        // 配置缩放器
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        canvasScaler.referencePixelsPerUnit = 100;

        lastScreenSize = new Vector2(Screen.width, Screen.height);
    }

    private void CreateLetterboxBackground()
    {
        // 创建背景Canvas（确保在所有内容下方）
        GameObject bgCanvasObj = new GameObject("LetterboxBackground");
        Canvas bgCanvas = bgCanvasObj.AddComponent<Canvas>();
        bgCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        bgCanvas.sortingOrder = -100;

        // 创建全屏背景
        GameObject bgImageObj = new GameObject("Background");
        bgImageObj.transform.SetParent(bgCanvasObj.transform);
        letterboxImage = bgImageObj.AddComponent<Image>();
        letterboxImage.color = letterboxColor;

        // 背景铺满整个屏幕
        RectTransform bgRect = bgImageObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
    }

    void Update()
    {
        if (new Vector2(Screen.width, Screen.height) != lastScreenSize)
        {
            lastScreenSize = new Vector2(Screen.width, Screen.height);
            AdjustCanvasScale();
        }
    }

    private void AdjustCanvasScale()
    {
        float targetAspect = fixedResolution.x / fixedResolution.y;
        float screenAspect = (float)Screen.width / Screen.height;

        // 计算精确的缩放因子
        float scaleFactor = screenAspect >= targetAspect
            ? Screen.height / fixedResolution.y
            : Screen.width / fixedResolution.x;

        // 应用缩放
        canvasScaler.scaleFactor = scaleFactor;

        // 强制刷新布局
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
    }

    void Start()
    {
        AdjustCanvasScale();
    }
}
