using System.Reflection;
using FlybackWinUI3.Models;
using FlybackWinUI3.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;

namespace FlybackWinUI3;

public sealed partial class MainWindow : Window
{
    private DesignInputs _inputs = new();
    private CalcResult _result = new();
    private readonly Dictionary<string, NumberBox> _numberBoxes = new();
    private readonly Dictionary<string, ComboBox> _comboBoxes = new();
    private readonly List<ToggleButton> _moduleButtons = new();
    private string _activeModule = "summary";

    public MainWindow()
    {
        InitializeComponent();
        Title = "反激电源参数计算器";
        try
        {
            SystemBackdrop = new MicaBackdrop();
        }
        catch
        {
            // 非 Windows 11 或系统不支持 Mica 时保留默认背景
        }

        try
        {
            AppWindow.Resize(new SizeInt32(1600, 950));
            var iconPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            if (System.IO.File.Exists(iconPath))
                AppWindow.SetIcon(iconPath);
        }
        catch
        {
        }

        NavView.SelectedItem = NavView.MenuItems[0];
        BuildModuleButtons();
        BuildInputs();
        Recalculate();
        InputScroll.Loaded += (_, _) => InputScroll.ChangeView(null, 0, null, true);
    }

    private static PropertyInfo Prop(string key) => typeof(DesignInputs).GetProperty(key)!;

    private void BuildInputs()
    {
        InputGroupsPanel.Children.Clear();
        _numberBoxes.Clear();
        _comboBoxes.Clear();

        foreach (var group in InputCatalog.All.GroupBy(d => d.Group))
        {
            var panel = new StackPanel { Spacing = 2 };
            foreach (var def in group)
            {
                var row = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(55) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var label = new TextBlock
                {
                    Text = def.Label,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 10, 0)
                };
                if (!string.IsNullOrWhiteSpace(def.Note))
                    ToolTipService.SetToolTip(label, def.Note);
                row.Children.Add(label);

                if (def.Key == "Mode")
                {
                    var combo = new ComboBox
                    {
                        Width = 160,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        ItemsSource = new[] { "DCM", "CCM" },
                        SelectedItem = _inputs.Mode
                    };
                    Grid.SetColumn(combo, 1);
                    combo.SelectionChanged += (_, _) =>
                    {
                        if (combo.SelectedItem is string s)
                        {
                            _inputs.Mode = s;
                            Recalculate();
                        }
                    };
                    row.Children.Add(combo);
                    _comboBoxes[def.Key] = combo;
                }
                else
                {
                    var pi = Prop(def.Key);
                    var value = Convert.ToDouble(pi.GetValue(_inputs));
                    var box = new NumberBox
                    {
                        Value = value,
                        Minimum = def.Min,
                        Maximum = def.Max,
                        SmallChange = def.Step,
                        Width = 160,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact
                    };
                    Grid.SetColumn(box, 1);
                    box.ValueChanged += (_, e) =>
                    {
                        if (double.IsNaN(e.NewValue)) return;
                        pi.SetValue(_inputs, e.NewValue);
                        Recalculate();
                    };
                    if (!string.IsNullOrWhiteSpace(def.Note))
                        ToolTipService.SetToolTip(box, def.Note);
                    row.Children.Add(box);
                    _numberBoxes[def.Key] = box;
                }

                var unit = new TextBlock
                {
                    Text = def.Unit,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
                    Margin = new Thickness(8, 0, 0, 0)
                };
                Grid.SetColumn(unit, 2);
                row.Children.Add(unit);

                panel.Children.Add(row);
            }

            var expander = new Expander
            {
                Header = group.Key,
                Content = panel,
                IsExpanded = true,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 2, 0, 2)
            };
            InputGroupsPanel.Children.Add(expander);
        }
    }

    private void Recalculate()
    {
        _result = FlybackCalculator.Calculate(_inputs);
        StatusText.Text = _result.Status;
        KeyMetricsControl.ItemsSource = _result.KeyMetrics;
        BuildResultView();
        BuildBomView();
        BuildCalcView();
    }

    private void BuildModuleButtons()
    {
        ModuleButtonsPanel.Children.Clear();
        _moduleButtons.Clear();
        var modules = new (string Key, string Label)[]
        {
            ("summary", "汇总"),
            ("input", "输入保护"),
            ("transformer", "变压器"),
            ("rcdmos", "RCD / MOS"),
            ("output", "输出"),
            ("feedback", "反馈 / Vcc")
        };
        foreach (var m in modules)
        {
            var btn = new ToggleButton
            {
                Content = m.Label,
                Tag = m.Key,
                IsChecked = m.Key == _activeModule,
                Padding = new Thickness(10, 4, 10, 4),
                MinWidth = 62
            };
            btn.Click += (_, _) =>
            {
                _activeModule = m.Key;
                UpdateModuleButtons();
                BuildResultView();
            };
            ModuleButtonsPanel.Children.Add(btn);
            _moduleButtons.Add(btn);
        }
    }

    private void UpdateModuleButtons()
    {
        foreach (var btn in _moduleButtons)
            btn.IsChecked = (btn.Tag as string) == _activeModule;
    }

    private void BuildResultView()
    {
        ResultPanel.Children.Clear();
        var bomCardTemplate = (DataTemplate)Application.Current.Resources["BomCardTemplate"];
        var keyTemplate = (DataTemplate)Application.Current.Resources["KeyMetricTemplate"];

        if (_activeModule == "summary")
        {
            ResultPanel.Children.Add(new TextBlock
            {
                Text = "关键指标",
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Margin = new Thickness(0, 4, 0, 2)
            });
            ResultPanel.Children.Add(new ItemsControl
            {
                ItemsSource = _result.KeyMetrics,
                ItemTemplate = keyTemplate,
                HorizontalAlignment = HorizontalAlignment.Stretch
            });
            ResultPanel.Children.Add(new TextBlock
            {
                Text = "全部选型",
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Margin = new Thickness(0, 10, 0, 2)
            });
            var all = _result.BomSections.SelectMany(s => s.Rows).ToList();
            ResultPanel.Children.Add(MakeBomCards(all, bomCardTemplate));
            ResultScroll.ChangeView(null, 0, null, true);
            return;
        }

        string title = _activeModule switch
        {
            "input" => "输入保护与 EMI",
            "transformer" => "高频变压器",
            "rcdmos" => "RCD 钳位与主开关 MOS",
            "output" => "输出整流与滤波",
            "feedback" => "反馈、保护与 Vcc",
            _ => "选型"
        };
        ResultPanel.Children.Add(new TextBlock
        {
            Text = title,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Margin = new Thickness(0, 4, 0, 2)
        });
        var rows = GetModuleRows(_activeModule);
        ResultPanel.Children.Add(MakeBomCards(rows, bomCardTemplate));
        ResultScroll.ChangeView(null, 0, null, true);
    }

    private ItemsControl MakeBomCards(IEnumerable<BomRow> rows, DataTemplate template) => new ItemsControl
    {
        ItemsSource = rows.ToList(),
        ItemTemplate = template,
        HorizontalAlignment = HorizontalAlignment.Stretch
    };

    private List<BomRow> GetModuleRows(string module)
    {
        var all = _result.BomSections.SelectMany(s => s.Rows).ToList();
        var inputSection = _result.BomSections.FirstOrDefault(s => s.Title.Contains("输入"))?.Rows ?? new List<BomRow>();
        var feedbackSection = _result.BomSections.FirstOrDefault(s => s.Title.Contains("反馈"))?.Rows ?? new List<BomRow>();
        return module switch
        {
            "input" => inputSection,
            "transformer" => all.Where(r => r.Item.StartsWith("T1")).ToList(),
            "rcdmos" => all.Where(r => r.Item.StartsWith("R1/C1 RCD") || r.Item.StartsWith("Q1") || r.Item.StartsWith("D_RCD")).ToList(),
            "output" => all.Where(r => r.Item.StartsWith("D_OUT") || r.Item.StartsWith("C_OUT") || r.Item.StartsWith("R_DUMMY")).ToList(),
            "feedback" => feedbackSection,
            _ => all
        };
    }

    private void BuildBomView()
    {
        BomSectionsPanel.Children.Clear();
        var template = (DataTemplate)Application.Current.Resources["BomRowTemplate"];
        foreach (var section in _result.BomSections)
        {
            var list = new ItemsControl
            {
                ItemsSource = section.Rows,
                ItemTemplate = template,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            var expander = new Expander
            {
                Header = section.Title,
                Content = list,
                IsExpanded = true,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            BomSectionsPanel.Children.Add(expander);
        }
    }

    private void BuildCalcView()
    {
        CalcSectionsPanel.Children.Clear();
        var template = (DataTemplate)Application.Current.Resources["CalcRowTemplate"];
        foreach (var section in _result.Sections)
        {
            var list = new ItemsControl
            {
                ItemsSource = section.Rows,
                ItemTemplate = template,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            var expander = new Expander
            {
                Header = section.Title,
                Content = list,
                IsExpanded = false,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            CalcSectionsPanel.Children.Add(expander);
        }
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        var tag = (args.SelectedItem as NavigationViewItem)?.Tag?.ToString() ?? "input";
        InputPage.Visibility = tag == "input" ? Visibility.Visible : Visibility.Collapsed;
        SummaryScroll.Visibility = tag == "summary" ? Visibility.Visible : Visibility.Collapsed;
        CalcScroll.Visibility = tag == "calc" ? Visibility.Visible : Visibility.Collapsed;
        AboutScroll.Visibility = tag == "about" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Recalc_Click(object sender, RoutedEventArgs e) => Recalculate();

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        _inputs = new DesignInputs();
        BuildInputs();
        Recalculate();
    }
}
