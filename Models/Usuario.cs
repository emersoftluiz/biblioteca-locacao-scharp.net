using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace BibliotecaLocacao.Models
{
    public class Usuario : IdentityUser
    {
        [Required]
        public string Nome { get; set; }

        [Phone]
        public string Telefone { get; set; }

        [Required]
        public string TipoPerfil { get; set; } // "Admin" ou "Usuario"
    }
}
