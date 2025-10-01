using BibliotecaLocacao.Data;
using BibliotecaLocacao.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaLocacao.Controllers
{
    [Authorize]
    public class LocacoesController : Controller
    {
        private readonly BibliotecaDbContext _context;

        public LocacoesController(BibliotecaDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var usuarioLogado = User.Identity?.Name;

            var usuario = await _context.Users.FirstOrDefaultAsync(u => u.UserName == usuarioLogado);
            if (usuario == null) return Unauthorized();

            IQueryable<Locacao> locacoesQuery = _context.Locacoes
                .Include(l => l.Livro)
                .Include(l => l.Usuario);

            if (!User.IsInRole("Admin"))
            {
                locacoesQuery = locacoesQuery.Where(l => l.UsuarioId == usuario.Id);
            }

            var locacoes = await locacoesQuery.ToListAsync();
            return View(locacoes);
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            ViewBag.Livros = _context.Livros.Where(l => l.QuantidadeDisponivel > 0).ToList();
            ViewBag.Usuarios = _context.Users.ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Locacao locacao)
        {
            var livro = await _context.Livros.FindAsync(locacao.LivroId);
            if (livro == null || livro.QuantidadeDisponivel <= 0)
            {
                ModelState.AddModelError("", "Livro indisponível.");
                ViewBag.Livros = _context.Livros.Where(l => l.QuantidadeDisponivel > 0).ToList();
                ViewBag.Usuarios = _context.Users.ToList();
                return View(locacao);
            }

            // Define a data de retirada
            locacao.DataRetirada = DateTime.Now;

            // Validação: data prevista não pode ser menor que a retirada
            if (locacao.DataDevolucaoPrevista < locacao.DataRetirada.Date)
            {
                ModelState.AddModelError("", "A data de devolução prevista não pode ser anterior à data de retirada.");
                ViewBag.Livros = _context.Livros.Where(l => l.QuantidadeDisponivel > 0).ToList();
                ViewBag.Usuarios = _context.Users.ToList();
                return View(locacao);
            }

            // Verifica se o mesmo usuário já tem uma locação pendente do mesmo livro
            bool jaLocado = await _context.Locacoes.AnyAsync(l =>
                l.LivroId == locacao.LivroId &&
                l.UsuarioId == locacao.UsuarioId &&
                l.Status == "Pendente");

            if (jaLocado)
            {
                ModelState.AddModelError("", "Este usuário já possui uma locação pendente deste livro.");
                ViewBag.Livros = _context.Livros.Where(l => l.QuantidadeDisponivel > 0).ToList();
                ViewBag.Usuarios = _context.Users.ToList();
                return View(locacao);
            }

            locacao.DataRetirada = DateTime.Now;
            locacao.Status = "Pendente";
            livro.QuantidadeDisponivel--;

            _context.Add(locacao);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Devolver(int id)
        {
            var locacao = await _context.Locacoes.Include(l => l.Livro).FirstOrDefaultAsync(l => l.Id == id);
            if (locacao == null || locacao.Status == "Devolvido") return NotFound();

            locacao.DataDevolucaoReal = DateTime.Now;
            locacao.Status = "Devolvido";

            var diasAtraso = (locacao.DataDevolucaoReal.Value - locacao.DataDevolucaoPrevista).Days;
            locacao.Multa = diasAtraso > 0 ? diasAtraso * 1.00m : 0;

            locacao.Livro.QuantidadeDisponivel++;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [Authorize]
        public async Task<IActionResult> Renovar(int id)
        {
            var locacao = await _context.Locacoes.FirstOrDefaultAsync(l => l.Id == id);
            if (locacao == null || locacao.Status != "Pendente") return NotFound();

            var usuarioLogado = User.Identity?.Name;
            var usuario = await _context.Users.FirstOrDefaultAsync(u => u.UserName == usuarioLogado);
            if (usuario == null || (!User.IsInRole("Admin") && locacao.UsuarioId != usuario.Id))
                return Forbid();

            locacao.DataDevolucaoPrevista = locacao.DataDevolucaoPrevista.AddDays(7);

            await _context.SaveChangesAsync();
            TempData["MensagemRenovacao"] = "Empréstimo renovado com sucesso!";
            TempData["LocacaoRenovadaId"] = locacao.Id;
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RelatorioDevolucoes()
        {
            var devolucoes = await _context.Locacoes
                .Include(l => l.Livro)
                .Include(l => l.Usuario)
                .Where(l => l.Status == "Devolvido")
                .OrderByDescending(l => l.DataDevolucaoReal)
                .ToListAsync();

            return View(devolucoes);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Dashboard()
        {
            var livrosMaisLocados = await _context.Locacoes
                .GroupBy(l => l.Livro.Titulo)
                .Select(g => new
                {
                    Titulo = g.Key,
                    Quantidade = g.Count()
                })
                .OrderByDescending(g => g.Quantidade)
                .Take(10)
                .ToListAsync();

            var usuariosMaisAtivos = await _context.Locacoes
                .GroupBy(l => l.Usuario.Nome)
                .Select(g => new
                {
                    Nome = g.Key,
                    Quantidade = g.Count()
                })
                .OrderByDescending(g => g.Quantidade)
                .Take(10)
                .ToListAsync();

            var statusDistribuicao = await _context.Locacoes
                .GroupBy(l => l.Status)
                .Select(g => new
                {
                    Status = g.Key,
                    Quantidade = g.Count()
                })
                .ToListAsync();

            ViewBag.LivrosMaisLocados = livrosMaisLocados;
            ViewBag.UsuariosMaisAtivos = usuariosMaisAtivos;
            ViewBag.StatusDistribuicao = statusDistribuicao;

            return View("~/Views/Relatorios/Dashboard.cshtml");
        }
    }
}