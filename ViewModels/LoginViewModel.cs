using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MVMaui.Models;
using MVMaui.Services;
using MVMaui.Views;

namespace MVMaui.ViewModels;

public partial class LoginViewModel : BaseViewModel
{
	/// <summary>
	/// Enquanto as telas estao sendo montadas/revisadas, Entrar pula usuario/senha e vai
	/// direto pro Catalogo. Trocar para "false" para voltar a autenticar de verdade.
	/// </summary>
	private const bool ModoPreviewSemLogin = true;

	private readonly UsuarioService _usuarioService;
	private readonly SessaoService _sessaoService;
	private readonly IServiceProvider _serviceProvider;

	[ObservableProperty]
	private string login = string.Empty;

	[ObservableProperty]
	private string senha = string.Empty;

	[ObservableProperty]
	private string mensagemErro = string.Empty;

	public LoginViewModel(UsuarioService usuarioService, SessaoService sessaoService, IServiceProvider serviceProvider)
	{
		_usuarioService = usuarioService;
		_sessaoService = sessaoService;
		_serviceProvider = serviceProvider;
		Title = "Login";
	}

	[RelayCommand]
	private async Task EntrarAsync()
	{
		if (IsBusy)
			return;

		MensagemErro = string.Empty;

		if (ModoPreviewSemLogin)
		{
			_sessaoService.UsuarioLogado = new Usuario { Nome = "Usuario de Teste" };
			IrParaMainTabs();
			return;
		}

		if (string.IsNullOrWhiteSpace(Login) || string.IsNullOrWhiteSpace(Senha))
		{
			MensagemErro = "Informe usuario e senha.";
			return;
		}

		try
		{
			IsBusy = true;

			var usuario = await _usuarioService.AutenticarAsync(Login, Senha);

			if (usuario is null)
			{
				MensagemErro = "Usuario ou senha invalidos.";
				return;
			}

			_sessaoService.UsuarioLogado = usuario;
			IrParaMainTabs();
		}
		finally
		{
			IsBusy = false;
		}
	}

	// MainTabsPage nao fica dentro do Shell (ver comentario no AppShell.xaml sobre o bug
	// da tab bar no Windows), entao a troca de tela e feita direto na Page da janela,
	// nao via Shell.Current.GoToAsync.
	private void IrParaMainTabs()
	{
		var mainTabsPage = _serviceProvider.GetRequiredService<MainTabsPage>();

		if (Application.Current?.Windows.Count > 0)
			Application.Current.Windows[0].Page = mainTabsPage;
	}
}
