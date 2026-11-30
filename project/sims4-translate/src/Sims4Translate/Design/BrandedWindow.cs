using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shell;

namespace Sims4Translate.Design;
public class BrandedWindow : Window
{
    public BrandedWindow()
    {
        WindowStyle = WindowStyle.None;
        SetResourceReference(StyleProperty, typeof(BrandedWindow));
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0), CornerRadius = new CornerRadius(12), UseAeroCaptionButtons = false });
        SourceInitialized += (_, _) => WindowTheme.Apply(this);
        StateChanged += (_, _) => UpdateChrome();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild("PART_TitleBar")is FrameworkElement bar)
            bar.MouseLeftButtonDown += (_, e) =>
            {
                if (e.ClickCount == 2)
                    ToggleMaximize();
                else if (e.LeftButton == MouseButtonState.Pressed)
                    DragMove();
            };
        Bind("PART_Minimize", () => WindowState = WindowState.Minimized);
        Bind("PART_Maximize", ToggleMaximize);
        Bind("PART_Close", Close);
        UpdateChrome();
    }

    void Bind(string name, Action action)
    {
        if (GetTemplateChild(name)is Button b)
            b.Click += (_, _) => action();
    }

    void ToggleMaximize()
    {
        if (ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip)
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    void UpdateChrome()
    {
        if (GetTemplateChild("PART_Frame")is Border frame)
            frame.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        if (GetTemplateChild("PART_Maximize")is Button max)
        {
            max.Content = WindowState == WindowState.Maximized ? "❐" : "□";
            max.Visibility = ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip ? Visibility.Visible : Visibility.Collapsed;
        }

        if (GetTemplateChild("PART_Minimize")is Button min)
            min.Visibility = ResizeMode == ResizeMode.NoResize ? Visibility.Collapsed : Visibility.Visible;
    }
}
