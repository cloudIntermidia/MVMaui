using MVMaui.ViewModels;

namespace MVMaui.Views;

public partial class MainTabsPage : ContentPage
{
	public MainTabsPage(MainTabsViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
