using EsUtil.ZenHanConverter.App.WinUI3.ViewModels;
using EsUtil.ZenHanConverter.App.WinUI3.Views;
using EsUtil.ZenHanConverter.App.Core.Interfaces;
using EsUtil.ZenHanConverter.App.Core.Logic;
using EsUtil.ZenHanConverter.App.Core.Models;
using EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels;
using EsUtil.Platform.Core.Native;
using EsUtil.Platform.Core.Native.Win;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using System;

namespace EsUtil.ZenHanConverter.App.WinUI3.Services;

/// <summary>依存性注入（DI）コンテナへのサービス登録を提供する拡張メソッドクラス。</summary>
/// <remarks>App.xaml.cs での責務を分離し、サービス登録ロジックを専用クラスに抽出します。<br/>
/// 登録されるサービスは全てシングルトンであり、アプリケーションのライフサイクルと一致します。</remarks>
public static class DependencyInjectionExtensions
{
    /// <summary>アプリケーションの全サービスを DI コンテナに登録します。</summary>
    /// <param name="services">サービスコレクション。</param>
    /// <remarks>登録対象: ナビゲーションサービス、クリップボードサービス、コアロジック（CharConverter）、
    /// モデル（AppSetting、ConvertConfig）、ViewModels（MainWindow/Home/Settings）、Views（MainWindow/HomePage/SettingsPage）</remarks>
    public static IServiceCollection AddZenHanConverterServices(this IServiceCollection services)
    {
        // サービス
        services.AddSingleton<IUiDispatcher>(_ => new DispatcherQueueUiDispatcher(
            DispatcherQueue.GetForCurrentThread()
                ?? throw new InvalidOperationException("UI スレッドの DispatcherQueue を取得できません。")));
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IClipboardService, WinClipboard>();
        services.AddSingleton<IClipboardChangeMonitor, PollingClipboardChangeMonitor>();

        // コアロジック
        services.AddSingleton<ITextConverter, CharConverter>();

        // モデル
        services.AddSingleton<AppSetting>();
        services.AddSingleton<ConvertConfig>();

        // ViewModels
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<HomeViewModel>();
        services.AddSingleton<SettingsViewModel>();

        // Views
        services.AddSingleton<MainWindow>();
        services.AddSingleton<HomePage>();
        services.AddSingleton<SettingsPage>();

        return services;
    }
}
