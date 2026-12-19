using App.Models;
using App.Services;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers
{
    public class TrabalhoController : Controller
    {
        private readonly Oficina _oficina;

        public TrabalhoController(Oficina oficina) => _oficina = oficina;

        public IActionResult Index() => View();

        public IActionResult Clientes(string? q) => Json(_oficina.BuscarClientes(q ?? ""));

        public IActionResult Produtos(string? q) => Json(_oficina.BuscarProdutos(q ?? ""));

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Salvar([FromBody] NovoTrabalho novo)
        {
            var (id, erro) = _oficina.Salvar(novo);
            return erro == null ? Json(new { id }) : BadRequest(new { erro });
        }
    }
}
