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
    private readonly Dictionary<string, Expander> _calcExpanders = new();
    private readonly List<ToggleButton> _moduleButtons = new();
    private string _activeModule = "summary";

    private static readonly Dictionary<string, string> WarningSections = new()
    {
        ["电容容量校核"] = "0 · 基本参数与输入母线",
        ["最低母线校核"] = "0 · 基本参数与输入母线",
        ["母线最低电压有效性"] = "0 · 基本参数与输入母线",
        ["冲击电流校核"] = "1 · 输入保险丝",
        ["NTC 阻值校核"] = "2 · NTC 热敏电阻",
        ["压敏电压校核"] = "3 · 压敏电阻 MOV",
        ["RC 校核"] = "5 · X 电容放电电阻",
        ["漏电流校核"] = "6 · EMI 滤波器参数核算",
        ["磁通密度校核"] = "7 · 变压器设计",
        ["功率一致性校核"] = "7 · 变压器设计",
        ["MOS 规格校核"] = "9 · 主开关 MOSFET",
        ["二极管校核"] = "10 · 输出整流二极管",
        ["输出纹波校核"] = "11 · 输出电解电容",
        ["分压电流校核"] = "13 · TL431 / 光耦反馈",
        ["光耦驱动校核"] = "13 · TL431 / 光耦反馈",
        ["TL431 供电校核"] = "13 · TL431 / 光耦反馈",
        ["限流点校核"] = "14 · 原边限流电阻",
        ["启动电阻功耗校核"] = "16 · Vcc 启动与辅助供电"
    };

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
        BuildWarningPanel();
        BuildResultView();
        BuildBomView();
        BuildCalcView();
    }

    private void BuildWarningPanel()
    {
        WarningPanel.Children.Clear();
        if (_result.Warnings.Count == 0 && _result.FixOptions.Count == 0) return;

        bool critical = !string.IsNullOrWhiteSpace(_result.CriticalWarningTitle);
        var bar = new InfoBar
        {
            Title = critical ? _result.CriticalWarningTitle : $"有 {_result.Warnings.Count} 项需要检查",
            Message = critical
                ? _result.CriticalWarningMessage
                : "点击下面的项目可跳转到计算书对应章节。",
            Severity = critical ? InfoBarSeverity.Error : InfoBarSeverity.Warning,
            IsOpen = true,
            IsClosable = false,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        WarningPanel.Children.Add(bar);

        if (_result.Warnings.Count > 0)
        {
            WarningPanel.Children.Add(new TextBlock
            {
                Text = "需检查的项目（点击跳转）",
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Margin = new Thickness(0, 4, 0, 0)
            });
            foreach (string warning in _result.Warnings)
            {
                var button = new Button
                {
                    Content = new TextBlock
                    {
                        Text = "⚠ " + warning,
                        TextWrapping = TextWrapping.Wrap
                    },
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Padding = new Thickness(10, 7, 10, 7)
                };
                button.Click += (_, _) => JumpToWarning(warning);
                WarningPanel.Children.Add(button);
            }
        }

        if (_result.FixOptions.Count > 0)
        {
            var recommended = _result.FixOptions.FirstOrDefault(o => o.Recommended);
            WarningPanel.Children.Add(new TextBlock
            {
                Text = recommended is null
                    ? "改进方案（点击应用）"
                    : $"自动推荐：{recommended.Title}（点击下方按钮应用）",
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0)
            });
            foreach (var option in _result.FixOptions)
            {
                var content = new StackPanel { Spacing = 2 };
                content.Children.Add(new TextBlock
                {
                    Text = (option.Recommended ? "★ 推荐 · " : "") + option.Title,
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
                });
                content.Children.Add(new TextBlock
                {
                    Text = option.Detail,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
                });
                var button = new Button
                {
                    Content = content,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Padding = new Thickness(10, 8, 10, 8)
                };
                if (option.Recommended)
                    button.Style = (Style)Application.Current.Resources["AccentButtonStyle"];
                button.Click += (_, _) => ApplyFix(option);
                WarningPanel.Children.Add(button);
            }
        }
    }

    private void ApplyFix(FixOption option)
    {
        if (_numberBoxes.TryGetValue(option.Key, out var box))
        {
            box.Value = option.Value;
            return;
        }
        Prop(option.Key).SetValue(_inputs, option.Value);
        Recalculate();
    }

    private void JumpToWarning(string warning)
    {
        int separator = warning.IndexOf('：');
        string name = separator >= 0 ? warning[..separator] : warning;
        string section = WarningSections.TryGetValue(name, out var mapped)
            ? mapped
            : "0 · 基本参数与输入母线";

        NavView.SelectedItem = NavView.MenuItems[2];
        DispatcherQueue.TryEnqueue(() =>
        {
            if (_calcExpanders.TryGetValue(section, out var expander))
            {
                expander.IsExpanded = true;
                expander.StartBringIntoView();
            }
        });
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
        _calcExpanders.Clear();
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
            _calcExpanders[section.Title] = expander;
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
