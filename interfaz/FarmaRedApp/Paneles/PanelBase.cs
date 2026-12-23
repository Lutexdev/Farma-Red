using System.ComponentModel;
using System.Data;
using FarmaRedApp.Datos;
using FarmaRedApp.Formularios;
using Microsoft.Data.SqlClient;

namespace FarmaRedApp.Paneles;

/// <summary>Base de cada sección. Cargar() se llama cada vez que se abre la sección.</summary>
[DesignerCategory("Code")]
public class PanelBase : UserControl
{
    public PanelBase()
    {
        Dock = DockStyle.Fill;
        Padding = Padding.Empty;
        Font = Ui.Fuente;
        BackColor = Ui.Fondo;
    }

    public virtual void Cargar() { }

    /// <summary>Llena una grilla; si SQL Server niega el permiso, lo explica en la etiqueta de aviso.</summary>
    protected bool LlenarGrilla(DataGridView grilla, Label aviso, string sql, params SqlParameter[] parametros)
    {
        try
        {
            grilla.DataSource = Db.Consultar(sql, parametros);
            Ui.MostrarAviso(aviso, null);
            return true;
        }
        catch (Exception ex)
        {
            grilla.DataSource = null;
            Ui.MostrarAviso(aviso, Errores.Corto(ex));
            return false;
        }
    }

    /// <summary>Llena un combo; si falla devuelve false y deja el mensaje en el aviso.</summary>
    protected bool LlenarCombo(ComboBox combo, Label aviso, string sql, string texto, string valor,
                               string? opcionVacia = null, params SqlParameter[] parametros)
    {
        try
        {
            Ui.CargarCombo(combo, Db.Consultar(sql, parametros), texto, valor, opcionVacia);
            return true;
        }
        catch (Exception ex)
        {
            combo.DataSource = null;
            Ui.MostrarAviso(aviso, Errores.Corto(ex));
            return false;
        }
    }

    /// <summary>Ejecuta una acción mostrando el cursor de espera y los errores de SQL Server.</summary>
    protected bool Intentar(Action accion)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            accion();
            return true;
        }
        catch (Exception ex)
        {
            Ui.Error(FindForm(), ex);
            return false;
        }
        finally { Cursor = Cursors.Default; }
    }

    protected static int? IdFilaSeleccionada(DataGridView grilla, int columna = 0)
    {
        if (grilla.CurrentRow?.DataBoundItem is DataRowView fila && fila[columna] != DBNull.Value)
            return Convert.ToInt32(fila[columna]);
        return null;
    }
}
