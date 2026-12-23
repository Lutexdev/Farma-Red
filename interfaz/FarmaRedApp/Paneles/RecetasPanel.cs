using FarmaRedApp.Datos;
using FarmaRedApp.Formularios;
using static FarmaRedApp.Formularios.Escala;

namespace FarmaRedApp.Paneles;

/// <summary>Recetas: lista sin diagnóstico, consulta auditada del diagnóstico (RN-11) y registro de recetas.</summary>
public class RecetasPanel : PanelBase
{
    private readonly DataGridView gridRecetas = Ui.Grilla();
    private readonly DataGridView gridDetalle = Ui.Grilla();
    private readonly Label avisoRecetas = Ui.Aviso();
    private readonly Label avisoDetalle = Ui.Aviso();
    private readonly Label avisoForm = Ui.Aviso();
    private readonly Button btnDiagnostico = Ui.Boton("Ver diagnóstico", principal: true, icono: Ui.Icono.Ver);

    private readonly ComboBox cboCliente = Ui.Combo(330);
    private readonly ComboBox cboMedico = Ui.Combo(330);
    private readonly ComboBox cboProducto = Ui.Combo(330);
    private readonly NumericUpDown numCantidad = new() { Minimum = 1, Maximum = 1000, Value = 1, Width = S(110) };
    private readonly DateTimePicker dtpVigencia = new() { Format = DateTimePickerFormat.Short, Width = S(150) };
    private readonly TextBox txtDiagnostico = new() { Width = S(330), Height = S(76), Multiline = true, MaxLength = 300 };
    private readonly Button btnGuardar = Ui.Boton("Registrar receta", icono: Ui.Icono.Guardar);

    public RecetasPanel()
    {
        var form = Ui.Formulario(
            ("Paciente:", cboCliente),
            ("Médico:", cboMedico),
            ("Producto:", cboProducto),
            ("Cantidad:", numCantidad),
            ("Vigente hasta:", dtpVigencia),
            ("Diagnóstico:", txtDiagnostico),
            ("", btnGuardar));
        var panelForm = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
        panelForm.Controls.Add(form);
        panelForm.Controls.Add(avisoForm);

        var botonera = Ui.Barra(btnDiagnostico);

        var arribaDerecha = new Panel { Dock = DockStyle.Fill };
        arribaDerecha.Controls.Add(Ui.GrillaConAviso(gridRecetas, avisoRecetas));
        arribaDerecha.Controls.Add(botonera);

        var derecha = Ui.Filas(Ui.Grupo("Recetas", arribaDerecha),
                               Ui.Grupo("Productos de la receta", Ui.GrillaConAviso(gridDetalle, avisoDetalle)), 65);
        Controls.Add(Ui.Columnas(Ui.Grupo("Nueva receta", panelForm), derecha, 470));

        gridRecetas.SelectionChanged += (_, _) => MostrarDetalle();
        btnDiagnostico.Click += (_, _) => VerDiagnostico();
        btnGuardar.Click += (_, _) => Guardar();
    }

    public override void Cargar()
    {
        Ui.MostrarAviso(avisoForm, null);
        dtpVigencia.Value = DateTime.Today.AddDays(30);
        LlenarCombo(cboCliente, avisoForm, Consultas.Clientes, "Texto", "IdCliente");
        LlenarCombo(cboMedico, avisoForm, Consultas.Medicos, "Texto", "IdMedico");
        LlenarCombo(cboProducto, avisoForm, Consultas.Productos, "Texto", "IdProducto");
        LlenarGrilla(gridRecetas, avisoRecetas, Consultas.Recetas);
        MostrarDetalle();
    }

    private void MostrarDetalle()
    {
        var id = IdFilaSeleccionada(gridRecetas);
        if (id is null) { gridDetalle.DataSource = null; return; }
        LlenarGrilla(gridDetalle, avisoDetalle, Consultas.DetalleDeReceta, Db.P("@IdReceta", id));
    }

    private void VerDiagnostico()
    {
        var id = IdFilaSeleccionada(gridRecetas);
        if (id is null) { Ui.Notificar(FindForm(), "Seleccione una receta."); return; }
        Intentar(() =>
        {
            var r = Db.Procedimiento("Ventas.usp_ConsultarDiagnostico", Db.P("@IdReceta", id));
            var diag = r.Rows.Count > 0 ? r.Rows[0]["Diagnostico"].ToString() : "(sin datos)";
            Ui.Info(FindForm(), $"Diagnóstico de la receta N° {id}",
                $"{diag}\n\nEste acceso quedó registrado en Auditoria.LogAccesoReceta.");
        });
    }

    private void Guardar()
    {
        Intentar(() =>
        {
            var id = Db.Escalar(Consultas.NuevaReceta,
                Db.P("@IdCliente", Ui.Valor(cboCliente)),
                Db.P("@IdMedico", Ui.Valor(cboMedico)),
                Db.P("@FechaVigencia", dtpVigencia.Value.Date),
                Db.P("@Diagnostico", txtDiagnostico.Text.Trim()),
                Db.P("@IdProducto", Ui.Valor(cboProducto)),
                Db.P("@Cantidad", (int)numCantidad.Value));
            Ui.Exito(FindForm(), $"Receta N° {id} registrada como Pendiente.");
            txtDiagnostico.Clear();
            LlenarGrilla(gridRecetas, avisoRecetas, Consultas.Recetas);
        });
    }
}
