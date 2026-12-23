using System.Data;
using FarmaRedApp.Datos;
using FarmaRedApp.Formularios;
using static FarmaRedApp.Formularios.Escala;

namespace FarmaRedApp.Paneles;

/// <summary>
/// Ejecuta, con el usuario actual, acciones que el modelo de seguridad debe permitir o bloquear.
/// Cada prueba corre en una transacción que siempre se deshace: no cambia datos.
/// </summary>
public class SeguridadPanel : PanelBase
{
    private readonly DataGridView grid = Ui.Grilla();
    private readonly Button btnProbar = Ui.Boton("Ejecutar pruebas con mi usuario", principal: true, icono: Ui.Icono.Seguridad);

    public SeguridadPanel()
    {
        var barra = Ui.Barra(btnProbar);
        var cuerpo = new Panel { Dock = DockStyle.Fill };
        cuerpo.Controls.Add(grid);
        cuerpo.Controls.Add(barra);
        Controls.Add(Ui.Grupo("Matriz de permisos", cuerpo));

        // La columna Resultado se pinta como "chip" (verde PERMITIDO, rojo DENEGADO, ámbar BLOQUEADO) desde Ui.Grilla.
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.DataBindingComplete += (_, _) =>
        {
            if (grid.Columns["Mensaje de SQL Server"] is { } c) c.FillWeight = 190;
            if (grid.Columns["Resultado"] is { } r) r.FillWeight = 80;
        };
        btnProbar.Click += (_, _) => Probar();
    }

    public override void Cargar()
    {
        if (grid.DataSource == null) Probar();
    }

    private void Probar()
    {
        Cursor = Cursors.WaitCursor;
        var dt = new DataTable();
        dt.Columns.Add("Acción");
        dt.Columns.Add("Regla / permiso");
        dt.Columns.Add("Resultado");
        dt.Columns.Add("Mensaje de SQL Server");
        foreach (var (prueba, regla, sql) in Consultas.PruebasSeguridad)
        {
            try
            {
                Db.ProbarYDeshacer(sql);
                dt.Rows.Add(prueba, regla, "PERMITIDO", "(se ejecutó y se deshizo con ROLLBACK)");
            }
            catch (Exception ex)
            {
                var tipo = Errores.Clasificar(ex);
                var res = tipo == TipoError.PermisoDenegado ? "DENEGADO (permiso)"
                        : tipo == TipoError.ReglaNegocio ? "BLOQUEADO (regla de negocio)"
                        : "ERROR";
                dt.Rows.Add(prueba, regla, res, Errores.Corto(ex));
            }
        }
        grid.DataSource = dt;
        Cursor = Cursors.Default;
    }
}
