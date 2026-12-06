using System;
using LocalizationSupport;
using SaveSystem;
using UnityEngine;

namespace MenuTree
{
    [DisallowMultipleComponent]
    public sealed class MenuDisplaySettings : MonoBehaviour
    {
        private static readonly Vector2Int DefaultWindowSize = new(1280, 720);
        private static readonly Vector2Int WindowFrameAllowance = new(24, 48);

        [SerializeField] private MenuLocalSettings localSettings;
        [SerializeField] private MenuNode windowed;
        [SerializeField] private MenuNode borderless;
        [SerializeField] private WindowSizeChoice[] windowSizes;

        private LocalSettingsService settingsService;
        private bool restoringSize;

        private void Start()
        {
            if (localSettings == null || windowed == null || borderless == null ||
                windowSizes == null)
                return;

            windowSizes = Array.FindAll(windowSizes, choice => choice?.node != null && choice.size.x > 0 && choice.size.y > 0);
            Array.Sort(windowSizes, (first, second) => first.size.x.CompareTo(second.size.x));
            settingsService = localSettings.Settings;

            windowed.TooltipTitleProvider = () => GameLocalization.GetMainMenu("mainMenu.display.windowed", "Windowed");
            borderless.TooltipTitleProvider = () => GameLocalization.GetMainMenu("mainMenu.display.borderless", "Borderless");
            foreach (WindowSizeChoice choice in windowSizes)
            {
                choice.node.AdditionalAllocationCondition = () =>
                    windowed.IsAllocated && (choice == windowSizes[0] || Fits(choice.size, GetAvailableWindowSize()));
                choice.node.TooltipTitleProvider = () => FormatWindowSize(choice);
            }

            LocalSettingsSaveData saved = settingsService.Current;
            (saved.fullscreen ? borderless : windowed).Allocate();
            WindowSizeChoice selectedSize = RestoreWindowSize();
            ApplyDisplay(saved.fullscreen, selectedSize);

            windowed.OnAllocatedChanged += OnDisplayModeChanged;
            borderless.OnAllocatedChanged += OnDisplayModeChanged;
            foreach (WindowSizeChoice choice in windowSizes)
                choice.node.OnAllocatedChanged += OnWindowSizeChanged;
        }

        private void OnDestroy()
        {
            if (settingsService == null)
                return;

            windowed.OnAllocatedChanged -= OnDisplayModeChanged;
            borderless.OnAllocatedChanged -= OnDisplayModeChanged;
            windowed.TooltipTitleProvider = null;
            borderless.TooltipTitleProvider = null;
            foreach (WindowSizeChoice choice in windowSizes)
            {
                choice.node.OnAllocatedChanged -= OnWindowSizeChanged;
                choice.node.AdditionalAllocationCondition = null;
                choice.node.TooltipTitleProvider = null;
            }
        }

        private void OnDisplayModeChanged(MenuNode node)
        {
            if (!node.IsAllocated || !isActiveAndEnabled)
                return;

            bool fullscreen = node == borderless;
            WindowSizeChoice selectedSize = RestoreWindowSize();
            settingsService.Current.fullscreen = fullscreen;
            ApplyDisplay(fullscreen, selectedSize);
            SaveSettings();
        }

        private void OnWindowSizeChanged(MenuNode node)
        {
            if (restoringSize || !node.IsAllocated || !windowed.IsAllocated || !isActiveAndEnabled)
                return;

            WindowSizeChoice selectedSize = Array.Find(windowSizes, choice => choice.node == node);
            settingsService.Current.resolutionWidth = selectedSize.size.x;
            settingsService.Current.resolutionHeight = selectedSize.size.y;
            ApplyDisplay(false, selectedSize);
            SaveSettings();
        }

        private WindowSizeChoice RestoreWindowSize()
        {
            if (!windowed.IsAllocated)
            {
                foreach (WindowSizeChoice choice in windowSizes)
                    choice.node.SetAllocatedFromController(false);

                return null;
            }

            if (windowSizes.Length == 0)
                return null;

            Vector2Int available = GetAvailableWindowSize();
            LocalSettingsSaveData saved = settingsService.Current;
            Vector2Int preferred = saved.resolutionWidth > 0 && saved.resolutionHeight > 0
                ? new Vector2Int(saved.resolutionWidth, saved.resolutionHeight)
                : DefaultWindowSize;

            WindowSizeChoice selected = windowSizes[0];
            foreach (WindowSizeChoice choice in windowSizes)
            {
                if (choice.size.x > selected.size.x && Fits(choice.size, available) && Fits(choice.size, preferred))
                    selected = choice;
            }

            restoringSize = true;
            try
            {
                selected.node.Allocate();
            }
            finally
            {
                restoringSize = false;
            }

            return selected;
        }

        private string FormatWindowSize(WindowSizeChoice choice)
        {
            Vector2Int size = choice == windowSizes[0]
                ? FitInside(choice.size, GetAvailableWindowSize())
                : choice.size;
            return $"{size.x}×{size.y}";
        }

        private static void ApplyDisplay(bool fullscreen, WindowSizeChoice selectedSize)
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer)
                return;

            if (fullscreen)
            {
                DisplayInfo display = Screen.mainWindowDisplayInfo;
                int width = display.width > 0 ? display.width : Screen.currentResolution.width;
                int height = display.height > 0 ? display.height : Screen.currentResolution.height;
                Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Vector2Int size = FitInside(selectedSize?.size ?? DefaultWindowSize, GetAvailableWindowSize());
                Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
            }
        }

        private static Vector2Int GetAvailableWindowSize()
        {
            DisplayInfo display = Screen.mainWindowDisplayInfo;
            Vector2Int size = display.workArea.size;
            if (size.x <= 0 || size.y <= 0)
                size = new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);

            return Vector2Int.Max(new Vector2Int(1, 1), size - WindowFrameAllowance);
        }

        private static bool Fits(Vector2Int size, Vector2Int available) =>
            size.x <= available.x && size.y <= available.y;

        private static Vector2Int FitInside(Vector2Int size, Vector2Int available)
        {
            float scale = Mathf.Min(1f, (float)available.x / size.x, (float)available.y / size.y);
            return new Vector2Int(Mathf.Max(1, Mathf.FloorToInt(size.x * scale)), Mathf.Max(1, Mathf.FloorToInt(size.y * scale)));
        }

        private void SaveSettings()
        {
            try
            {
                settingsService.Save();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not save display settings: {exception.Message}", this);
            }
        }

        [Serializable]
        private sealed class WindowSizeChoice
        {
            public MenuNode node;
            public Vector2Int size;
        }
    }
}
