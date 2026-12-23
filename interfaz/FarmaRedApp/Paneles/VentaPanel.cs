using System.Data;
using FarmaRedApp.Datos;
using FarmaRedApp.Formularios;
using static FarmaRedApp.Formularios.Escala;

namespace FarmaRedApp.Paneles;

/// <summary>Operación 1: venta con o sin receta (Ventas.usp_RegistrarVenta). RN-01 a RN-05.</summary>
public class VentaPanel : PanelBase
{
    private readonly ComboBox cboProducto = Ui.Combo(360);
    private readonly ComboBox cboCliente = Ui.Combo(360);
    private readonly ComboBox cboReceta = Ui.Combo(360);
    private readonly NumericUpDown numCantidad = new() { Minimum = 1, Maximum = 100000, Value = 1, Width = S(120) };
    private readonly Label lblProducto = new() { AutoSize = true, MaximumSize = new Size(S(380), 0) };
    private readonly Label lblSede = new() { AutoSize = true, Font = new Font("Segoe UI Semibold", 9.75f) };
    private readonly Button btnRegistrar = Ui.Boton("Registrar venta", principal: true, icono: Ui.Icono.Guardar);
    private readonly Label avisoForm = Ui.Aviso();

    private readonly DataGridView gridStock = Ui.Grilla();
    private readonly DataGridView gridVentas = Ui.Grilla();
    private readonly Label avisoStock = Ui.Aviso();
    private readonly Label avisoVentas = Ui.Aviso();

    public VentaPanel()
    {
        var form = Ui.Formulario(
            ("Sede:", lblSede),
            ("Producto:", cboProducto),
            ("", lblProducto),
            ("Cantidad:", numCantidad),
            ("Cliente:", cboCliente),
            ("Receta:", cboReceta),
            ("", btnRegistrar));

        var izquierda = new Panel { Dock = DockStyle.Fill };
        izquierda.Controls.Add(Ui.Grupo("Nueva venta", form));
        izquierda.Controls.Add(avisoForm);

        var derecha = Ui.Filas(
            Ui.Grupo("Stock de mi sede", Ui.GrillaConAviso(gridStock, avisoStock)),
            Ui.Grupo("Últimas ventas", Ui.GrillaConAviso(gridVentas, avisoVentas)));

        Controls.Add(Ui.Columnas(izquierda, derecha, 440));

        cboProducto.SelectedIndexChanged += (_, _) => MostrarProducto();
        btnRegistrar.Click += (_, _) => Registrar();
    }

    public override void Cargar()
    {
        Ui.MostrarAviso(avisoForm, null);
        lblSede.Text = Sesion.IdSede is null ? "(el usuario no es empleado de una sede)" :
                       $"{Sesion.NombreSede} (Id {Sesion.IdSede})";
        btnRegistrar.Enabled = Sesion.IdSede is not null && Sesion.IdEmpleado is not null;

        LlenarCombo(cboProducto, avisoForm, Consultas.Productos, "Texto", "IdProducto");
        LlenarCombo(cboCliente, avisoForm, Consultas.Clientes, "Texto", "IdCliente", "(cliente sin registrar)");
        LlenarCombo(cboReceta, avisoForm, Consultas.RecetasPendientes, "Texto", "IdReceta", "(sin receta)");
        MostrarProducto();
        RefrescarGrillas();
    }

    private void RefrescarGrillas()
    {
        var sede = Db.P("@IdSede", Sesion.IdSede ?? 0);
        LlenarGrilla(gridStock, avisoStock, Consultas.StockDeSede, sede);
        LlenarGrilla(gridVentas, avisoVentas, Consultas.VentasDeSede, Db.P("@IdSede", Sesion.IdSede ?? 0));
    }

    private void MostrarProducto()
    {
        if (cboProducto.SelectedItem is DataRowView f)
        {
            var controlado = Convert.ToBoolean(f["EsControlado"]);
            lblProducto.ForeColor = controlado ? Ui.GranateClaro : Ui.TextoSuave;
            lblProducto.Text = $"Precio: S/ {Convert.ToDecimal(f["PrecioVenta"]):N2}" +
                               (controlado ? "   ·   CONTROLADO: requiere receta y químico farmacéutico" : "   ·   Venta libre");
        }
        else lblProducto.Text = "";
    }

    private void Registrar()
    {
        var idProducto = Ui.Valor(cboProducto);
        if (idProducto is null) { Ui.Notificar(FindForm(), "Seleccione un producto."); return; }

        Intentar(() =>
        {
            var r = Db.Procedimiento("Ventas.usp_RegistrarVenta",
                Db.P("@IdSede", Sesion.IdSede),
                Db.P("@IdEmpleado", Sesion.IdEmpleado),
                Db.P("@IdProducto", idProducto),
                Db.P("@Cantidad", (int)numCantidad.Value),
                Db.P("@IdCliente", Ui.Valor(cboCliente)),
                Db.P("@IdReceta", Ui.Valor(cboReceta)));

            var texto = r.Rows.Count > 0
                ? $"Venta N° {r.Rows[0]["IdVentaCreada"]} registrada. Lote despachado (FEFO): Id {r.Rows[0]["IdLoteVendido"]}."
                : "Venta registrada.";
            Ui.Exito(FindForm(), texto);
            numCantidad.Value = 1;
            LlenarCombo(cboReceta, avisoForm, Consultas.RecetasPendientes, "Texto", "IdReceta", "(sin receta)");
            RefrescarGrillas();
        });
    }
}
