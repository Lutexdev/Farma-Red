using FarmaRedApp.Datos;
using FarmaRedApp.Formularios;
using static FarmaRedApp.Formularios.Escala;
using Microsoft.Data.SqlClient;

namespace FarmaRedApp.Paneles;

/// <summary>Consultas analíticas de la sección 9 del script (CTE y funciones de ventana).</summary>
public class ReportesPanel : PanelBase
{
    private sealed record Reporte(string Nombre, string Descripcion, string Sql, string? Parametro, string? Valor);

    private static readonly Reporte[] Reportes =
    {
        new("9.1 Top 5 productos por sede y mes",
            "CTE + RANK() OVER (PARTITION BY sede, mes). Solo ventas emitidas.", Consultas.Rep_TopProductos, null, null),
        new("9.2 Venta acumulada y variación mensual",
            "SUM() OVER (ROWS UNBOUNDED PRECEDING) y LAG() sobre la vista Ventas.vw_VentaTotal.", Consultas.Rep_Acumulado, null, null),
        new("9.3 Lotes por vencer",
            "CTE + ROW_NUMBER(): lotes con stock que vencen en los próximos N días.", Consultas.Rep_PorVencer, "Días:", "90"),
        new("9.4 Kardex de un lote (desde la auditoría)",
            "ROW_NUMBER() y SUM() OVER sobre Auditoria.LogStock. Requiere permiso sobre Auditoria.", Consultas.Rep_Kardex, "N° de lote:", "PAR-2402"),
        new("Vista Ventas.vw_VentaTotal",
            "Total de cada venta calculado al vuelo (no se almacena, 3FN).", Consultas.Rep_VistaTotales, null, null),
    };

    private readonly ComboBox cboReporte = Ui.Combo(380);
    private readonly Label lblParametro = Ui.Etiqueta("");
    private readonly TextBox txtParametro = new() { Width = S(130) };
    private readonly Button btnEjecutar = Ui.Boton("Ejecutar", principal: true, icono: Ui.Icono.Ejecutar);
    private readonly Label lblDescripcion = new() { Dock = DockStyle.Top, Height = S(34), ForeColor = Ui.TextoSuave, Padding = new Padding(0, 0, 0, S(10)) };
    private readonly DataGridView grid = Ui.Grilla();
    private readonly Label aviso = Ui.Aviso();

    public ReportesPanel()
    {
        var barra = Ui.Barra(Ui.Etiqueta("Reporte:"), cboReporte, lblParametro, txtParametro, btnEjecutar);

        var cuerpo = new Panel { Dock = DockStyle.Fill };
        cuerpo.Controls.Add(Ui.GrillaConAviso(grid, aviso));
        cuerpo.Controls.Add(barra);
        Controls.Add(Ui.Grupo("Consultas analíticas", cuerpo));

        cboReporte.Items.AddRange(Reportes.Select(r => r.Nombre).ToArray());
        cboReporte.SelectedIndexChanged += (_, _) => Seleccionar();
        btnEjecutar.Click += (_, _) => Ejecutar();
        cboReporte.SelectedIndex = 0;
    }

    public override void Cargar() => Ejecutar();

    private void Seleccionar()
    {
        var r = Reportes[cboReporte.SelectedIndex];
        lblDescripcion.Text = r.Descripcion;
        lblParametro.Visible = txtParametro.Visible = r.Parametro != null;
        lblParametro.Text = r.Parametro ?? "";
        txtParametro.Text = r.Valor ?? "";
    }

    private void Ejecutar()
    {
        if (cboReporte.SelectedIndex < 0) return;
        var r = Reportes[cboReporte.SelectedIndex];
        var ps = new List<SqlParameter>();
        if (r.Sql == Consultas.Rep_PorVencer)
            ps.Add(Db.P("@Dias", int.TryParse(txtParametro.Text, out var d) ? d : 90));
        else if (r.Sql == Consultas.Rep_Kardex)
            ps.Add(Db.P("@NumeroLote", txtParametro.Text.Trim()));
        Cursor = Cursors.WaitCursor;
        LlenarGrilla(grid, aviso, r.Sql, ps.ToArray());
        Cursor = Cursors.Default;
    }
}
