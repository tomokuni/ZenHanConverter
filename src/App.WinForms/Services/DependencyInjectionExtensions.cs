using EsUtil.ZenHanConverter.App.WinForms.ViewModels;
using EsUtil.ZenHanConverter.App.WinForms.Views;
using EsUtil.ZenHanConverter.App.Core.Interfaces;
using EsUtil.ZenHanConverter.App.Core.Logic;
using EsUtil.ZenHanConverter.App.Core.Models;
using EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels;
using EsUtil.Platform.Core.Native;
using EsUtil.Platform.Core.Native.Win;
using Microsoft.Extensions.DependencyInjection;

namespace EsUtil.ZenHanConverter.App.WinForms.Services;

/// <summary>依存性注入（DI）コンテナへのサービス登録を提供する拡張メソッドクラス。</summary>
/// <remarks>Program での責務を分離し、サービス登録ロジックを専用クラスに抽出します。<br/>
/// 登録されるサービスは全てシングルトンであり、アプリケーションのライフサイクルと一致します。</remarks>
public static class DependencyInjectionExtensions
{
    /// <summary>アプリケーションの全サービスを DI コンテナに登録します。</summary>
    /// <param name="services">サービスコレクション。</param>
    /// <returns>サービスを登録したサービスコレクション。</returns>
    public static IServiceCollection AddZenHanConverterServices(this IServiceCollection services)
    {
        // サービス
        services.AddSingleton<IUiDispatcher, SynchronizationContextUiDispatcher>();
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
        services.AddSingleton<MainForm>();
        services.AddSingleton<HomeView>();
        services.AddSingleton<SettingsView>();

        return services;
    }
}
