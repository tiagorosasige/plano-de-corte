using App.Services;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers
{
    public class SobrasController : Controller
    {
        private readonly Oficina _oficina;

        public SobrasController(Oficina oficina) => _oficina = oficina;

        public IActionResult Index() => View(_oficina.Sobras());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Minimo(int minimoMm)
        {
            _oficina.GuardarAPartirDe(minimoMm);
            return RedirectToAction(nameof(Index));
        }
    }
}
