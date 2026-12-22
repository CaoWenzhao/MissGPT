using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Lilac
{
    internal sealed class UpdateWindow : Window
    {
        private readonly TextBlock heading;
        private readonly TextBlock notes;
        private readonly Button action;
        private readonly ProgressBar progress;
        private readonly ScrollViewer scroll;

        private static SolidColorBrush ColorOf(string hex) => Ink.B(hex);

        private static TextBlock Label(string text, double size, string color, bool bold = false)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = size,
                Foreground = ColorOf(color),
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        private static Button Link(string label, string path)
        {
            var button = new Button
            {
                Content = label,
                FontSize = 13,
                Cursor = Cursors.Hand,
                Foreground = ColorOf("634590"),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(5, 6, 5, 6),
                Margin = new Thickness(0, 0, 8, 0)
            };
            button.Click += delegate
            {
                Companion.OpenWeb(SignedGitHubSource.Project + path);
            };
            return button;
        }

        internal UpdateWindow(Action primary)
        {
            Title = "GPT小姐 · 关于与更新";
            Width = 416;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Microsoft YaHei UI");
            UseLayoutRounding = true;
            Background = ColorOf("FBFAFF");
            var panel = new StackPanel { Margin = new Thickness(24, 18, 24, 22) };
            Content = panel;

            var top = new DockPanel { Margin = new Thickness(2, 0, 0, 14) };
            var pet = new Image
            {
                Source = CelBank.Get(1, "pix-snow"),
                Width = 74,
                Height = 102,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(10, 0, 2, 0)
            };
            RenderOptions.SetBitmapScalingMode(pet, BitmapScalingMode.NearestNeighbor);
            DockPanel.SetDock(pet, Dock.Right);
            top.Children.Add(pet);
            var title = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            title.Children.Add(Label("M I S S G P T    /    " + Companion.CurrentVersion, 12, "8065A9", true));
            var name = Label("GPT小姐", 25, "312441", true);
            name.Margin = new Thickness(0, 3, 0, 4);
            title.Children.Add(name);
            title.Children.Add(Label("一只住在桌角的白龙", 13, "705E81"));
            top.Children.Add(title);
            panel.Children.Add(top);

            var message = new StackPanel();
            heading = Label("", 15, "352745", true);
            message.Children.Add(heading);
            notes = Label("", 13, "554B6A");
            notes.LineHeight = 22;
            scroll = new ScrollViewer
            {
                Content = notes,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 162,
                Margin = new Thickness(0, 7, 0, 0)
            };
            message.Children.Add(scroll);
            progress = new ProgressBar
            {
                Height = 5,
                Maximum = 100,
                Margin = new Thickness(0, 10, 0, 3),
                Foreground = ColorOf("7650BA"),
                Background = ColorOf("E7E2F3"),
                Visibility = Visibility.Collapsed
            };
            message.Children.Add(progress);
            panel.Children.Add(new Border
            {
                Background = Brushes.White,
                BorderBrush = ColorOf("E5DDF4"),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(16, 14, 16, 14),
                CornerRadius = new CornerRadius(12),
                Child = message
            });

            var footer = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 18, 0, 0) };
            action = new Button
            {
                Content = "检查更新",
                MinWidth = 108,
                Padding = new Thickness(16, 9, 16, 9),
                Background = ColorOf("6F4BAD"),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            var shape = new FrameworkElementFactory(typeof(Border));
            shape.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            shape.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background")
            {
                RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent
            });
            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            presenter.SetValue(MarginProperty, new Thickness(14, 10, 14, 10));
            shape.AppendChild(presenter);
            action.Template = new ControlTemplate(typeof(Button)) { VisualTree = shape };
            action.MouseEnter += delegate
            {
                action.Background = ColorOf("573795");
            };
            action.MouseLeave += delegate
            {
                action.Background = ColorOf("6F4BAD");
            };
            action.Click += delegate
            {
                primary();
            };
            DockPanel.SetDock(action, Dock.Right);
            footer.Children.Add(action);
            footer.Children.Add(Link("更新记录", "/releases"));
            footer.Children.Add(Link("问题反馈", "/issues"));
            panel.Children.Add(footer);
            PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        }

        internal void Present(string summary, string message, string label, bool enabled, int? percent)
        {
            heading.Text = summary;
            if (notes.Text != message)
            {
                notes.Text = message;
                scroll.ScrollToTop();
            }
            action.Content = label;
            action.IsEnabled = enabled;
            action.Opacity = enabled ? 1 : 0.65;
            progress.Visibility = percent.HasValue ? Visibility.Visible : Visibility.Collapsed;
            progress.Value = percent ?? 0;
        }
    }
}
