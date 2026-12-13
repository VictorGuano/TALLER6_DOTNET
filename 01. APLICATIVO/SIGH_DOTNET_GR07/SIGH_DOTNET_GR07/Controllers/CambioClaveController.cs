// SIGH - Hospital General Monster Salud
// Taller 5: Opciones por perfil con ASP.NET Core y SQL Server - Grupo GR07
// Subsistema de Seguridad - Proceso «Cambiar contraseña» (S008)
using Microsoft.AspNetCore.Mvc;
using SIGH_DOTNET_GR07.Dtos;
using SIGH_DOTNET_GR07.Services;

namespace SIGH_DOTNET_GR07.Controllers;

/// <summary>Datos que envía el formulario de cambio de contraseña.</summary>
public record CambioClaveDto(string? Actual, string? Nueva, string? Confirmacion);

/// <summary>Página CambiarClave.cshtml y su API JSON. El permiso S008 lo verifica el SeguridadFiltro.</summary>
public class CambioClaveController(CambioClaveServicio servicio) : Controller
{
    [HttpGet("/seguridad/cambiar-clave")]
    public IActionResult Index()
    {
        ViewData["Titulo"] = "Cambiar contraseña";
        ViewData["Activo"] = "S008";
        return View("~/Views/Seguridad/CambiarClave.cshtml");
    }

    [HttpPost("/seguridad/cambiar-clave/api")]
    public async Task<MensajeDto> Cambiar([FromBody] CambioClaveDto datos)
    {
        string usuario = UsuarioSesion.Desde(User)!.CodigoUsuario;
        await servicio.CambiarAsync(usuario, datos.Actual, datos.Nueva, datos.Confirmacion, SeguridadUtil.IpCliente(HttpContext));
        return new MensajeDto("Contraseña actualizada");
    }
}
