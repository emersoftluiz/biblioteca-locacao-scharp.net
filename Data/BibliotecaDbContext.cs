using BibliotecaLocacao.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaLocacao.Data
{
    public class BibliotecaDbContext : IdentityDbContext<Usuario>
    {
        public BibliotecaDbContext(DbContextOptions<BibliotecaDbContext> options)
            : base(options)
        {
        }

        public DbSet<Livro> Livros { get; set; }
        public DbSet<Locacao> Locacoes { get; set; }
    }
}
