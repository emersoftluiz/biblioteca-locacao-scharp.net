using BibliotecaLocacao.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaLocacao.Controllers
{
    [Authorize(Roles = "Admin")]
    public class RelatoriosController : Controller
    {
        private readonly BibliotecaDbContext _context;

        public RelatoriosController(BibliotecaDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> LivrosMaisLocados()
        {
            var dados = await _context.Locacoes
                .GroupBy(l => l.Livro.Titulo)
                .Select(g => new { Livro = g.Key, Total = g.Count() })
                .OrderByDescending(g => g.Total)
                .ToListAsync();

            return View(dados);
        }

        public async Task<IActionResult> UsuariosComMaisEmprestimos()
        {
            var dados = await _context.Locacoes
                .GroupBy(l => l.Usuario.UserName)
                .Select(g => new { Usuario = g.Key, Total = g.Count() })
                .OrderByDescending(g => g.Total)
                .ToListAsync();

            return View(dados);
        }

        public async Task<IActionResult> StatusLocacoes()
        {
            var dados = await _context.Locacoes
                .GroupBy(l => l.Status)
                .Select(g => new { Status = g.Key, Total = g.Count() })
                .ToListAsync();

            return View(dados);
        }
    }
}