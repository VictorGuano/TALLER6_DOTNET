// SIGH - Hospital General Monster Salud
// Talleres Login y CRUD MVC con ASP.NET Core y SQL Server - Grupo GR07
// Subsistema de Seguridad
using Microsoft.EntityFrameworkCore;
using SIGH_DOTNET_GR07.Data;
using SIGH_DOTNET_GR07.Dtos;
using SIGH_DOTNET_GR07.Models;

namespace SIGH_DOTNET_GR07.Services;

/// <summary>
/// Arma el menú del usuario a partir de sus perfiles vigentes y decide si una ruta está permitida
/// (RF-SEG-003). Los permisos se leen en cada solicitud: una revocación rige desde la siguiente petición.
/// </summary>
public class MenuServicio(SighDbContext db)
{
    private static readonly Dictionary<string, string> IconosSistema = new()
    {
        ["PER"] = "bi-person-badge",
        ["SEG"] = "bi-shield-lock",
        ["REP"] = "bi-file-earmark-bar-graph",
        ["FIN"] = "bi-wallet2",
        ["HOS"] = "bi-hospital"
    };

    private static readonly Dictionary<string, string> IconosOpcion = new()
    {
        ["P001"] = "bi-building",
        ["P002"] = "bi-briefcase",
        ["P003"] = "bi-person-vcard",
        ["S001"] = "bi-people",
        ["S002"] = "bi-diagram-3",
        ["S003"] = "bi-journal-text",
        ["S004"] = "bi-person-check",
        ["R001"] = "bi-printer",
        ["P004"] = "bi-cash-stack",
        ["P005"] = "bi-receipt",
        ["P006"] = "bi-person-lines-fill",
        ["F001"] = "bi-bank",
        ["F002"] = "bi-credit-card-2-front",
        ["F003"] = "bi-box-seam",
        ["F004"] = "bi-graph-up",
        ["S005"] = "bi-hdd-stack",
        ["S006"] = "bi-person-badge",
        ["S007"] = "bi-ui-checks-grid",
        ["S008"] = "bi-key",
        ["H001"] = "bi-hospital",
        ["H002"] = "bi-heart-pulse",
        ["H003"] = "bi-clipboard-data"
    };

    /// <summary>
    /// Taller 6 - Opciones propias: pantallas de libre acceso para cualquier usuario autenticado.
    /// No dependen del perfil y se muestran siempre en la sección final «Opciones propias».
    /// </summary>
    public static readonly HashSet<string> OpcionesPropias = new() { "S008" };
    public const string SeccionPropias = "PRO";

    // Taller 5: orden de la pizarra (Personal, Finanzas, Seguridad, Gestión hospitalaria) y, dentro de cada
    // subsistema, primero las tablas básicas, luego los procesos y al final los reportes.
    private static readonly List<string> OrdenSistemas = new() { "PER", "FIN", "SEG", "HOS", "REP" };
    private static readonly List<string> OrdenGrupos = new() { "Adm. Tablas Básicas", "Procesos", "Reportes" };

    private static int Posicion(List<string> orden, string? valor)
    {
        int i = valor is null ? -1 : orden.IndexOf(valor);
        return i < 0 ? orden.Count : i;
    }

    /// <summary>Opciones permitidas: perfiles vigentes del usuario -> opciones vigentes de esos perfiles.</summary>
    public async Task<List<Opcion>> OpcionesPermitidasAsync(string codigoUsuario)
    {
        var codigos = from up in db.UsuPers
                      join op in db.OpcPers on up.CodigoPerfil equals op.CodigoPerfil
                      where up.CodigoUsuario == codigoUsuario && up.FechaRetiro == null && op.FechaRetiro == null
                      select op.CodigoOpcion;

        return await db.Opciones.AsNoTracking()
            .Include(o => o.Sistema)
            .Where(o => codigos.Contains(o.CodigoOpcion))
            .OrderBy(o => o.CodigoSistema).ThenBy(o => o.CodigoOpcion)
            .ToListAsync();
    }

    /// <summary>Menú agrupado por sistema, en el orden en que se muestra.</summary>
    public async Task<List<MenuSistema>> MenuAsync(string codigoUsuario)
    {
        var grupos = new List<MenuSistema>();
        var permitidas = (await OpcionesPermitidasAsync(codigoUsuario))
            .OrderBy(o => Posicion(OrdenSistemas, o.CodigoSistema))
            .ThenBy(o => Posicion(OrdenGrupos, o.Grupo))
            .ThenBy(o => o.CodigoOpcion);
        foreach (Opcion opcion in permitidas)
        {
            if (opcion.Padre is not null || string.IsNullOrWhiteSpace(opcion.UrlOpcion))
            {
                continue; // las acciones CRUD no son pantallas: no van en el menú
            }
            if (OpcionesPropias.Contains(opcion.CodigoOpcion))
            {
                continue; // va en la sección «Opciones propias», no en la de su subsistema
            }
            MenuSistema? grupo = grupos.FirstOrDefault(g => g.Codigo == opcion.CodigoSistema);
            if (grupo is null)
            {
                grupo = new MenuSistema(opcion.CodigoSistema, opcion.Sistema.DescripcionSistema,
                    IconosSistema.GetValueOrDefault(opcion.CodigoSistema, "bi-grid"), new List<OpcionMenu>());
                grupos.Add(grupo);
            }
            grupo.Opciones.Add(new OpcionMenu(opcion.CodigoOpcion, opcion.DescripcionOpcion, opcion.UrlOpcion ?? "/inicio",
                IconosOpcion.GetValueOrDefault(opcion.CodigoOpcion, "bi-box-arrow-in-right"), opcion.Grupo));
        }
        // Sección OPCIONES PROPIAS: siempre visible para cualquier usuario autenticado.
        var propias = new MenuSistema(SeccionPropias, "Opciones propias", "bi-person-gear", new List<OpcionMenu>());
        var libres = await db.Opciones.AsNoTracking()
            .Where(o => OpcionesPropias.Contains(o.CodigoOpcion))
            .OrderBy(o => o.CodigoOpcion).ToListAsync();
        foreach (Opcion o in libres)
        {
            propias.Opciones.Add(new OpcionMenu(o.CodigoOpcion, o.DescripcionOpcion, o.UrlOpcion ?? "/inicio",
                IconosOpcion.GetValueOrDefault(o.CodigoOpcion, "bi-person-gear"), "Mi cuenta"));
        }
        grupos.Add(propias);
        return grupos;
    }

    /// <summary>
    /// Opción que protege una ruta: la de URL más larga que sea prefijo de la ruta pedida.
    /// Ej.: /seguridad/usuarios/api/admin está protegida por S001 (/seguridad/usuarios).
    /// La comparación ignora mayúsculas porque el enrutamiento de ASP.NET Core también las ignora.
    /// </summary>
    public async Task<Opcion?> OpcionRequeridaAsync(string ruta)
    {
        var opciones = await db.Opciones.AsNoTracking().Include(o => o.Sistema)
            .Where(o => o.UrlOpcion != null && o.UrlOpcion != "")
            .Where(o => !OpcionesPropias.Contains(o.CodigoOpcion)) // Taller 6: acceso libre
            .ToListAsync();
        return opciones
            .Where(o => ruta.Equals(o.UrlOpcion, StringComparison.OrdinalIgnoreCase)
                        || ruta.StartsWith(o.UrlOpcion + "/", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(o => o.UrlOpcion!.Length)
            .FirstOrDefault();
    }

    /// <summary>
    /// Taller 5: acción CRUD que exige una petición a la API de una pantalla: POST crear, GET leer,
    /// PUT/PATCH actualizar y DELETE eliminar. Null si la pantalla no tiene acciones definidas.
    /// </summary>
    public async Task<Opcion?> AccionRequeridaAsync(Opcion pantalla, string metodo)
    {
        string? letra = metodo.ToUpperInvariant() switch
        {
            "POST" => "C",
            "GET" => "R",
            "PUT" or "PATCH" => "U",
            "DELETE" => "D",
            _ => null
        };
        if (letra is null)
        {
            return null;
        }
        return await db.Opciones.AsNoTracking().Include(o => o.Sistema)
            .FirstOrDefaultAsync(o => o.Padre == pantalla.CodigoOpcion && o.Accion == letra);
    }

    public async Task<bool> TieneOpcionAsync(string codigoUsuario, string codigoOpcion) =>
        await db.UsuPers.AnyAsync(up => up.CodigoUsuario == codigoUsuario && up.FechaRetiro == null
            && up.Perfil.Opciones.Any(op => op.CodigoOpcion == codigoOpcion && op.FechaRetiro == null));
}
