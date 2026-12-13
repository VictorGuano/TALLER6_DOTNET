// SIGH - Hospital General Monster Salud
// Taller 5: Opciones por perfil con ASP.NET Core y SQL Server - Grupo GR07
// Subsistema de Seguridad - Proceso «Cambiar contraseña» (S008)
using Microsoft.EntityFrameworkCore;
using SIGH_DOTNET_GR07.Data;
using SIGH_DOTNET_GR07.Models;

namespace SIGH_DOTNET_GR07.Services;

/// <summary>
/// El usuario que inició sesión cambia su propia contraseña: debe escribir la actual, y la nueva
/// cumple la política del hospital (8 a 64 caracteres, letras y números) y es distinta a la anterior.
/// Se guarda solo el hash SHA-256 y el cambio queda en la auditoría.
/// </summary>
public class CambioClaveServicio(SighDbContext db, AuditoriaServicio auditoria)
{
    public async Task CambiarAsync(string codigoUsuario, string? actual, string? nueva, string? confirmacion, string? ip)
    {
        Usuario usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.CodigoUsuario == codigoUsuario)
            ?? throw new ReglaNegocioException("El usuario no existe.");
        if (string.IsNullOrEmpty(actual) || !SeguridadUtil.Coincide(actual, usuario.Password))
        {
            await auditoria.RegistrarYGuardarAsync(codigoUsuario, "CAMBIAR CONTRASEÑA", "FALLIDO", "La contraseña actual no es correcta", ip);
            throw new ReglaNegocioException("La contraseña actual no es correcta.");
        }
        if (nueva is null || nueva != confirmacion)
        {
            throw new ReglaNegocioException("La nueva contraseña y su confirmación no coinciden.");
        }
        string? error = SeguridadUtil.ValidarPolitica(nueva);
        if (error is not null)
        {
            throw new ReglaNegocioException(error);
        }
        if (SeguridadUtil.Coincide(nueva, usuario.Password))
        {
            throw new ReglaNegocioException("La nueva contraseña debe ser diferente a la actual.");
        }
        usuario.Password = SeguridadUtil.Sha256(nueva);
        usuario.FechaModificacion = DateTime.Now;
        await auditoria.RegistrarAsync(codigoUsuario, "CAMBIAR CONTRASEÑA", "EXITOSO", "El usuario cambió su contraseña", ip);
        await db.SaveChangesAsync();
    }
}
