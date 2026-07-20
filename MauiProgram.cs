using System.Net;
using System.Net.Http;
using Microsoft.Extensions.Logging;
using MVMaui.Data;
using MVMaui.Services;
using MVMaui.Services.Sync;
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

		// Sincronizacao: motor generico (Services/Sync), nao depende de modelo de banco
		// fixo - as colunas de cada tabela vem do proprio servidor a cada bloco. HttpClient
		// e registrado como singleton UNICO e compartilhado (com compressao habilitada), em
		// vez de "new HttpClient()" a cada chamada. SyncSettings.BaseUrl comeca vazia de
		// proposito - preencha aqui (ou carregue de configuracao) com a URL do servidor
		// assim que houver um ambiente de teste:
		// builder.Services.AddSingleton(new SyncSettings { BaseUrl = "https://..." });
		builder.Services.AddSingleton(_ =>
		{
			var handler = new HttpClientHandler
			{
				AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
			};

			return new HttpClient(handler);
		});

		builder.Services.AddSingleton<SyncSettings>();
		builder.Services.AddSingleton<SyncApiClient>();
		builder.Services.AddSingleton<LocalSchemaManager>();
		builder.Services.AddSingleton<SyncTableRunner>();
		builder.Services.AddSingleton<SyncOrchestrator>();
		builder.Services.AddSingleton<ParametroSincronizacaoStore>();
		builder.Services.AddSingleton<SyncService>();

		builder.Services.AddTransient<SincronizacaoViewModel>();
		builder.Services.AddTransient<SincronizacaoPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
