using Microsoft.Extensions.Logging;
using MVMaui.Data;
using MVMaui.Services;
using MVMaui.ViewModels;
using MVMaui.Views;

namespace MVMaui;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				// Nenhuma fonte customizada por enquanto - usa a fonte padrao de cada plataforma.
				// Para adicionar uma fonte: coloque o .ttf em Resources/Fonts e registre aqui.
			});

		// Infra: apenas o que a tela de Login e a area logada (MainTabsPage) precisam por
		// enquanto (banco local, autenticacao, sessao). Conforme novas telas forem
		// implementadas, novos servicos entram aqui.
		builder.Services.AddSingleton<DatabaseService>();
		builder.Services.AddSingleton<UsuarioService>();
		builder.Services.AddSingleton<SessaoService>();

		builder.Services.AddTransient<AppShell>();

		builder.Services.AddTransient<LoginViewModel>();
		builder.Services.AddTransient<LoginPage>();

		builder.Services.AddTransient<MainTabsViewModel>();
		builder.Services.AddTransient<MainTabsPage>();

		builder.Services.AddTransient<SincronizacaoViewModel>();
		builder.Services.AddTransient<SincronizacaoPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
