using App.Services;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers
{
    public class PlanoDeCorteController : Controller
    {
        private readonly Oficina _oficina;

        public PlanoDeCorteController(Oficina oficina) => _oficina = oficina;

        public IActionResult Index() => View(_oficina.Trabalhos());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cortar(string id, string planoId, string? voltar)
        {
            _oficina.Concluir(id, planoId);
            return Redirect(voltar == "oficina" ? "/Oficina" : $"/#{Uri.EscapeDataString(id)}");
        }

        /// <summary>Se o corte já começou, nada é apagado e volta para o plano.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Excluir(string id) =>
            Redirect(_oficina.Excluir(id) ? "/" : $"/#{Uri.EscapeDataString(id)}");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Recalcular(string id)
        {
            _oficina.Recalcular(id);
            return Redirect($"/#{Uri.EscapeDataString(id)}");
        }
    }
}
