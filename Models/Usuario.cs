using SQLite;

namespace MVMaui.Models;

/// <summary>
/// Usuario autenticado localmente. Estrutura minima so para a tela de Login funcionar
/// (login/senha ja sincronizados previamente do servidor). Campos adicionais entram
/// conforme as proximas telas precisarem (ex: permissoes, vendedor/representante vinculado).
/// </summary>
[Table("Usuario")]
public class Usuario
{
	[PrimaryKey, AutoIncrement]
	public int Id { get; set; }

	public string Login { get; set; } = string.Empty;

	public string Senha { get; set; } = string.Empty;

	public string Nome { get; set; } = string.Empty;
}
