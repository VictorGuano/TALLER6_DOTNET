// SIGH - Hospital General Monster Salud
// Talleres Login y CRUD MVC con ASP.NET Core y SQL Server - Grupo GR07
// Crea la base y carga los datos iniciales al arrancar (sin ejecutar scripts .sql).
using Microsoft.EntityFrameworkCore;

namespace SIGH_DOTNET_GR07.Data;

/// <summary>
/// Igual que Hibernate con ddl-auto=update en Java: si la base bd_monster_gr07 no existe
/// (o existe vacía), EnsureCreated la crea con todas las tablas a partir de las clases del
/// modelo y del SighDbContext. Después se insertan los datos base solo si faltan
/// (INSERT ... WHERE NOT EXISTS), así que se puede ejecutar en cada arranque sin duplicar nada.
/// Contraseña de los usuarios de prueba: Monster2026 (SHA-256).
/// </summary>
public static class DatosIniciales
{
    private const string HashMonster2026 = "eae5f19894f1c02d982e2df6434b2dcbf4844a6afa52b96bd2fac1dc6c6ede38";

    public static void Inicializar(SighDbContext db, ILogger logger)
    {
        bool creada = db.Database.EnsureCreated();
        if (creada)
        {
            logger.LogInformation("[SIGH] Base de datos creada a partir del modelo de Entity Framework");
        }

        int total = 0;
        foreach (string sql in Sentencias())
        {
            total += Math.Max(0, db.Database.ExecuteSqlRaw(sql));
        }
        logger.LogInformation("[SIGH] Datos iniciales: {Total} registros nuevos", total);
    }

    private static IEnumerable<string> Sentencias()
    {
        // ---------- Datos ampliados del empleado (Taller 3, igual que en Java) ----------
        // Si la base ya existía, EnsureCreated no agrega tablas ni columnas nuevas: se crean aquí solo si faltan.
        yield return """
            IF OBJECT_ID(N'PETSA_TIPSA', N'U') IS NULL
            CREATE TABLE PETSA_TIPSA (
                PETSA_CODIGO varchar(3)  NOT NULL CONSTRAINT PK_PETSA_TIPSA PRIMARY KEY,
                PETSA_DESCRI varchar(10) NOT NULL
            )
            """;
        yield return """
            IF OBJECT_ID(N'PENIV_NIVEL', N'U') IS NULL
            CREATE TABLE PENIV_NIVEL (
                PENIV_CODIGO char(1)     NOT NULL CONSTRAINT PK_PENIV_NIVEL PRIMARY KEY,
                PENIV_DESCRI varchar(40) NOT NULL
            )
            """;
        yield return """
            IF OBJECT_ID(N'PEPAR_PAREN', N'U') IS NULL
            CREATE TABLE PEPAR_PAREN (
                PEPAR_CODIGO char(1)     NOT NULL CONSTRAINT PK_PEPAR_PAREN PRIMARY KEY,
                PEPAR_DESCRI varchar(20) NOT NULL
            )
            """;
        yield return "IF COL_LENGTH('PEEMP_EMPLE', 'PETSA_CODIGO') IS NULL ALTER TABLE PEEMP_EMPLE ADD PETSA_CODIGO varchar(3) NULL";
        yield return "IF COL_LENGTH('PEEMP_EMPLE', 'PEEMP_PESO') IS NULL ALTER TABLE PEEMP_EMPLE ADD PEEMP_PESO decimal(5,2) NULL";
        yield return "IF COL_LENGTH('PEEMP_EMPLE', 'PEEMP_ESTATU') IS NULL ALTER TABLE PEEMP_EMPLE ADD PEEMP_ESTATU decimal(3,2) NULL";
        yield return """
            IF OBJECT_ID(N'FK_TSA_EMP', N'F') IS NULL
            ALTER TABLE PEEMP_EMPLE ADD CONSTRAINT FK_TSA_EMP FOREIGN KEY (PETSA_CODIGO) REFERENCES PETSA_TIPSA (PETSA_CODIGO)
            """;
        yield return """
            IF OBJECT_ID(N'PEACA_ACADE', N'U') IS NULL
            CREATE TABLE PEACA_ACADE (
                PEACA_CODIGO int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PEACA_ACADE PRIMARY KEY,
                PEEMP_CODIGO char(10)     NOT NULL,
                PENIV_CODIGO char(1)      NOT NULL,
                PEACA_INSTIT varchar(100) NOT NULL,
                PEACA_TITULO varchar(100) NOT NULL,
                CONSTRAINT FK_EMP_ACA FOREIGN KEY (PEEMP_CODIGO) REFERENCES PEEMP_EMPLE (PEEMP_CODIGO),
                CONSTRAINT FK_NIV_ACA FOREIGN KEY (PENIV_CODIGO) REFERENCES PENIV_NIVEL (PENIV_CODIGO)
            )
            """;
        yield return """
            IF OBJECT_ID(N'PEFAM_FAMIL', N'U') IS NULL
            CREATE TABLE PEFAM_FAMIL (
                PEFAM_CODIGO int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PEFAM_FAMIL PRIMARY KEY,
                PEEMP_CODIGO char(10)    NOT NULL,
                PEPAR_CODIGO char(1)     NOT NULL,
                PEFAM_APELLI varchar(60) NOT NULL,
                PEFAM_NOMBRE varchar(60) NOT NULL,
                PEFAM_FECNAC date        NOT NULL,
                CONSTRAINT FK_EMP_FAM FOREIGN KEY (PEEMP_CODIGO) REFERENCES PEEMP_EMPLE (PEEMP_CODIGO),
                CONSTRAINT FK_PAR_FAM FOREIGN KEY (PEPAR_CODIGO) REFERENCES PEPAR_PAREN (PEPAR_CODIGO)
            )
            """;

        // ---------- Tabla de fotos de empleados (si la base ya existía, EnsureCreated no la agrega) ----------
        yield return """
            IF OBJECT_ID(N'PEFOT_FOTO', N'U') IS NULL
            CREATE TABLE PEFOT_FOTO (
                PEEMP_CODIGO char(10)       NOT NULL CONSTRAINT PK_PEFOT_FOTO PRIMARY KEY,
                PEFOT_IMAGEN varbinary(max) NOT NULL,
                PEFOT_TIPO   varchar(20)    NOT NULL,
                PEFOT_FECHA  datetime2      NOT NULL,
                CONSTRAINT FK_EMP_FOT FOREIGN KEY (PEEMP_CODIGO) REFERENCES PEEMP_EMPLE (PEEMP_CODIGO)
            )
            """;

        // ---------- Catálogos ----------
        yield return """
            INSERT INTO XEEST_ESTAD (XEEST_CODIGO, XEEST_DESCRI)
            SELECT v.c, v.d FROM (VALUES ('A', 'ACTIVO'), ('I', 'INACTIVO'), ('B', 'BLOQUEADO')) AS v(c, d)
            WHERE NOT EXISTS (SELECT 1 FROM XEEST_ESTAD t WHERE t.XEEST_CODIGO = v.c)
            """;
        yield return """
            INSERT INTO PEGEN_GENER (PEGEN_CODIGO, PEGEN_DESCRI)
            SELECT v.c, v.d FROM (VALUES ('M', N'Masculino'), ('F', N'Femenino')) AS v(c, d)
            WHERE NOT EXISTS (SELECT 1 FROM PEGEN_GENER t WHERE t.PEGEN_CODIGO = v.c)
            """;
        yield return """
            INSERT INTO PEESC_ESTCI (PEESC_CODIGO, PEESC_DESCRI)
            SELECT v.c, v.d FROM (VALUES ('S', N'Soltero/a'), ('C', N'Casado/a'), ('D', N'Divorciado/a'),
                                         ('V', N'Viudo/a'), ('U', N'Unión de hecho')) AS v(c, d)
            WHERE NOT EXISTS (SELECT 1 FROM PEESC_ESTCI t WHERE t.PEESC_CODIGO = v.c)
            """;

        yield return """
            INSERT INTO PETSA_TIPSA (PETSA_CODIGO, PETSA_DESCRI)
            SELECT v.c, v.d FROM (VALUES ('A+', 'A+'), ('A-', 'A-'), ('B+', 'B+'), ('B-', 'B-'),
                                         ('AB+', 'AB+'), ('AB-', 'AB-'), ('O+', 'O+'), ('O-', 'O-')) AS v(c, d)
            WHERE NOT EXISTS (SELECT 1 FROM PETSA_TIPSA t WHERE t.PETSA_CODIGO = v.c)
            """;
        yield return """
            INSERT INTO PENIV_NIVEL (PENIV_CODIGO, PENIV_DESCRI)
            SELECT v.c, v.d FROM (VALUES ('1', 'Bachillerato'), ('2', N'Técnico / Tecnológico'), ('3', 'Tercer nivel'),
                                         ('4', 'Cuarto nivel')) AS v(c, d)
            WHERE NOT EXISTS (SELECT 1 FROM PENIV_NIVEL t WHERE t.PENIV_CODIGO = v.c)
            """;
        yield return """
            INSERT INTO PEPAR_PAREN (PEPAR_CODIGO, PEPAR_DESCRI)
            SELECT v.c, v.d FROM (VALUES ('P', 'Padre'), ('M', 'Madre'), ('C', N'Cónyuge'), ('H', 'Hijo/a'),
                                         ('E', 'Hermano/a'), ('O', 'Otro')) AS v(c, d)
            WHERE NOT EXISTS (SELECT 1 FROM PEPAR_PAREN t WHERE t.PEPAR_CODIGO = v.c)
            """;

        // ---------- Departamentos y cargos (listbox del Taller 1) ----------
        yield return """
            INSERT INTO PEDEP_DEPAR (PEDEP_CODIGO, PEDEP_DESCRI)
            SELECT v.c, v.d FROM (VALUES ('ADM', N'Administración'), ('CEX', N'Consulta externa'), ('EME', N'Emergencia'),
                                         ('HOS', N'Hospitalización'), ('LAB', N'Laboratorio'), ('IMA', N'Imagenología'),
                                         ('FAR', N'Farmacia'), ('QUI', N'Quirófano'), ('FAC', N'Facturación')) AS v(c, d)
            WHERE NOT EXISTS (SELECT 1 FROM PEDEP_DEPAR t WHERE t.PEDEP_CODIGO = v.c)
            """;
        yield return """
            INSERT INTO PECAR_CARGO (PEDEP_CODIGO, PECAR_CODIGO, PECAR_DESCRI)
            SELECT v.dep, v.car, v.d FROM (VALUES ('ADM', 'ADS', N'Administrador de sistemas'), ('CEX', 'MED', N'Médico'),
                                                  ('HOS', 'ENF', N'Enfermero/a'), ('FAR', 'FAR', N'Farmacéutico/a')) AS v(dep, car, d)
            WHERE NOT EXISTS (SELECT 1 FROM PECAR_CARGO t WHERE t.PEDEP_CODIGO = v.dep AND t.PECAR_CODIGO = v.car)
            """;

        // ---------- Empleados ----------
        yield return """
            INSERT INTO PEEMP_EMPLE (PEEMP_CODIGO, PEGEN_CODIGO, PEESC_CODIGO, PEDEP_CODIGO, PECAR_CODIGO, PEEMP_CEDULA,
                                     PEEMP_APELLI, PEEMP_NOMBRE, PEEMP_FECNAC, PEEMP_EMAIL, PEEMP_TELEFO, PEEMP_DIRECC,
                                     PEEMP_REGPRO, PEEMP_ESTADO)
            SELECT v.* FROM (VALUES
              ('EMP0000001', 'M', 'C', 'ADM', 'ADS', '1712345678', N'PEREZ LOPEZ', N'JUAN CARLOS', CAST('1988-04-12' AS DATE),
               'jperez@monstersalud.ec', '0991234567', N'Av. Amazonas N24-15, Quito', NULL, 'A'),
              ('EMP0000002', 'F', 'S', 'CEX', 'MED', '1723456789', N'TORRES VACA', N'MARIA JOSE', CAST('1990-09-03' AS DATE),
               'mtorres@monstersalud.ec', '0987654321', N'Calle Rio Coca E5-20, Quito', 'MSP-17-04521', 'A'),
              ('EMP0000003', 'F', 'C', 'HOS', 'ENF', '1734567890', N'GUERRERO PAZ', N'ANA LUCIA', CAST('1993-01-25' AS DATE),
               'aguerrero@monstersalud.ec', '0976543210', N'Av. 6 de Diciembre, Quito', 'MSP-17-08830', 'A'),
              ('EMP0000004', 'M', 'S', 'FAR', 'FAR', '1745678901', N'ANDRADE SALAZAR', N'LUIS FERNANDO', CAST('1985-11-30' AS DATE),
               'landrade@monstersalud.ec', '0965432109', N'Sangolqui, Pichincha', 'MSP-17-01177', 'A'),
              ('EMP0000005', 'F', 'S', 'CEX', 'MED', '1756789012', N'MORALES CEVALLOS', N'DIANA CAROLINA', CAST('1991-06-14' AS DATE),
               'dmorales@monstersalud.ec', '0954321098', N'Cumbaya, Quito', 'MSP-17-06612', 'A'),
              ('EMP0000006', 'M', 'C', 'HOS', 'ENF', '1767890123', N'CHAVEZ ORTIZ', N'PABLO ANDRES', CAST('1995-02-08' AS DATE),
               'pchavez@monstersalud.ec', '0943210987', N'Conocoto, Quito', 'MSP-17-09105', 'A')
            ) AS v(cod, gen, esc, dep, car, ced, ape, nom, fec, mail, tel, dir, reg, est)
            WHERE NOT EXISTS (SELECT 1 FROM PEEMP_EMPLE t WHERE t.PEEMP_CODIGO = v.cod)
            """;

        // ---------- Seguridad: perfiles, usuarios, sistemas, opciones y permisos ----------
        yield return """
            INSERT INTO XEPER_PERFI (XEPER_CODIGO, XEPER_DESCRI, XEPER_OBSERV)
            SELECT v.c, v.d, v.o FROM (VALUES
              ('ADM', N'ADMINISTRADOR DEL SISTEMA', N'Gestiona usuarios, perfiles, opciones y auditoría'),
              ('MED', N'MEDICO', N'Atiende consultas, emite recetas y ordena exámenes'),
              ('ENF', N'ENFERMERO', N'Registra signos vitales y apoya la atención'),
              ('FAR', N'FARMACEUTICO', N'Dispensa recetas y controla inventario')) AS v(c, d, o)
            WHERE NOT EXISTS (SELECT 1 FROM XEPER_PERFI t WHERE t.XEPER_CODIGO = v.c)
            """;
        yield return $"""
            INSERT INTO XEUSU_USUAR (XEUSU_CODIGO, PEEMP_CODIGO, XEEST_CODIGO, XEUSU_PASSWO, XEUSU_INTFAL, XEUSU_FECCRE, XEUSU_PIEFIR)
            SELECT v.u, v.e, 'A', '{HashMonster2026}', 0, GETDATE(), v.p FROM (VALUES
              ('admin', 'EMP0000001', N'Administrador del SIGH'),
              ('mtorres', 'EMP0000002', N'Dra. María José Torres - Medicina General'),
              ('aguerrero', 'EMP0000003', N'Lcda. Ana Guerrero - Enfermería'),
              ('landrade', 'EMP0000004', N'Q.F. Luis Andrade - Farmacia'),
              -- Taller 4: cuentas sin perfil para probar la asignación de usuarios a perfil
              ('dmorales', 'EMP0000005', N'Dra. Diana Morales - Consulta externa'),
              ('pchavez', 'EMP0000006', N'Lcdo. Pablo Chávez - Hospitalización')) AS v(u, e, p)
            WHERE NOT EXISTS (SELECT 1 FROM XEUSU_USUAR t WHERE t.XEUSU_CODIGO = v.u)
            """;
        yield return """
            INSERT INTO XEUXP_USUPE (XEUSU_CODIGO, XEPER_CODIGO, XEUXP_FECASI)
            SELECT v.u, v.p, GETDATE() FROM (VALUES ('admin', 'ADM'), ('mtorres', 'MED'), ('aguerrero', 'ENF'),
                                                     ('landrade', 'FAR')) AS v(u, p)
            WHERE NOT EXISTS (SELECT 1 FROM XEUXP_USUPE t WHERE t.XEUSU_CODIGO = v.u AND t.XEPER_CODIGO = v.p)
            """;
        yield return """
            INSERT INTO XESIS_SISTE (XESIS_CODIGO, XESIS_DESCRI)
            SELECT v.c, v.d FROM (VALUES ('SEG', N'SEGURIDAD'), ('PER', N'PERSONAL'), ('REP', N'REPORTES')) AS v(c, d)
            WHERE NOT EXISTS (SELECT 1 FROM XESIS_SISTE t WHERE t.XESIS_CODIGO = v.c)
            """;
        yield return """
            INSERT INTO XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI, XEOPC_URL)
            SELECT v.c, v.s, v.d, v.u FROM (VALUES
              ('S001', 'SEG', N'Administrar usuarios', '/seguridad/usuarios'),
              ('S002', 'SEG', N'Administrar perfiles', '/seguridad/perfiles'),
              ('S003', 'SEG', N'Consultar auditoría', '/seguridad/auditoria'),
              ('S004', 'SEG', N'Asignar usuarios a perfil', '/seguridad/asignacion'),
              ('P001', 'PER', N'Administrar departamentos', '/personal/departamentos'),
              ('P002', 'PER', N'Administrar cargos', '/personal/cargos'),
              ('P003', 'PER', N'Mantenimiento de empleados', '/personal/empleados'),
              ('R001', 'REP', N'Reportes de personal', '/reportes')) AS v(c, s, d, u)
            WHERE NOT EXISTS (SELECT 1 FROM XEOPC_OPCIO t WHERE t.XEOPC_CODIGO = v.c)
            """;
        yield return """
            INSERT INTO XEOXP_OPCPE (XEPER_CODIGO, XEOPC_CODIGO, XEOXP_FECASI)
            SELECT 'ADM', v.o, GETDATE() FROM (VALUES ('S001'), ('S002'), ('S003'), ('P001'), ('P002'), ('P003'), ('R001'),
                                                    ('S004')) AS v(o)
            WHERE NOT EXISTS (SELECT 1 FROM XEOXP_OPCPE t WHERE t.XEPER_CODIGO = 'ADM' AND t.XEOPC_CODIGO = v.o)
            """;
        // ---------- Taller 5: permisos jerárquicos (subsistema -> grupo -> opción -> acción CRUD) ----------
        // Si la base ya existía, EnsureCreated no agrega las columnas nuevas de XEOPC_OPCIO: se crean aquí.
        yield return "IF COL_LENGTH('XEOPC_OPCIO', 'XEOPC_PADRE') IS NULL ALTER TABLE XEOPC_OPCIO ADD XEOPC_PADRE char(4) NULL";
        yield return "IF COL_LENGTH('XEOPC_OPCIO', 'XEOPC_GRUPO') IS NULL ALTER TABLE XEOPC_OPCIO ADD XEOPC_GRUPO varchar(30) NULL";
        yield return "IF COL_LENGTH('XEOPC_OPCIO', 'XEOPC_ACCION') IS NULL ALTER TABLE XEOPC_OPCIO ADD XEOPC_ACCION char(1) NULL";
        // Subsistemas de la pizarra: Personal, Finanzas, Seguridad y Gestión hospitalaria.
        yield return """
            INSERT INTO XESIS_SISTE (XESIS_CODIGO, XESIS_DESCRI)
            SELECT v.c, v.d FROM (VALUES ('FIN', N'FINANZAS'), ('HOS', N'GESTIÓN HOSPITALARIA')) AS v(c, d)
            WHERE NOT EXISTS (SELECT 1 FROM XESIS_SISTE t WHERE t.XESIS_CODIGO = v.c)
            """;
        // Pantallas nuevas (con URL). Las que aún no existen abren la vista «En construcción».
        yield return """
            INSERT INTO XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI, XEOPC_URL, XEOPC_GRUPO)
            SELECT v.c, v.s, v.d, v.u, v.g FROM (VALUES
              ('P004', 'PER', N'Rol de pagos', '/personal/rol-pago', N'Procesos'),
              ('P005', 'PER', N'Emitir factura', '/personal/factura', N'Procesos'),
              ('P006', 'PER', N'Tipo de personal', '/personal/tipo-personal', N'Adm. Tablas Básicas'),
              ('F001', 'FIN', N'Bancos', '/finanzas/bancos', N'Adm. Tablas Básicas'),
              ('F002', 'FIN', N'Tipos de cuenta', '/finanzas/tipo-cuentas', N'Adm. Tablas Básicas'),
              ('F003', 'FIN', N'Productos', '/finanzas/productos', N'Adm. Tablas Básicas'),
              ('F004', 'FIN', N'Reportes financieros', '/finanzas/reportes', N'Reportes'),
              ('S005', 'SEG', N'Sistemas', '/seguridad/sistemas', N'Adm. Tablas Básicas'),
              ('S006', 'SEG', N'Perfiles', '/seguridad/perfiles-tabla', N'Adm. Tablas Básicas'),
              ('S007', 'SEG', N'Opciones', '/seguridad/opciones', N'Adm. Tablas Básicas'),
              ('S008', 'SEG', N'Cambiar contraseña', '/seguridad/cambiar-clave', N'Procesos'),
              ('H001', 'HOS', N'Hospitales', '/hospital/hospitales', N'Adm. Tablas Básicas'),
              ('H002', 'HOS', N'Especialidades', '/hospital/especialidades', N'Adm. Tablas Básicas'),
              ('H003', 'HOS', N'Reportes hospitalarios', '/hospital/reportes', N'Reportes')) AS v(c, s, d, u, g)
            WHERE NOT EXISTS (SELECT 1 FROM XEOPC_OPCIO t WHERE t.XEOPC_CODIGO = v.c)
            """;
        // Opciones que ya existían: se ubican en su grupo; «Reportes de personal» pasa al subsistema PERSONAL.
        yield return "UPDATE XEOPC_OPCIO SET XEOPC_GRUPO = N'Adm. Tablas Básicas' WHERE XEOPC_CODIGO IN ('P001','P002','P003','S001') AND XEOPC_GRUPO IS NULL";
        yield return "UPDATE XEOPC_OPCIO SET XEOPC_GRUPO = N'Procesos' WHERE XEOPC_CODIGO IN ('S002','S004') AND XEOPC_GRUPO IS NULL";
        yield return "UPDATE XEOPC_OPCIO SET XEOPC_GRUPO = N'Reportes' WHERE XEOPC_CODIGO = 'S003' AND XEOPC_GRUPO IS NULL";
        yield return "UPDATE XEOPC_OPCIO SET XEOPC_GRUPO = N'Reportes', XESIS_CODIGO = 'PER' WHERE XEOPC_CODIGO = 'R001' AND XESIS_CODIGO = 'REP'";
        // Acciones CRUD de cada tabla básica (sin URL: no aparecen en el menú).
        yield return """
            INSERT INTO XEOPC_OPCIO (XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI, XEOPC_URL, XEOPC_PADRE, XEOPC_GRUPO, XEOPC_ACCION)
            SELECT v.c, v.s, v.d, NULL, v.p, N'Adm. Tablas Básicas', v.a FROM (VALUES
              ('P01C', 'PER', N'Departamentos: crear', 'P001', 'C'),
              ('P01R', 'PER', N'Departamentos: leer', 'P001', 'R'),
              ('P01U', 'PER', N'Departamentos: actualizar', 'P001', 'U'),
              ('P01D', 'PER', N'Departamentos: eliminar', 'P001', 'D'),
              ('P02C', 'PER', N'Cargos: crear', 'P002', 'C'),
              ('P02R', 'PER', N'Cargos: leer', 'P002', 'R'),
              ('P02U', 'PER', N'Cargos: actualizar', 'P002', 'U'),
              ('P02D', 'PER', N'Cargos: eliminar', 'P002', 'D'),
              ('P03C', 'PER', N'Empleados: crear', 'P003', 'C'),
              ('P03R', 'PER', N'Empleados: leer', 'P003', 'R'),
              ('P03U', 'PER', N'Empleados: actualizar', 'P003', 'U'),
              ('P03D', 'PER', N'Empleados: eliminar', 'P003', 'D'),
              ('P06C', 'PER', N'Tipo de personal: crear', 'P006', 'C'),
              ('P06R', 'PER', N'Tipo de personal: leer', 'P006', 'R'),
              ('P06U', 'PER', N'Tipo de personal: actualizar', 'P006', 'U'),
              ('P06D', 'PER', N'Tipo de personal: eliminar', 'P006', 'D'),
              ('F01C', 'FIN', N'Bancos: crear', 'F001', 'C'),
              ('F01R', 'FIN', N'Bancos: leer', 'F001', 'R'),
              ('F01U', 'FIN', N'Bancos: actualizar', 'F001', 'U'),
              ('F01D', 'FIN', N'Bancos: eliminar', 'F001', 'D'),
              ('F02C', 'FIN', N'Tipos de cuenta: crear', 'F002', 'C'),
              ('F02R', 'FIN', N'Tipos de cuenta: leer', 'F002', 'R'),
              ('F02U', 'FIN', N'Tipos de cuenta: actualizar', 'F002', 'U'),
              ('F02D', 'FIN', N'Tipos de cuenta: eliminar', 'F002', 'D'),
              ('F03C', 'FIN', N'Productos: crear', 'F003', 'C'),
              ('F03R', 'FIN', N'Productos: leer', 'F003', 'R'),
              ('F03U', 'FIN', N'Productos: actualizar', 'F003', 'U'),
              ('F03D', 'FIN', N'Productos: eliminar', 'F003', 'D'),
              ('S01C', 'SEG', N'Usuarios: crear', 'S001', 'C'),
              ('S01R', 'SEG', N'Usuarios: leer', 'S001', 'R'),
              ('S01U', 'SEG', N'Usuarios: actualizar', 'S001', 'U'),
              ('S01D', 'SEG', N'Usuarios: eliminar', 'S001', 'D'),
              ('S05C', 'SEG', N'Sistemas: crear', 'S005', 'C'),
              ('S05R', 'SEG', N'Sistemas: leer', 'S005', 'R'),
              ('S05U', 'SEG', N'Sistemas: actualizar', 'S005', 'U'),
              ('S05D', 'SEG', N'Sistemas: eliminar', 'S005', 'D'),
              ('S06C', 'SEG', N'Perfiles: crear', 'S006', 'C'),
              ('S06R', 'SEG', N'Perfiles: leer', 'S006', 'R'),
              ('S06U', 'SEG', N'Perfiles: actualizar', 'S006', 'U'),
              ('S06D', 'SEG', N'Perfiles: eliminar', 'S006', 'D'),
              ('S07C', 'SEG', N'Opciones: crear', 'S007', 'C'),
              ('S07R', 'SEG', N'Opciones: leer', 'S007', 'R'),
              ('S07U', 'SEG', N'Opciones: actualizar', 'S007', 'U'),
              ('S07D', 'SEG', N'Opciones: eliminar', 'S007', 'D'),
              ('H01C', 'HOS', N'Hospitales: crear', 'H001', 'C'),
              ('H01R', 'HOS', N'Hospitales: leer', 'H001', 'R'),
              ('H01U', 'HOS', N'Hospitales: actualizar', 'H001', 'U'),
              ('H01D', 'HOS', N'Hospitales: eliminar', 'H001', 'D'),
              ('H02C', 'HOS', N'Especialidades: crear', 'H002', 'C'),
              ('H02R', 'HOS', N'Especialidades: leer', 'H002', 'R'),
              ('H02U', 'HOS', N'Especialidades: actualizar', 'H002', 'U'),
              ('H02D', 'HOS', N'Especialidades: eliminar', 'H002', 'D')
            ) AS v(c, s, d, p, a)
            WHERE NOT EXISTS (SELECT 1 FROM XEOPC_OPCIO t WHERE t.XEOPC_CODIGO = v.c)
            """;
        // El Administrador recibe todas las pantallas nuevas.
        yield return """
            INSERT INTO XEOXP_OPCPE (XEPER_CODIGO, XEOPC_CODIGO, XEOXP_FECASI)
            SELECT 'ADM', o.XEOPC_CODIGO, GETDATE() FROM XEOPC_OPCIO o
            WHERE o.XEOPC_CODIGO IN ('P004','P005','P006','F001','F002','F003','F004','S005','S006','S007','S008','H001','H002','H003')
              AND NOT EXISTS (SELECT 1 FROM XEOXP_OPCPE t WHERE t.XEPER_CODIGO = 'ADM' AND t.XEOPC_CODIGO = o.XEOPC_CODIGO)
            """;
        // Cambiar contraseña: todos los perfiles la reciben una vez (luego se puede retirar en el panel).
        yield return """
            INSERT INTO XEOXP_OPCPE (XEPER_CODIGO, XEOPC_CODIGO, XEOXP_FECASI)
            SELECT p.XEPER_CODIGO, 'S008', GETDATE() FROM XEPER_PERFI p
            WHERE NOT EXISTS (SELECT 1 FROM XEOXP_OPCPE t WHERE t.XEPER_CODIGO = p.XEPER_CODIGO AND t.XEOPC_CODIGO = 'S008')
            """;
        // Perfiles que ya tenían una pantalla con CRUD pero aún no sus acciones: reciben las cuatro,
        // así nadie pierde acceso al actualizar. Solo ocurre la primera vez (después ya hay filas).
        yield return """
            INSERT INTO XEOXP_OPCPE (XEPER_CODIGO, XEOPC_CODIGO, XEOXP_FECASI)
            SELECT op.XEPER_CODIGO, h.XEOPC_CODIGO, GETDATE()
              FROM XEOXP_OPCPE op
              JOIN XEOPC_OPCIO h ON h.XEOPC_PADRE = op.XEOPC_CODIGO
             WHERE op.XEOXP_FECRET IS NULL
               AND NOT EXISTS (SELECT 1 FROM XEOXP_OPCPE x JOIN XEOPC_OPCIO hh ON hh.XEOPC_CODIGO = x.XEOPC_CODIGO
                                WHERE x.XEPER_CODIGO = op.XEPER_CODIGO AND hh.XEOPC_PADRE = op.XEOPC_CODIGO)
            """;
    }
}
