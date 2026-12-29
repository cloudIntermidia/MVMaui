using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class MainTabsPage : ContentPage
{
	private readonly MainTabsViewModel _viewModel;

	public MainTabsPage(MainTabsViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _viewModel.CarregarCommand.ExecuteAsync(null);
	}
}
