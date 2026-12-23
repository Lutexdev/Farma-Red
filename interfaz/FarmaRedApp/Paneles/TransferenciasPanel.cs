using FarmaRedApp.Datos;
using FarmaRedApp.Formularios;
using static FarmaRedApp.Formularios.Escala;

namespace FarmaRedApp.Paneles;

/// <summary>Operación 3: transferencia entre sedes (Inventario.usp_TransferirStock). RN-01, RN-02, RN-09.</summary>
public class TransferenciasPanel : PanelBase
{
    private readonly ComboBox cboOrigen = Ui.Combo(330);
    private readonly ComboBox cboDestino = Ui.Combo(330);
    private readonly ComboBox cboLote = Ui.Combo(330);
    private readonly NumericUpDown numCantidad = new() { Minimum = 0, Maximum = 1000000, Value = 5, Width = S(120) };
    private readonly Button btnTransferir = Ui.Boton("Transferir", principal: true, icono: Ui.Icono.Transferencias);
    private readonly Label avisoForm = Ui.Aviso();
    private readonly DataGridView gridHistorial = Ui.Grilla();
    private readonly Label avisoHistorial = Ui.Aviso();

    public TransferenciasPanel()
    {
        cboLote.DropDownWidth = S(560);
        var form = Ui.Formulario(
            ("Sede origen:", cboOrigen),
            ("Lote:", cboLote),
            ("Sede destino:", cboDestino),
            ("Cantidad:", numCantidad),
            ("", btnTransferir));
        var izquierda = new Panel { Dock = DockStyle.Fill };
        izquierda.Controls.Add(Ui.Grupo("Nueva transferencia", form));
        izquierda.Controls.Add(avisoForm);

        Controls.Add(Ui.Columnas(izquierda,
            Ui.Grupo("Historial de transferencias", Ui.GrillaConAviso(gridHistorial, avisoHistorial)), 470));

        cboOrigen.SelectionChangeCommitted += (_, _) => CargarLotes();
        btnTransferir.Click += (_, _) => Transferir();
    }

    public override void Cargar()
    {
        Ui.MostrarAviso(avisoForm, null);
        LlenarCombo(cboOrigen, avisoForm, Consultas.Sedes, "Texto", "IdSede");
        LlenarCombo(cboDestino, avisoForm, Consultas.Sedes, "Texto", "IdSede");
        if (cboDestino.Items.Count > 1) cboDestino.SelectedIndex = 1;
        CargarLotes();
        LlenarGrilla(gridHistorial, avisoHistorial, Consultas.Transferencias);
    }

    private void CargarLotes() =>
        LlenarCombo(cboLote, avisoForm, Consultas.LotesConStockEnSede, "Texto", "IdLote", null,
                    Db.P("@IdSede", Ui.Valor(cboOrigen) ?? 0));

    private void Transferir()
    {
        Intentar(() =>
        {
            var r = Db.Procedimiento("Inventario.usp_TransferirStock",
                Db.P("@IdSedeOrigen", Ui.Valor(cboOrigen)),
                Db.P("@IdSedeDestino", Ui.Valor(cboDestino)),
                Db.P("@IdLote", Ui.Valor(cboLote)),
                Db.P("@Cantidad", (int)numCantidad.Value));
            var id = r.Rows.Count > 0 ? r.Rows[0]["IdTransferenciaCreada"] : "?";
            Ui.Exito(FindForm(), $"Transferencia N° {id} registrada.");
            CargarLotes();
            LlenarGrilla(gridHistorial, avisoHistorial, Consultas.Transferencias);
        });
    }
}
