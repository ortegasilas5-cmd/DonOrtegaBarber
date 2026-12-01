
namespace SalaoBeleza.Models
{
    public class AdminUsuarioViewModel
    {
        public int Id { get; set; }

        public string Nome { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Funcao { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public List<string> FuncoesDisponiveis { get; set; } = new();
    }
}
