using FarmaRedApp.Datos;
using FarmaRedApp.Formularios;
using static FarmaRedApp.Formularios.Escala;

namespace FarmaRedApp.Paneles;

/// <summary>Anulación de venta (Ventas.usp_AnularVenta). RN-06: no se borra, se anula con motivo.</summary>
public class AnulacionPanel : PanelBase
{
    private readonly DataGridView gridVentas = Ui.Grilla();
    private readonly DataGridView gridDetalle = Ui.Grilla();
    private readonly Label avisoVentas = Ui.Aviso();
    private readonly Label avisoDetalle = Ui.Aviso();
    private readonly TextBox txtMotivo = new() { Width = S(360), Height = S(84), Multiline = true, MaxLength = 200 };
    private readonly Label lblVenta = new() { AutoSize = true, Font = new Font("Segoe UI Semibold", 10.5f) };
    private readonly Button btnAnular = Ui.Boton("Anular venta", principal: true, icono: Ui.Icono.Anulacion);

    public AnulacionPanel()
    {
        var form = Ui.Formulario(
            ("Venta:", lblVenta),
            ("Motivo:", txtMotivo),
            ("", btnAnular));

        var izquierda = Ui.Filas(Ui.Grupo("Anular venta", form),
                                 Ui.Grupo("Detalle de la venta", Ui.GrillaConAviso(gridDetalle, avisoDetalle)), 55);
        var derecha = Ui.Grupo("Ventas", Ui.GrillaConAviso(gridVentas, avisoVentas));
        Controls.Add(Ui.Columnas(izquierda, derecha, 440));

        gridVentas.SelectionChanged += (_, _) => MostrarDetalle();
        btnAnular.Click += (_, _) => Anular();
    }

    public override void Cargar()
    {
        LlenarGrilla(gridVentas, avisoVentas, Consultas.VentasParaAnular);
        MostrarDetalle();
    }

    private void MostrarDetalle()
    {
        var id = IdFilaSeleccionada(gridVentas);
        lblVenta.Text = id is null ? "(ninguna)" : $"N° {id}";
        if (id is null) { gridDetalle.DataSource = null; return; }
        LlenarGrilla(gridDetalle, avisoDetalle, Consultas.DetalleDeVenta, Db.P("@IdVenta", id));
    }

    private void Anular()
    {
        var id = IdFilaSeleccionada(gridVentas);
        if (id is null) { Ui.Notificar(FindForm(), "Seleccione una venta."); return; }
        if (!Ui.Confirmar(FindForm(), $"¿Anular la venta N° {id}?",
                "El stock vuelve al lote y a la sede de origen, y la anulación queda en la auditoría. No se puede deshacer.",
                "Anular venta")) return;

        // El motivo se envía tal cual (aunque esté vacío) para que la regla la valide la base de datos.
        if (Intentar(() => Db.Procedimiento("Ventas.usp_AnularVenta",
                Db.P("@IdVenta", id), Db.P("@Motivo", txtMotivo.Text.Trim()))))
        {
            Ui.Exito(FindForm(), $"Venta N° {id} anulada. El stock se devolvió a la sede.");
            txtMotivo.Clear();
            Cargar();
        }
    }
}
