using App.Services;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers
{
    public class OficinaController : Controller
    {
        private readonly Oficina _oficina;

        public OficinaController(Oficina oficina) => _oficina = oficina;

        public IActionResult Index() => View(_oficina.Trabalhos());

        /// <summary>Chamado no primeiro "Cortei": o plano deixa de poder mudar.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Iniciar(string id, string planoId) =>
            _oficina.Iniciar(id, planoId) ? Ok() : Conflict();
    }
}
