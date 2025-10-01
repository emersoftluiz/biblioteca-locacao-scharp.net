using BibliotecaLocacao.Data;
using BibliotecaLocacao.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaLocacao.Controllers
{
    [Authorize]
    public class LivrosController : Controller
    {
        private readonly BibliotecaDbContext _context;

        public LivrosController(BibliotecaDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string busca)
        {
            var livros = from l in _context.Livros select l;

            if (!string.IsNullOrEmpty(busca))
            {
                livros = livros.Where(l => l.Titulo.Contains(busca) || l.Autor.Contains(busca) || l.ISBN.Contains(busca));
            }

            return View(await livros.ToListAsync());
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Livro livro)
        {
            if (ModelState.IsValid)
            {
                _context.Add(livro);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(livro);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var livro = await _context.Livros.FindAsync(id);
            if (livro == null) return NotFound();
            return View(livro);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, Livro livro)
        {
            if (id != livro.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(livro);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(livro);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var livro = await _context.Livros.FindAsync(id);
            if (livro == null) return NotFound();
            return View(livro);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var livro = await _context.Livros.FindAsync(id);
            if (livro == null) return NotFound();

            // Verifica se há locações pendentes para este livro
            bool possuiLocacoesPendentes = await _context.Locacoes
                .AnyAsync(l => l.LivroId == id && l.Status == "Pendente");

            if (possuiLocacoesPendentes)
            {
                TempData["ErroExclusao"] = "Este livro não pode ser excluído pois está vinculado a uma locação pendente.";
                return RedirectToAction("Delete", new { id });
            }

            _context.Livros.Remove(livro);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}