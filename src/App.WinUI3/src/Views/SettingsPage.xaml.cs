using EsUtil.ZenHanConverter.App.Core.Models;
using EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels;
using EsUtil.Ui.WinUI3.Interop;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace EsUtil.ZenHanConverter.App.WinUI3.Views;

/// <summary>設定画面を表示するページクラスです。</summary>
/// <remarks>8つの変換カテゴリの選択、ユーザー定義置換ルールの編集、プリセット管理、<br/>
/// 設定のエクスポート/インポートを提供します。<br/>
/// 各操作は ContentDialog や FilePicker 等の WinUI 標準コントロールを使用します。</remarks>
public sealed partial class SettingsPage : Page
{
    /// <summary>セグメント行ごとの RadioButton 購読を保持します。</summary>
    private readonly Dictionary<StackPanel, SegmentHostSubscription> _segmentHosts = [];

    /// <summary>設定ページ用の ViewModel を取得します。</summary>
    public SettingsViewModel ViewModel { get; }

    /// <summary>SettingsPage の新しいインスタンスを初期化します。</summary>
    /// <param name="viewModel">設定ページ用の ViewModel</param>
    public SettingsPage(SettingsViewModel viewModel)
    {
        ViewModel = viewModel;
        this.InitializeComponent();
    }

    /// <summary>置換行を編集します。</summary>
    private async void OnEditReplaceRowClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ReplacePairItem item }) return;

        var searchBox = new TextBox
        {
            Text = item.Search,
            PlaceholderText = "検索文字列",
            MinWidth = 300,
            Margin = new Thickness(0, 0, 0, 8),
        };
        var replaceBox = new TextBox
        {
            Text = item.Replace,
            PlaceholderText = "置換文字列",
            MinWidth = 300,
            Margin = new Thickness(0, 0, 0, 8),
        };
        var regexCheck = new CheckBox
        {
            IsChecked = item.IsRegex,
            Content = "正規表現",
            Margin = new Thickness(0, 0, 0, 8),
        };

        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = "検索文字列", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        panel.Children.Add(searchBox);
        panel.Children.Add(new TextBlock { Text = "置換文字列", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        panel.Children.Add(replaceBox);
        panel.Children.Add(regexCheck);

        var dialog = new ContentDialog
        {
            Title = "置換設定の編集",
            Content = panel,
            PrimaryButtonText = "保存",
            CloseButtonText = "キャンセル",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = this.XamlRoot,
        };

        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary)
        {
            item.Search = searchBox.Text;
            item.Replace = replaceBox.Text;
            item.IsRegex = regexCheck.IsChecked == true;
            ViewModel.ValidateAllAndSyncToConfig();
            // DataGrid を強制リフレッシュ
            var src = ReplaceDataGrid.ItemsSource;
            ReplaceDataGrid.ItemsSource = null;
            ReplaceDataGrid.ItemsSource = src;
        }
    }

    /// <summary>置換行を削除します。</summary>
    private void OnDeleteReplaceRowClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: ReplacePairItem item })
        {
            ViewModel.DeleteReplaceRowCommand.Execute(item);
        }
    }

    /// <summary>新しい置換行を追加します。</summary>
    private void OnAddReplaceRowClick(object sender, RoutedEventArgs e)
    {
        ViewModel.AddReplaceRowCommand.Execute(null);
    }

    /// <summary>設定をエクスポートします。</summary>
    private async void OnExportSettingsClick(object sender, RoutedEventArgs e)
    {
        var picker = new FileSavePicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            SuggestedFileName = "ZenHanConverter_Settings.json",
        };
        picker.FileTypeChoices.Add("JSON ファイル", [".json"]);

        InitializeWithWindow.Initialize(picker, GetWindowHandle());

        var file = await picker.PickSaveFileAsync();
        if (file is not null)
        {
            ViewModel.ExportSettings(file.Path);
        }
    }

    /// <summary>設定をインポートします。</summary>
    private async void OnImportSettingsClick(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
        };
        picker.FileTypeFilter.Add(".json");

        InitializeWithWindow.Initialize(picker, GetWindowHandle());

        var file = await picker.PickSingleFileAsync();
        if (file is not null)
        {
            var error = ViewModel.ImportSettings(file.Path);
            if (error is not null)
            {
                var dialog = new ContentDialog
                {
                    Title = "インポートエラー",
                    Content = error,
                    CloseButtonText = "OK",
                    XamlRoot = this.XamlRoot,
                };
                await dialog.ShowAsync();
            }
        }
    }

    /// <summary>プリセット編集ダイアログを表示します。</summary>
    /// <remarks>編集可能なコンボボックスでプリセット名を選択/入力し、保存・削除・閉じるの操作を行います。<br/>
    /// バリデーションは選択変更時、フォーカス喪失時、およびコンボボックス内のテキスト内容が変化した時に行われます。<br/>
    /// 組込みプリセット名が入力された場合は「組込みプリセットです。」と表示し保存/削除が無効化されます。<br/>
    /// ファイル名に使用できない文字が含まれる場合は「使用できない文字が含まれます。」と表示し保存が無効化されます。<br/>
    /// 半角小文字に変換した際に built-in/builtin が含まれる場合は「built-in または builtin は使用できません。」と表示し保存が無効化されます。<br/>
    /// 既存のユーザープリセット名が入力された場合は「既に存在します。」と表示しますが保存/削除は可能です。</remarks>
    private async void OnEditPresetClick(object sender, RoutedEventArgs e)
    {
        var comboBox = new ComboBox
        {
            IsEditable = true,
            PlaceholderText = "プリセット名を選択または入力",
            MinWidth = 300,
            Margin = new Thickness(0, 0, 0, 8),
        };

        // 組込みプリセットを除いたユーザープリセットのみをリスト
        var userPresets = ConvertConfig.GetUserPresetNames().ToList();
        foreach (var name in userPresets)
            comboBox.Items.Add(name);

        // バリデーションメッセージ
        var validationText = new TextBlock
        {
            Text = string.Empty,
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Red),
            Margin = new Thickness(0, 0, 0, 8),
            Visibility = Visibility.Collapsed,
        };

        var saveButton = new Button { Content = "保存", Margin = new Thickness(0, 0, 8, 0) };
        var deleteButton = new Button { Content = "削除", Margin = new Thickness(0, 0, 8, 0) };
        var closeButton = new Button { Content = "閉じる" };

        var buttonPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        buttonPanel.Children.Add(saveButton);
        buttonPanel.Children.Add(deleteButton);
        buttonPanel.Children.Add(closeButton);

        var panel = new StackPanel();
        panel.Children.Add(comboBox);
        panel.Children.Add(validationText);
        panel.Children.Add(buttonPanel);

        var dialogViewModel = new PresetEditDialogViewModel(ViewModel);

        void SyncValidation()
        {
            dialogViewModel.PresetName = comboBox.Text?.Trim() ?? string.Empty;
            validationText.Text = dialogViewModel.ErrorMessage ?? string.Empty;
            validationText.Visibility = string.IsNullOrEmpty(dialogViewModel.ErrorMessage)
                ? Visibility.Collapsed
                : Visibility.Visible;
            saveButton.IsEnabled = dialogViewModel.CanSave;
            deleteButton.IsEnabled = dialogViewModel.CanDelete;
        }

        dialogViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(PresetEditDialogViewModel.ErrorMessage)
                or nameof(PresetEditDialogViewModel.CanSave)
                or nameof(PresetEditDialogViewModel.CanDelete))
            {
                SyncValidation();
            }
        };

        // 選択変更時のバリデーション
        comboBox.SelectionChanged += (_, _) => SyncValidation();

        // フォーカス喪失時のバリデーション
        comboBox.LostFocus += (_, _) => SyncValidation();

        // 内容が変化したときのリアルタイムバリデーション
        comboBox.Loaded += (_, _) =>
        {
            if (FindInnerTextBox(comboBox) is { } innerTextBox)
                innerTextBox.TextChanged += (_, _) => SyncValidation();
        };

        // 初期状態：何も選択されていないので保存/削除は無効
        saveButton.IsEnabled = false;
        deleteButton.IsEnabled = false;

        var dialog = new ContentDialog
        {
            Title = "プリセット編集",
            Content = panel,
            XamlRoot = this.XamlRoot,
        };
        dialogViewModel.SetCloseAction(dialog.Hide);

        SyncValidation();

        // 閉じるボタン
        closeButton.Click += (_, _) => dialog.Hide();

        // 保存ボタン
        saveButton.Click += (_, _) =>
        {
            dialogViewModel.SaveCommand.Execute(null);
        };

        // 削除ボタン
        deleteButton.Click += (_, _) =>
        {
            dialogViewModel.DeleteCommand.Execute(null);
        };

        await dialog.ShowAsync();

        // ダイアログ表示中に変更があった場合に備えてプリセット一覧を更新
        ViewModel.RefreshPresets();
    }


    /// <summary>ComboBox のコントロールテンプレート内部にある TextBox を検索します。</summary>
    /// <param name="comboBox">編集可能な ComboBox</param>
    /// <returns>内部の TextBox。見つからない場合は null。</returns>
    /// <remarks>VisualTreeHelper を使用してビジュアルツリーを走査し、ComboBox のテンプレート内の TextBox を取得します。<br/>
    /// Loaded イベント以降でないとテンプレートが適用されていないため、Loaded 後に呼び出す必要があります。</remarks>
    private static TextBox? FindInnerTextBox(DependencyObject comboBox)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(comboBox); i++)
        {
            var child = VisualTreeHelper.GetChild(comboBox, i);
            if (child is TextBox tb) return tb;
            var found = FindInnerTextBox(child);
            if (found is not null) return found;
        }
        return null;
    }

    /// <summary>プリセット選択ドロップダウンの選択が変更された時に呼び出されます。</summary>
    /// <remarks>OneWay バインディングのため、ユーザー操作による選択変更を ViewModel に通知します。</remarks>
    private void OnPresetComboBoxSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.FirstOrDefault() is string name)
        {
            ViewModel.LoadPreset(name);
        }
    }

    /// <summary>セグメント行の表示ホストへ RadioButton を生成します。</summary>
    /// <param name="sender">Loaded を発生させたセグメント行ホスト。</param>
    /// <param name="e">ルーティング イベントデータ。</param>
    /// <remarks>Native AOT ではネストした DataTemplate の生成が省略される場合があるため、
    /// 外側の DataTemplate が実体化された時点でネイティブ コントロールを直接生成します。</remarks>
    private void OnSegmentHostLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not StackPanel host || host.Tag is not ZenHanConvertItem item) return;

        if (_segmentHosts.TryGetValue(host, out var subscription))
        {
            if (subscription.Item == item)
            {
                subscription.Sync();
                return;
            }

            subscription.Dispose();
            _segmentHosts.Remove(host);
        }

        var style = Resources["SegmentRadioButtonStyle"] as Style;
        subscription = new SegmentHostSubscription(host, item, style);
        _segmentHosts.Add(host, subscription);
    }

    /// <summary>セグメント行の表示ホストから RadioButton 購読を解除します。</summary>
    /// <param name="sender">Unloaded を発生させたセグメント行ホスト。</param>
    /// <param name="e">ルーティング イベントデータ。</param>
    private void OnSegmentHostUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is not StackPanel host) return;
        if (_segmentHosts.Remove(host, out var subscription))
            subscription.Dispose();
    }

    /// <summary>セグメント行ホストの RadioButton 購読を保持します。</summary>
    private sealed class SegmentHostSubscription : IDisposable
    {
        /// <summary>表示対象の変換項目を取得します。</summary>
        public ZenHanConvertItem Item { get; }

        /// <summary>行ホストと選択肢のペア。</summary>
        private readonly List<(SegmentOption Option, RadioButton Radio)> _radios = [];

        /// <summary>行ホストの RadioButton を生成し、選択状態の変更を購読します。</summary>
        /// <param name="host">セグメント行ホスト。</param>
        /// <param name="item">表示対象の変換項目。</param>
        /// <param name="style">セグメント表示に使用するスタイル。</param>
        public SegmentHostSubscription(StackPanel host, ZenHanConvertItem item, Style? style)
        {
            Item = item;
            host.Children.Clear();

            foreach (var option in item.Options)
            {
                var radio = new RadioButton
                {
                    Content = option.Content,
                    GroupName = option.GroupName,
                    IsEnabled = item.IsEnabled && option.IsEnabled,
                    IsChecked = option.IsSelected,
                    Tag = option,
                };
                if (style is not null)
                    radio.Style = style;

                radio.Checked += (_, _) =>
                {
                    if (radio.IsChecked == true)
                        option.IsSelected = true;
                };
                option.PropertyChanged += OnOptionPropertyChanged;
                _radios.Add((option, radio));
                host.Children.Add(radio);
            }
        }

        /// <summary>全 RadioButton を現在の選択状態へ同期します。</summary>
        public void Sync()
        {
            foreach (var (option, radio) in _radios)
                radio.IsChecked = option.IsSelected;
        }

        /// <summary>選択肢の選択状態変更を対応する RadioButtonへ反映します。</summary>
        private void OnOptionPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (!string.Equals(e.PropertyName, nameof(SegmentOption.IsSelected), StringComparison.Ordinal))
                return;
            if (sender is not SegmentOption changed) return;

            foreach (var (option, radio) in _radios)
            {
                if (ReferenceEquals(option, changed))
                {
                    radio.IsChecked = changed.IsSelected;
                    break;
                }
            }
        }

        /// <summary>RadioButton と選択肢の変更購読を解除します。</summary>
        public void Dispose()
        {
            foreach (var (option, _) in _radios)
                option.PropertyChanged -= OnOptionPropertyChanged;
        }
    }

    /// <summary>メインウィンドウのウィンドウハンドルを取得します。FilePicker の表示に必要です。</summary>
    /// <returns>Win32 ウィンドウハンドル（HWND）</returns>
    private static nint GetWindowHandle()
    {
        var mainWindow = App.GetService<MainWindow>();
        return mainWindow.ToEsPlatformHandle().Handle;
    }
}
