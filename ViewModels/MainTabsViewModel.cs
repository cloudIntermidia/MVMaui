using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MVMaui.Services;
using MVMaui.Views;

namespace MVMaui.ViewModels;

/// <summary>
/// Dono do estado da MainTabsPage: qual aba esta selecionada, qual conteudo aparece no
/// meio (entre o cabecalho e a tab bar, que ficam fixos), e as acoes do cabecalho
/// (Atendimento/Sync/Sair). HeaderView e BottomTabBarView nao tem ViewModel
/// proprio - herdam este via BindingContext, porque so existem dentro desta pagina.
/// </summary>
public partial class MainTabsViewModel : BaseViewModel
{
	private readonly SessaoService _sessaoService;
	private readonly IServiceProvider _serviceProvider;

	private readonly CatalogoView _catalogoView = new();
	private readonly CarrinhoView _carrinhoView = new();
	private readonly ComunicacaoView _comunicacaoView = new();
	private readonly NegocioView _negocioView = new();

	[ObservableProperty]
	private string tabSelecionada = "Catalogo";

	[ObservableProperty]
	private View conteudoAtual;

	public string NomeUsuarioLogado => _sessaoService.UsuarioLogado?.Nome ?? string.Empty;

	public MainTabsViewModel(SessaoService sessaoService, IServiceProvider serviceProvider)
	{
		_sessaoService = sessaoService;
		_serviceProvider = serviceProvider;
		conteudoAtual = _catalogoView;
	}

	// MainTabsPage nao fica dentro de um Shell (ver comentario no AppShell.xaml), entao
	// os alertas usam a Page atual da janela em vez de Shell.Current.
	private static Page? PaginaAtual =>
		Application.Current?.Windows.Count > 0 ? Application.Current.Windows[0].Page : null;

	[RelayCommand]
	private void SelecionarTab(string tab)
	{
		TabSelecionada = tab;

		ConteudoAtual = tab switch
		{
			"Carrinho" => _carrinhoView,
			"Comunicacao" => _comunicacaoView,
			"Negocio" => _negocioView,
			_ => _catalogoView,
		};
	}

	[RelayCommand]
	private async Task AtendimentoAsync()
	{
		if (PaginaAtual is not null)
			await PaginaAtual.DisplayAlert("Atendimento", "Recurso ainda nao implementado.", "OK");
	}

	[RelayCommand]
	private async Task SincronizarAsync()
	{
		if (PaginaAtual is not null)
		{
			var sincronizacaoPage = _serviceProvider.GetRequiredService<SincronizacaoPage>();
			await PaginaAtual.Navigation.PushModalAsync(sincronizacaoPage);
		}
	}

	[RelayCommand]
	private void Logoff()
	{
		_sessaoService.UsuarioLogado = null;

		var appShell = _serviceProvider.GetRequiredService<AppShell>();

		if (Application.Current?.Windows.Count > 0)
			Application.Current.Windows[0].Page = appShell;
	}
}
