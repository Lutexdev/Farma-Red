using FarmaRedApp.Datos;
using FarmaRedApp.Formularios;
using static FarmaRedApp.Formularios.Escala;

namespace FarmaRedApp.Paneles;

/// <summary>Lectura de los logs del esquema Auditoria (RN-10, RN-12). Solo lectura.</summary>
public class AuditoriaPanel : PanelBase
{
    private readonly ComboBox cboLog = Ui.Combo(340);
    private readonly Button btnActualizar = Ui.Boton("Actualizar", icono: Ui.Icono.Actualizar);
    private readonly DataGridView grid = Ui.Grilla();
    private readonly Label aviso = Ui.Aviso();

    public AuditoriaPanel()
    {
        var barra = Ui.Barra(Ui.Etiqueta("Log:"), cboLog, btnActualizar);
        var cuerpo = new Panel { Dock = DockStyle.Fill };
        cuerpo.Controls.Add(Ui.GrillaConAviso(grid, aviso));
        cuerpo.Controls.Add(barra);
        Controls.Add(Ui.Grupo("Registros de auditoría", cuerpo));

        cboLog.Items.AddRange(Consultas.Logs.Select(l => l.Nombre).ToArray());
        cboLog.SelectedIndex = 0;
        cboLog.SelectedIndexChanged += (_, _) => Cargar();
        btnActualizar.Click += (_, _) => Cargar();
    }

    public override void Cargar() => LlenarGrilla(grid, aviso, Consultas.Logs[cboLog.SelectedIndex].Sql);
}
