using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Models;

namespace PegadaMVM.ViewModels;

/// <summary>
/// Digitacao de quantidades por toque (tapAddGrade do PegadaIOS): cada toque soma 1. Com o teclado aberto, o toque so
/// escolhe onde digitar.
/// </summary>
public partial class EditorGrade(Action<GradeTamanho> aoAlterar) : ObservableObject
{
	private GradeTamanho? _selecionada;
	private bool _substituir;

	[ObservableProperty]
	private bool tecladoVisivel;

	[RelayCommand]
	private void AlternarTeclado()
	{
		TecladoVisivel = !TecladoVisivel;
		_substituir = TecladoVisivel;
	}

	[RelayCommand]
	private void Tocar(GradeTamanho grade)
	{
		Selecionar(grade);
		_substituir = true;
		if (TecladoVisivel)
			return;

		grade.Qtd++;
		aoAlterar(grade);
	}

	[RelayCommand]
	private void Zerar(GradeTamanho grade)
	{
		Selecionar(grade);
		grade.Qtd = grade.Minimo;
		aoAlterar(grade);
	}

	[RelayCommand]
	private void Digitar(string digito)
	{
		if (_selecionada is not { } grade)
			return;

		grade.Qtd = GradeTamanho.Digitar(grade.Qtd, digito, _substituir);
		_substituir = false;
		aoAlterar(grade);
	}

	[RelayCommand]
	private void Limpar()
	{
		if (_selecionada is { } grade)
			Zerar(grade);
	}

	public void Selecionar(GradeTamanho? grade)
	{
		if (_selecionada is not null)
			_selecionada.Selecionado = false;

		_selecionada = grade;
		if (grade is not null)
			grade.Selecionado = true;
	}
}
