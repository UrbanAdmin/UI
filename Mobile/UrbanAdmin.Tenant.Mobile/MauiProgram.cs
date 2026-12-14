using Maui.Biometric;
using Microsoft.Extensions.Logging;
using UrbanAdmin.Tenant.Mobile.Account;
using UrbanAdmin.Tenant.Mobile.Admin;
using UrbanAdmin.Tenant.Mobile.Auth;
using UrbanAdmin.Tenant.Mobile.Cartera;
using UrbanAdmin.Tenant.Mobile.Core.Services;
using UrbanAdmin.Tenant.Mobile.Core.ViewModels;
using UrbanAdmin.Tenant.Mobile.Lecturas;
using UrbanAdmin.Tenant.Mobile.Notificaciones;
using UrbanAdmin.Tenant.Mobile.Pagos;
using UrbanAdmin.Tenant.Mobile.Services;

namespace UrbanAdmin.Tenant.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseBiometricAuthentication()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                fonts.AddFont("Caprasimo-Regular.ttf", "CaprasimoRegular");
                fonts.AddFont("Figtree-Regular.ttf", "FigtreeRegular");
                fonts.AddFont("Figtree-SemiBold.ttf", "FigtreeSemibold");
            });

#if DEBUG
		builder.Logging.AddDebug();
#endif

        // 017-icon-only-tab-bar: no platform line inside the text boxes (Android).
        FieldChrome.Apply();

#if ANDROID
		builder.ConfigureMauiHandlers(handlers =>
		{
			handlers.AddHandler(typeof(Shell), typeof(Platforms.Android.CustomShellRenderer));
		});
#endif

        // 034-ui-flow-polish (research R8, A1): a request gives up after 60 s (the default was 100 s), so a screen
        // shows its error state with Reintentar instead of a spinner that never ends.
        builder.Services.AddSingleton(sp => new HttpClient
        {
            BaseAddress = new Uri(AppConfig.BackendBaseUrl),
            Timeout = TimeSpan.FromSeconds(60),
        });
        builder.Services.AddSingleton<ITenantApiClient, TenantApiClient>();
        builder.Services.AddSingleton<IAdminApiClient, AdminApiClient>();
        builder.Services.AddSingleton<ITokenStore, SecureStorageTokenStore>();
        builder.Services.AddSingleton<IBiometricCredentialStore, SecureStorageBiometricCredentialStore>();
        builder.Services.AddSingleton<IBiometricAuthenticator, OscoreBiometricAuthenticator>();
        builder.Services.AddSingleton<IPushTokenProvider, FirebasePushTokenProvider>();
        builder.Services.AddSingleton<DeviceRegistrationService>();
        builder.Services.AddSingleton<ICrashDiagnosticsService, FirebaseCrashDiagnosticsService>();

        builder.Services.AddTransient<LoginViewModel>();
        // 015-fix-fingerprint-reopen: the launch sign-in decision and the slow-server hint of the sign-in page.
        builder.Services.AddTransient<FingerprintSignIn>();
        builder.Services.AddTransient<SlowSignInHint>();
        // 013-tenant-pagos-alertas-redesign: the tenant Alertas screen and the shared tab-badge state.
        builder.Services.AddSingleton<AlertasViewModel>();
        // 017-icon-only-tab-bar: the phone remembers which alerts each tenant has read (the number over the bell).
        builder.Services.AddSingleton<IAlertsSeenStore, PreferencesAlertsSeenStore>();
        builder.Services.AddSingleton<AlertsReadTracker>();
        builder.Services.AddSingleton<AlertsBadgeState>();
        builder.Services.AddSingleton<AlertsBadgeService>();
        builder.Services.AddTransient<PagosViewModel>();
        builder.Services.AddTransient<LecturasViewModel>();
        builder.Services.AddTransient<ApartmentsViewModel>();
        builder.Services.AddTransient<ApartmentEditViewModel>();
        builder.Services.AddTransient<UsersViewModel>();
        builder.Services.AddTransient<UserEditViewModel>();
        builder.Services.AddTransient<AdminPagosViewModel>();
        builder.Services.AddTransient<AdminPagosEditViewModel>();
        builder.Services.AddTransient<CarteraViewModel>();
        builder.Services.AddTransient<ComunicadosViewModel>();
        builder.Services.AddTransient<ComunicadoEditViewModel>();
        builder.Services.AddTransient<AccountViewModel>();

        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<NotificacionesPage>();
        builder.Services.AddTransient<TodasAlertasPage>();
        builder.Services.AddTransient<PagosPage>();
        builder.Services.AddTransient<LecturasPage>();
        builder.Services.AddTransient<ApartmentsPage>();
        builder.Services.AddTransient<UsersPage>();
        builder.Services.AddTransient<AdminPagosPage>();
        builder.Services.AddTransient<CarteraPage>();
        builder.Services.AddTransient<ApartmentEditPage>();
        builder.Services.AddTransient<UserEditPage>();
        builder.Services.AddTransient<AdminPagosEditPage>();
        builder.Services.AddTransient<ComunicadosPage>();
        builder.Services.AddTransient<ComunicadoEditPage>();
        builder.Services.AddTransient<AccountPage>();

        return builder.Build();
    }
}
