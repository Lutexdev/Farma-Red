using FarmaRedApp.Datos;
using FarmaRedApp.Formularios;
using static FarmaRedApp.Formularios.Escala;

namespace FarmaRedApp.Paneles;

/// <summary>Operación 2: ingreso de lote por compra (Inventario.usp_IngresarLote). RN-07, RN-08.</summary>
public class LotesPanel : PanelBase
{
    private readonly ComboBox cboProducto = Ui.Combo(330);
    private readonly TextBox txtLote = new() { Width = S(180), MaxLength = 30, CharacterCasing = CharacterCasing.Upper };
    private readonly DateTimePicker dtpVence = new() { Format = DateTimePickerFormat.Short, Width = S(150) };
    private readonly NumericUpDown numCosto = new() { DecimalPlaces = 2, Minimum = 0, Maximum = 99999, Value = 1, Width = S(120), Increment = 0.5m };
    private readonly ComboBox cboSede = Ui.Combo(330);
    private readonly NumericUpDown numCantidad = new() { Minimum = 0, Maximum = 1000000, Value = 10, Width = S(120) };
    private readonly Button btnIngresar = Ui.Boton("Ingresar lote", principal: true, icono: Ui.Icono.Guardar);
    private readonly Label avisoForm = Ui.Aviso();

    private readonly ComboBox cboFiltroSede = Ui.Combo(260);
    private readonly DataGridView gridStock = Ui.Grilla();
    private readonly Label avisoStock = Ui.Aviso();

    public LotesPanel()
    {
        var form = Ui.Formulario(
            ("Producto:", cboProducto),
            ("N° de lote:", txtLote),
            ("Vence:", dtpVence),
            ("Costo unitario S/:", numCosto),
            ("Sede:", cboSede),
            ("Cantidad:", numCantidad),
            ("", btnIngresar));
        var izquierda = new Panel { Dock = DockStyle.Fill };
        izquierda.Controls.Add(Ui.Grupo("Nuevo lote", form));
        izquierda.Controls.Add(avisoForm);

        var filtro = Ui.Barra(Ui.Etiqueta("Sede:"), cboFiltroSede);
        var panelStock = new Panel { Dock = DockStyle.Fill };
        panelStock.Controls.Add(Ui.GrillaConAviso(gridStock, avisoStock));
        panelStock.Controls.Add(filtro);

        Controls.Add(Ui.Columnas(izquierda, Ui.Grupo("Stock por sede", panelStock), 470));

        btnIngresar.Click += (_, _) => Ingresar();
        cboFiltroSede.SelectionChangeCommitted += (_, _) => CargarStock();
    }

    public override void Cargar()
    {
        Ui.MostrarAviso(avisoForm, null);
        dtpVence.Value = DateTime.Today.AddMonths(12);
        LlenarCombo(cboProducto, avisoForm, Consultas.Productos, "Texto", "IdProducto");
        LlenarCombo(cboSede, avisoForm, Consultas.Sedes, "Texto", "IdSede");
        LlenarCombo(cboFiltroSede, avisoForm, Consultas.Sedes, "Texto", "IdSede", "(todas las sedes)");
        CargarStock();
    }

    private void CargarStock() =>
        LlenarGrilla(gridStock, avisoStock, Consultas.StockGeneral, Db.P("@IdSede", Ui.Valor(cboFiltroSede) ?? 0));

    private void Ingresar()
    {
        Intentar(() =>
        {
            var r = Db.Procedimiento("Inventario.usp_IngresarLote",
                Db.P("@IdProducto", Ui.Valor(cboProducto)),
                Db.P("@NumeroLote", txtLote.Text.Trim()),
                Db.P("@FechaVencimiento", dtpVence.Value.Date),
                Db.P("@CostoUnitario", numCosto.Value),
                Db.P("@IdSede", Ui.Valor(cboSede)),
                Db.P("@Cantidad", (int)numCantidad.Value));
            var id = r.Rows.Count > 0 ? r.Rows[0]["IdLoteCreado"] : "?";
            Ui.Exito(FindForm(), $"Lote {txtLote.Text.Trim()} ingresado (Id {id}).");
            txtLote.Clear();
            CargarStock();
        });
    }
}
