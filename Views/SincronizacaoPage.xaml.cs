using MVMaui.ViewModels;

namespace MVMaui.Views;

public partial class SincronizacaoPage : ContentPage
{
	public SincronizacaoPage(SincronizacaoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
