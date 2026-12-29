namespace PegadaMVM.Models;

/// <summary>Uma linha a gravar no carrinho: a grade digitada ou uma caixa do encaixotamento.</summary>
public record ItemInclusao(int QtdCaixa, IReadOnlyList<GradeTamanho> Grades)
{
	public int Pares => Grades.Sum(g => g.Qtd);
}

/// <summary>O que foi escolhido ao tocar em Incluir, congelado para uma troca de tipo ou semana nao misturar dados.</summary>
public record ContextoInclusao(ModeloCatalogo Produto, TipoPedido TipoPedido, SemanaProducao Semana, string CodGrade);

/// <summary>Lembrado de um produto para o outro, ate o logoff.</summary>
public class UltimaInclusao
{
	/// <summary>Descricao: o mesmo tipo pode ter outro codigo em outra linha.</summary>
	public string? TipoPedido { get; set; }

	public string? CodSemana { get; set; }

	/// <summary>Preenchida a partir da primeira inclusao; depois acompanha o que for digitado.</summary>
	public IReadOnlyList<GradeTamanho>? Grade { get; set; }
}
