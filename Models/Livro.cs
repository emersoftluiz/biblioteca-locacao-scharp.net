using System.ComponentModel.DataAnnotations;

namespace BibliotecaLocacao.Models
{
    public class Livro
    {
        public int Id { get; set; }

        [Required]
        public string Titulo { get; set; }

        [Required]
        public string Autor { get; set; }

        public string Editora { get; set; }

        [Range(1000, 9999)]
        public int AnoPublicacao { get; set; }

        [Required]
        public string ISBN { get; set; }

        [Range(0, int.MaxValue)]
        public int QuantidadeDisponivel { get; set; }
    }
}
