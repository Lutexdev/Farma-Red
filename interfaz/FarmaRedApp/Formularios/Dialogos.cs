using System.ComponentModel;
using System.Drawing.Drawing2D;
using static FarmaRedApp.Formularios.Escala;

namespace FarmaRedApp.Formularios;

public enum TipoDialogo { Info, Exito, Advertencia, Error, Bloqueo, Pregunta }

internal static class EstiloDialogo
{
    public static (string Glifo, Color Color) De(TipoDialogo t) => t switch
    {
        TipoDialogo.Exito => (Ui.Icono.Check, Ui.Verde),
        TipoDialogo.Advertencia => (Ui.Icono.Advertencia, Ui.Ambar),
        TipoDialogo.Error => (Ui.Icono.Error, Ui.Peligro),
        TipoDialogo.Bloqueo => (Ui.Icono.Candado, Ui.Peligro),
        TipoDialogo.Pregunta => (Ui.Icono.Pregunta, Ui.Granate),
        _ => (Ui.Icono.Info, Color.FromArgb(0x3D, 0x4B, 0x5C)),
    };
}

/// <summary>Diálogo propio (reemplaza al MessageBox): icono, título, mensaje y botones granate.</summary>
[DesignerCategory("Code")]
public class Dialogo : Form
{
    private readonly Color acento;
    private readonly string glifo;
    private readonly Rectangle circulo;

    private Dialogo(string titulo, string mensaje, TipoDialogo tipo, string aceptar, string? cancelar)
    {
        (glifo, acento) = EstiloDialogo.De(tipo);
        Text = titulo;
        Font = Ui.Fuente;
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        KeyPreview = true;
        DoubleBuffered = true;

        int ancho = S(480), margen = S(28), x = margen + S(44) + S(18), anchoTexto = ancho - x - margen;
        circulo = new Rectangle(margen, S(30), S(44), S(44));

        var lblTitulo = new Label
        {
            Text = titulo, AutoSize = true, MaximumSize = new Size(anchoTexto, 0), ForeColor = Ui.Texto,
            Font = new Font("Segoe UI Semibold", 12.5f), Location = new Point(x, S(28)), UseMnemonic = false,
        };
        var lblMensaje = new Label
        {
            Text = mensaje, AutoSize = true, MaximumSize = new Size(anchoTexto, 0), ForeColor = Ui.TextoMedio,
            Font = new Font("Segoe UI", 10f), UseMnemonic = false,
        };
        Controls.Add(lblTitulo);
        Controls.Add(lblMensaje);
        lblTitulo.Size = lblTitulo.GetPreferredSize(new Size(anchoTexto, 0));
        lblMensaje.Size = lblMensaje.GetPreferredSize(new Size(anchoTexto, 0));
        lblMensaje.Location = new Point(x, lblTitulo.Bottom + S(8));

        var btnAceptar = (BotonModerno)Ui.Boton(aceptar, principal: true);
        btnAceptar.DialogResult = DialogResult.OK;
        btnAceptar.Margin = Padding.Empty;
        AcceptButton = btnAceptar;
        CancelButton = btnAceptar;
        var botones = new List<Button> { btnAceptar };
        if (cancelar != null)
        {
            var btnCancelar = Ui.Boton(cancelar);
            btnCancelar.DialogResult = DialogResult.Cancel;
            btnCancelar.Margin = Padding.Empty;
            CancelButton = btnCancelar;
            botones.Add(btnCancelar);
        }

        var yBotones = Math.Max(lblMensaje.Bottom, circulo.Bottom) + S(28);
        var derecha = ancho - margen;
        foreach (var b in botones)
        {
            b.Size = b.GetPreferredSize(Size.Empty);
            b.MinimumSize = new Size(S(104), 0);
            b.Width = Math.Max(b.Width, S(104));
            b.Location = new Point(derecha - b.Width, yBotones);
            derecha = b.Left - S(10);
            Controls.Add(b);
        }
        ClientSize = new Size(ancho, yBotones + btnAceptar.Height + S(24));
        ActiveControl = btnAceptar;
    }

    public static DialogResult Mostrar(IWin32Window? dueño, string titulo, string mensaje, TipoDialogo tipo,
                                       string aceptar = "Aceptar", string? cancelar = null)
    {
        using var d = new Dialogo(titulo, mensaje, tipo, aceptar, cancelar)
        {
            StartPosition = dueño is Form { Visible: true } ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen,
        };
        return dueño is Form { Visible: true } f ? d.ShowDialog(f) : d.ShowDialog();
    }

    protected override CreateParams CreateParams
    {
        get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; } // CS_DROPSHADOW
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Ui.RedondearVentana(Handle); }

    // Se puede arrastrar desde cualquier zona vacía.
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x84 && m.Result == 1) m.Result = 2; // WM_NCHITTEST: HTCLIENT -> HTCAPTION
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var b = new SolidBrush(acento)) g.FillRectangle(b, 0, 0, Width, S(4));
        using (var b = new SolidBrush(Color.FromArgb(28, acento))) g.FillEllipse(b, circulo);
        using (var fi = Ui.Iconos(16f))
            TextRenderer.DrawText(g, glifo, fi, circulo, acento,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        using var pen = new Pen(Color.FromArgb(0xD9, 0xD3, 0xD1));
        g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}

/// <summary>Notificación en la esquina inferior derecha de la ventana; se cierra sola en ~3 s.</summary>
[DesignerCategory("Code")]
public class Toast : Form
{
    private static Toast? actual;
    private readonly System.Windows.Forms.Timer reloj = new() { Interval = 3200 };
    private readonly string glifo, mensaje;
    private readonly Color fondo;

    private Toast(string mensaje, TipoDialogo tipo)
    {
        this.mensaje = mensaje;
        glifo = EstiloDialogo.De(tipo).Glifo;
        fondo = tipo == TipoDialogo.Exito ? Ui.Verde : Color.FromArgb(0x3D, 0x4B, 0x5C);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = fondo;
        Font = new Font("Segoe UI Semibold", 10f);
        DoubleBuffered = true;
        Cursor = Cursors.Hand;

        var tam = TextRenderer.MeasureText(mensaje, Font, new Size(S(340), 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        ClientSize = new Size(Math.Max(S(240), tam.Width + S(76)), Math.Max(S(56), tam.Height + S(30)));

        reloj.Tick += async (_, _) =>
        {
            reloj.Stop();
            for (var o = 1.0; o > 0 && !IsDisposed; o -= 0.1) { Opacity = o; await Task.Delay(25); }
            if (!IsDisposed) Close();
        };
        Click += (_, _) => Close();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80 | 0x08000000; // WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
            cp.ClassStyle |= 0x20000;         // CS_DROPSHADOW
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Ui.RedondearVentana(Handle); }

    public static void Mostrar(Form? dueño, string mensaje, TipoDialogo tipo)
    {
        if (dueño is null || !dueño.Visible)
        {
            Dialogo.Mostrar(dueño, "FarmaRed", mensaje, tipo);
            return;
        }
        if (actual is { IsDisposed: false }) actual.Close();
        var t = new Toast(mensaje, tipo);
        var esquina = dueño.PointToScreen(new Point(dueño.ClientSize.Width - t.Width - S(24),
                                                    dueño.ClientSize.Height - t.Height - S(24)));
        t.Location = esquina;
        t.FormClosed += (_, _) => { t.reloj.Dispose(); if (actual == t) actual = null; };
        actual = t;
        t.Show(dueño);
        t.reloj.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var c = new Rectangle(S(16), (Height - S(28)) / 2, S(28), S(28));
        using (var b = new SolidBrush(Color.FromArgb(50, 255, 255, 255))) g.FillEllipse(b, c);
        using (var fi = Ui.Iconos(11f))
            TextRenderer.DrawText(g, glifo, fi, c, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, mensaje, Font, new Rectangle(S(56), 0, Width - S(72), Height), Color.White,
            TextFormatFlags.WordBreak | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.Left);
    }
}
