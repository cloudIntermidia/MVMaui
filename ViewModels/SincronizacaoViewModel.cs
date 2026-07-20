using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MVMaui.Services;
using MVMaui.Services.Sync;

namespace MVMaui.ViewModels;

/// <summary>
/// Estado da tela de Sincronizacao. "Remessa" mostra o progresso de blocos dentro da
/// tabela atual (BlocoAtual/BlocosTotal); "Completa" mostra o progresso de linhas dessa
/// mesma tabela (LinhasBaixadas/LinhasEsperadas) - o motor (Services/Sync) reporta
/// progresso por tabela, nao um agregado entre todas as tabelas.
/// </summary>
public partial class SincronizacaoViewModel : BaseViewModel
{
	private readonly SyncService _syncService;
	private readonly SessaoService _sessaoService;

	[ObservableProperty]
	private string tabelaAtual = string.Empty;

	[ObservableProperty]
	private double remessaProgressValue;

	[ObservableProperty]
	private string remessa = "0 / 0";

	[ObservableProperty]
	private string percentualTabela = "0%";

	[ObservableProperty]
	private double progressTotalValue;

	[ObservableProperty]
	private string totalTabelas = "0 / 0";

	[ObservableProperty]
	private string percentualTotal = "0%";

	[ObservableProperty]
	private string mensagemErro = string.Empty;

	[ObservableProperty]
	private bool sincronizacaoConcluida;

	public SincronizacaoViewModel(SyncService syncService, SessaoService sessaoService)
	{
		_syncService = syncService;
		_sessaoService = sessaoService;
		Title = "Sincronizacao";
	}

	private static Page? PaginaAtual =>
		Application.Current?.Windows.Count > 0 ? Application.Current.Windows[0].Page : null;

	[RelayCommand]
	private async Task SincronizarAsync()
	{
		if (IsBusy)
			return;

		MensagemErro = string.Empty;
		SincronizacaoConcluida = false;

		var usuario = _sessaoService.UsuarioLogado;
		if (usuario is null)
		{
			MensagemErro = "Nenhum usuario logado.";
			return;
		}

		try
		{
			IsBusy = true;

			// IProgress<T> volta na thread de UI automaticamente, entao e seguro atualizar
			// as propriedades observaveis direto no callback.
			var progresso = new Progress<SyncProgress>(AtualizarProgresso);
			var resultado = await _syncService.SincronizarAsync(usuario.CodUsuario, progresso);

			if (resultado.Sucedeu)
				SincronizacaoConcluida = true;
			else
				MensagemErro = string.Join("\n", resultado.Erros);
		}
		catch (Exception ex)
		{
			// Cobre falhas fora do loop de tabelas (ex: BaseUrl nao configurada, ou a
			// propria chamada de GetCurrentDateTime/GetTablesConfiguration falhando) -
			// nunca deve ficar em silencio.
			MensagemErro = ex.Message;
		}
		finally
		{
			IsBusy = false;
		}
	}

	private void AtualizarProgresso(SyncProgress progresso)
	{
		TabelaAtual = progresso.Tabela;

		RemessaProgressValue = progresso.BlocosTotal == 0 ? 0 : (double)progresso.BlocoAtual / progresso.BlocosTotal;
		Remessa = $"{progresso.BlocoAtual} / {progresso.BlocosTotal}";
		PercentualTabela = RemessaProgressValue.ToString("P0");

		ProgressTotalValue = progresso.LinhasEsperadas == 0 ? 0 : (double)progresso.LinhasBaixadas / progresso.LinhasEsperadas;
		TotalTabelas = $"{progresso.LinhasBaixadas} / {progresso.LinhasEsperadas}";
		PercentualTotal = ProgressTotalValue.ToString("P0");
	}

	[RelayCommand]
	private async Task CancelarAsync()
	{
		if (PaginaAtual is not null)
			await PaginaAtual.Navigation.PopModalAsync();
	}

	[RelayCommand]
	private async Task OkAsync()
	{
		if (PaginaAtual is not null)
			await PaginaAtual.Navigation.PopModalAsync();
	}
}
