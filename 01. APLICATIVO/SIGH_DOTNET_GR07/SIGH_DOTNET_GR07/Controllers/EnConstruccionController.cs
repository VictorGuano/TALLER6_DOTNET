// SIGH - Hospital General Monster Salud
// Taller 5: Opciones por perfil con ASP.NET Core y SQL Server - Grupo GR07
// Opciones del menú que aún no tienen pantalla propia
using Microsoft.AspNetCore.Mvc;
using SIGH_DOTNET_GR07.Models;
using SIGH_DOTNET_GR07.Services;

namespace SIGH_DOTNET_GR07.Controllers;

/// <summary>
/// Procesos y tablas que ya están en XEOPC_OPCIO (y por eso aparecen en el menú dinámico y en
/// Administrar perfiles) pero cuya pantalla aún no se desarrolla: todas muestran EnConstruccion.cshtml.
/// El SeguridadFiltro ya verificó que el perfil del usuario tenga la opción.
/// Al crear la pantalla real de una opción, quite su ruta de esta lista.
/// </summary>
public class EnConstruccionController(MenuServicio menu) : Controller
{
    // Personal
    [HttpGet("/personal/tipo-personal")]
    [HttpGet("/personal/rol-pago")]
    [HttpGet("/personal/factura")]
    // Finanzas
    [HttpGet("/finanzas/bancos")]
    [HttpGet("/finanzas/tipo-cuentas")]
    [HttpGet("/finanzas/productos")]
    [HttpGet("/finanzas/reportes")]
    // Seguridad
    [HttpGet("/seguridad/sistemas")]
    [HttpGet("/seguridad/perfiles-tabla")]
    [HttpGet("/seguridad/opciones")]
    // Gestión hospitalaria
    [HttpGet("/hospital/hospitales")]
    [HttpGet("/hospital/especialidades")]
    [HttpGet("/hospital/reportes")]
    public async Task<IActionResult> Index()
    {
        Opcion? opcion = await menu.OpcionRequeridaAsync(Request.Path.Value ?? "/");
        ViewData["Titulo"] = opcion?.DescripcionOpcion ?? "En construcción";
        ViewData["Activo"] = opcion?.CodigoOpcion ?? "";
        ViewData["Subsistema"] = opcion is null ? "" : opcion.Sistema.DescripcionSistema
            + (opcion.Grupo is not null ? " · " + opcion.Grupo : "");
        return View("~/Views/Shared/EnConstruccion.cshtml");
    }
}
