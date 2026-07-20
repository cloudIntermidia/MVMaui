using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MVMaui.ViewModels;

/// <summary>
/// Estado da tela de Sincronizacao. Ainda sem motor de sincronizacao real por tras -
/// so a estrutura (barras zeradas, botao Sincronizar mostra "nao implementado"),
/// pronta pra quando o modulo de Sincronizacao existir.
/// </summary>
public partial class SincronizacaoViewModel : BaseViewModel
{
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

	public SincronizacaoViewModel()
	{
		Title = "Sincronizacao";
	}

	private static Page? PaginaAtual =>
		Application.Current?.Windows.Count > 0 ? Application.Current.Windows[0].Page : null;

	[RelayCommand]
	private async Task SincronizarAsync()
	{
		if (PaginaAtual is not null)
			await PaginaAtual.DisplayAlert("Sincronizacao", "Recurso ainda nao implementado.", "OK");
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
