using System.ComponentModel;
using System.Data;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using FarmaRedApp.Datos;
using static FarmaRedApp.Formularios.Escala;

namespace FarmaRedApp.Formularios;

/// <summary>
/// Estilo visual de la aplicación: paleta, fuentes, iconos y ayudantes para construir la
/// interfaz por código. Todas las medidas pasan por S() para verse bien al 100 %, 125 % y 150 %.
/// </summary>
public static class Ui
{
    // ---------- Paleta ----------
    public static readonly Color Granate = Color.FromArgb(0x62, 0x15, 0x15);
    public static readonly Color GranateClaro = Color.FromArgb(0x86, 0x26, 0x26);
    public static readonly Color GranateOscuro = Color.FromArgb(0x3A, 0x0D, 0x0D);
    public static readonly Color Fondo = Color.FromArgb(0xF7, 0xF5, 0xF4);
    public static readonly Color Texto = Color.FromArgb(0x1F, 0x1F, 0x1F);
    public static readonly Color TextoMedio = Color.FromArgb(0x4A, 0x45, 0x44);
    public static readonly Color TextoSuave = Color.FromArgb(0x6B, 0x6B, 0x6B);
    public static readonly Color Borde = Color.FromArgb(0xE7, 0xE1, 0xDF);
    public static readonly Color Verde = Color.FromArgb(0x2E, 0x9E, 0x4F);
    public static readonly Color Peligro = Color.FromArgb(0xC0, 0x39, 0x2B);
    public static readonly Color Ambar = Color.FromArgb(0xB7, 0x79, 0x1F);
    public static readonly Color SeleccionSuave = Color.FromArgb(0xF3, 0xE3, 0xE3);

    // ---------- Fuentes ----------
    public static readonly Font Fuente = new("Segoe UI", 9.75f);
    public static readonly Font FuenteSemibold = new("Segoe UI Semibold", 9.75f);
    public static readonly Font FuenteInput = new("Segoe UI", 10.5f);
    public static readonly Font FuenteTitulo = new("Segoe UI Semibold", 12f);
    public static readonly Font FuenteTarjeta = new("Segoe UI Semibold", 11.25f);

    /// <summary>Fuente de iconos de Windows 11; en Windows 10 se usa la equivalente (MDL2).</summary>
    public static readonly string FamiliaIconos = Instalada("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    public static Font Iconos(float puntos) => new(FamiliaIconos, puntos);

    private static bool Instalada(string familia)
    {
        using var f = new Font(familia, 10f);
        return f.Name == familia;
    }

    /// <summary>Glifos de la fuente de iconos (existen en Segoe Fluent Icons y en Segoe MDL2 Assets).</summary>
    public static class Icono
    {
        public const string Inicio = "\uE80F", Venta = "\uE7BF", Recetas = "\uE8A5", Anulacion = "\uE7A7",
            Lotes = "\uE7B8", Transferencias = "\uE8AB", Reportes = "\uE9D2", Auditoria = "\uE81C",
            Seguridad = "\uEA18", Salir = "\uE7E8", Candado = "\uE72E", Check = "\uE73E", Error = "\uE783",
            Advertencia = "\uE7BA", Info = "\uE946", Pregunta = "\uE9CE", Reloj = "\uE823", Actualizar = "\uE72C",
            Ejecutar = "\uE768", Guardar = "\uE74E", Ver = "\uE7B3",
            Ocultar = "\uED1A", Usuario = "\uE77B", Configuracion = "\uE713";
    }

    // ---------- Colores por rol y por estado ----------

    public static Color ColorRol(string cargoORol) => cargoORol.ToLowerInvariant() switch
    {
        "cajero" or "rol_cajero" => Color.FromArgb(0x1F, 0x6F, 0x8B),
        "químico" or "quimico" or "rol_quimico" => Granate,
        "almacenero" or "rol_almacenero" => Color.FromArgb(0x8A, 0x5A, 0x12),
        "auditor" or "rol_auditor" => Color.FromArgb(0x3D, 0x4B, 0x5C),
        _ => Color.FromArgb(0x5A, 0x5A, 0x5A)
    };

    public static string NombreRol(string rol) => rol switch
    {
        "rol_cajero" => "Cajero",
        "rol_quimico" => "Químico farmacéutico",
        "rol_almacenero" => "Almacenero",
        "rol_auditor" => "Auditor",
        "db_owner" => "Administrador",
        _ => rol
    };

    /// <summary>Colores del "chip" según el texto de un estado (Vigente, VENCIDO, PERMITIDO...).</summary>
    public static (Color Fondo, Color Texto)? ColorEstado(string valor)
    {
        var v = valor.Trim().ToUpperInvariant();
        if (v.Length == 0) return null;
        if (v.StartsWith("PERMITIDO") || v is "VIGENTE" or "EMITIDA" or "DISPENSADA" or "ATENDIDA" or "ACTIVA")
            return (Color.FromArgb(0xE3, 0xF4, 0xE8), Color.FromArgb(0x1E, 0x7A, 0x3B));
        if (v.StartsWith("DENEGADO") || v.StartsWith("ERROR") || v is "VENCIDO" or "ANULADA" or "VENCIDA")
            return (Color.FromArgb(0xFB, 0xE6, 0xE4), Color.FromArgb(0xA9, 0x2E, 0x22));
        if (v.StartsWith("BLOQUEADO") || v is "PENDIENTE")
            return (Color.FromArgb(0xFC, 0xF1, 0xDC), Color.FromArgb(0x8F, 0x5B, 0x0E));
        return (Color.FromArgb(0xEE, 0xEB, 0xEA), TextoMedio);
    }

    // ---------- Controles ----------

    public static DataGridView Grilla()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = S(40),
            GridColor = Color.FromArgb(0xEE, 0xE9, 0xE7),
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
            EnableHeadersVisualStyles = false,
            Font = Fuente,
        };
        g.RowTemplate.Height = S(34);
        var h = g.ColumnHeadersDefaultCellStyle;
        h.BackColor = h.SelectionBackColor = Color.FromArgb(0xF5, 0xF2, 0xF1);
        h.ForeColor = h.SelectionForeColor = TextoMedio;
        h.Font = new Font("Segoe UI Semibold", 9f);
        h.Padding = new Padding(S(8), 0, S(8), 0);
        h.Alignment = DataGridViewContentAlignment.MiddleLeft;
        h.WrapMode = DataGridViewTriState.False;
        var c = g.DefaultCellStyle;
        c.ForeColor = Texto;
        c.SelectionBackColor = SeleccionSuave;
        c.SelectionForeColor = Texto;
        c.Padding = new Padding(S(8), 0, S(8), 0);
        g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(0xFC, 0xFB, 0xFA);

        g.DataBindingComplete += (_, _) =>
        {
            foreach (DataGridViewColumn col in g.Columns)
            {
                col.AutoSizeMode = DataGridViewAutoSizeColumnMode.NotSet;
                col.MinimumWidth = S(60);
                if (col.ValueType == typeof(DateTime))
                {
                    // Si ninguna fila tiene hora, se muestra solo la fecha.
                    var conHora = g.Rows.Cast<DataGridViewRow>().Any(r => r.Cells[col.Index].Value is DateTime d && d.TimeOfDay != TimeSpan.Zero);
                    col.DefaultCellStyle.Format = conHora ? "dd/MM/yyyy HH:mm" : "dd/MM/yyyy";
                }
                if (col.ValueType == typeof(decimal))
                {
                    col.DefaultCellStyle.Format = "N2";
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
            // Si las columnas no llenan el ancho, la última ocupa el resto (sin franja vacía).
            if (g.AutoSizeColumnsMode != DataGridViewAutoSizeColumnsMode.Fill && g.Columns.Count > 0 &&
                g.Columns.GetColumnsWidth(DataGridViewElementStates.Visible) < g.ClientSize.Width)
                g.Columns[g.Columns.Count - 1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        };

        // Columnas de estado como "chips" de color.
        g.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics is null) return;
            var nombre = g.Columns[e.ColumnIndex].Name;
            if (nombre is not ("Estado" or "Resultado") || e.Value is not string v || ColorEstado(v) is not { } col) return;
            e.PaintBackground(e.CellBounds, true);
            using var f = new Font("Segoe UI Semibold", 8.5f);
            var t = TextRenderer.MeasureText(v, f, Size.Empty, TextFormatFlags.NoPadding);
            var alto = S(22);
            var ancho = Math.Min(t.Width + S(20), e.CellBounds.Width - S(12));
            var r = new Rectangle(e.CellBounds.X + S(8), e.CellBounds.Y + (e.CellBounds.Height - alto) / 2, ancho, alto);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = Redondeado(r, alto / 2))
            using (var b = new SolidBrush(col.Fondo))
                e.Graphics.FillPath(b, p);
            TextRenderer.DrawText(e.Graphics, v, f, r, col.Texto,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            e.Handled = true;
        };

        // Estado vacío.
        g.Paint += (_, e) =>
        {
            if (g.DataSource == null || g.Rows.Count > 0) return;
            var r = new Rectangle(0, g.ColumnHeadersVisible && g.Columns.Count > 0 ? g.ColumnHeadersHeight : 0,
                                  g.ClientSize.Width, S(80));
            TextRenderer.DrawText(e.Graphics, "Sin registros", Fuente, r, TextoSuave,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        return g;
    }

    public static Label Etiqueta(string texto, bool negrita = false) => new()
    {
        Text = texto,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(0, S(8), S(12), S(4)),
        ForeColor = TextoMedio,
        Font = negrita ? FuenteSemibold : Fuente,
    };

    /// <summary>Texto de ayuda gris, con ancho máximo.</summary>
    public static Label Ayuda(string texto, int anchoMaximo = 380) => new()
    {
        Text = texto,
        AutoSize = true,
        MaximumSize = new Size(S(anchoMaximo), 0),
        ForeColor = TextoSuave,
        Margin = new Padding(0, S(14), 0, 0),
    };

    /// <summary>Banner para mensajes de estado o de permiso denegado (alto 0 cuando no hay mensaje).</summary>
    public static Label Aviso() => new AvisoBanner();

    public static void MostrarAviso(Label l, string? texto)
    {
        if (l is AvisoBanner a) { a.Mostrar(texto); return; }
        l.Text = texto ?? "";
        l.Height = string.IsNullOrEmpty(texto) ? 0 : S(44);
    }

    public static ComboBox Combo(int ancho = 320) => new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        FlatStyle = FlatStyle.Standard,
        Width = S(ancho),
        Font = FuenteInput,
        IntegralHeight = false,
        MaxDropDownItems = 14,
    };

    public static Button Boton(string texto, bool principal = false, string? icono = null) =>
        new BotonModerno { Text = texto, Principal = principal, Icono = icono, AutoSize = true };

    /// <summary>Formulario de dos columnas: etiqueta | control.</summary>
    public static TableLayoutPanel Formulario(params (string Etiqueta, Control Control)[] filas)
    {
        var t = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Padding = Padding.Empty };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var (et, ctl) in filas)
        {
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Modernizar(ctl);
            if (string.IsNullOrEmpty(et))
            {
                t.Controls.Add(ctl);
                t.SetColumnSpan(ctl, 2);
            }
            else
            {
                var l = Etiqueta(et);
                if (ctl is TextBox { Multiline: true }) { l.Anchor = AnchorStyles.Left | AnchorStyles.Top; l.Margin = new Padding(0, S(9), S(12), 0); }
                t.Controls.Add(l);
                if (ctl is not Button) ctl.Margin = new Padding(0, S(5), 0, S(5));
                t.Controls.Add(ctl);
            }
        }
        return t;
    }

    /// <summary>Aplica el estilo de entrada (fuente, borde plano) a cajas, combos y fechas.</summary>
    public static void Modernizar(Control c)
    {
        switch (c)
        {
            case ComboBox cb:
                cb.FlatStyle = FlatStyle.Standard; cb.Font = FuenteInput;
                cb.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                break;
            case TextBox tb:
                tb.BorderStyle = BorderStyle.FixedSingle; tb.Font = FuenteInput;
                if (tb.Width >= S(250)) tb.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                break;
            case NumericUpDown n:
                n.BorderStyle = BorderStyle.FixedSingle; n.Font = FuenteInput;
                break;
            case DateTimePicker d:
                d.Font = FuenteInput;
                break;
        }
    }

    /// <summary>Tarjeta blanca redondeada con título (reemplaza al GroupBox).</summary>
    public static Tarjeta Grupo(string titulo, Control contenido, DockStyle dock = DockStyle.Fill)
    {
        var t = new Tarjeta { Titulo = titulo, Dock = dock };
        contenido.Font = Fuente;
        contenido.ForeColor = Texto;
        t.Controls.Add(contenido);
        return t;
    }

    /// <summary>Panel de dos columnas: izquierda de ancho fijo, derecha ocupa el resto.</summary>
    public static TableLayoutPanel Columnas(Control izquierda, Control derecha, int anchoIzquierda = 420)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(anchoIzquierda) + S(8)));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        izquierda.Dock = DockStyle.Fill; derecha.Dock = DockStyle.Fill;
        izquierda.Margin = new Padding(0, 0, S(8), 0);
        derecha.Margin = new Padding(S(8), 0, 0, 0);
        t.Controls.Add(izquierda, 0, 0);
        t.Controls.Add(derecha, 1, 0);
        return t;
    }

    /// <summary>Dos controles apilados verticalmente; el de arriba ocupa el porcentaje indicado.</summary>
    public static TableLayoutPanel Filas(Control arriba, Control abajo, float porcentajeArriba = 50)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, porcentajeArriba));
        t.RowStyles.Add(new RowStyle(SizeType.Percent, 100 - porcentajeArriba));
        arriba.Dock = DockStyle.Fill; abajo.Dock = DockStyle.Fill;
        arriba.Margin = new Padding(0, 0, 0, S(8));
        abajo.Margin = new Padding(0, S(8), 0, 0);
        t.Controls.Add(arriba, 0, 0);
        t.Controls.Add(abajo, 0, 1);
        return t;
    }

    /// <summary>Grilla con su aviso encima, dentro de un panel.</summary>
    public static Panel GrillaConAviso(DataGridView grilla, Label aviso)
    {
        var p = new Panel { Dock = DockStyle.Fill };
        p.Controls.Add(grilla);  // Fill primero
        p.Controls.Add(aviso);   // Top después (se acomoda arriba)
        return p;
    }

    /// <summary>Barra horizontal de controles (filtros, botones) para la parte superior de una tarjeta.</summary>
    public static FlowLayoutPanel Barra(params Control[] controles)
    {
        var b = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new Padding(0, 0, 0, S(10)) };
        foreach (var c in controles)
        {
            Modernizar(c);
            c.Anchor = AnchorStyles.Left;
            c.Margin = c is Button ? new Padding(0, S(2), S(10), S(2)) : new Padding(0, S(4), S(10), S(4));
            b.Controls.Add(c);
        }
        return b;
    }

    public static void CargarCombo(ComboBox combo, DataTable datos, string texto, string valor, string? opcionVacia = null)
    {
        if (opcionVacia != null)
        {
            // La fila "(todas...)" deja vacías las demás columnas: se permiten nulos para que no falle.
            foreach (DataColumn c in datos.Columns) { c.AllowDBNull = true; c.ReadOnly = false; }
            var fila = datos.NewRow();
            fila[valor] = 0;
            fila[texto] = opcionVacia;
            datos.Rows.InsertAt(fila, 0);
        }
        combo.DataSource = null;
        combo.DisplayMember = texto;
        combo.ValueMember = valor;
        combo.DataSource = datos;
    }

    /// <summary>Valor entero seleccionado en un combo, o null si no hay selección o es la opción vacía (0).</summary>
    public static int? Valor(ComboBox combo)
    {
        if (combo.SelectedValue == null || combo.SelectedValue == DBNull.Value) return null;
        if (combo.SelectedValue is DataRowView) return null;
        var v = Convert.ToInt32(combo.SelectedValue);
        return v == 0 ? null : v;
    }

    // ---------- Mensajes ----------

    /// <summary>Error de SQL Server en un diálogo propio (regla de negocio, permiso, restricción...).</summary>
    public static void Error(IWin32Window? dueño, Exception ex)
    {
        var tipo = Errores.Clasificar(ex);
        var icono = tipo switch
        {
            TipoError.PermisoDenegado => TipoDialogo.Bloqueo,
            TipoError.ReglaNegocio or TipoError.Restriccion => TipoDialogo.Advertencia,
            _ => TipoDialogo.Error
        };
        Dialogo.Mostrar(dueño, Errores.Titulo(tipo), Errores.Corto(ex), icono);
    }

    /// <summary>Notificación verde que se cierra sola (operación correcta).</summary>
    public static void Exito(IWin32Window? dueño, string mensaje) => Toast.Mostrar(dueño as Form, mensaje, TipoDialogo.Exito);

    /// <summary>Notificación neutra que se cierra sola (indicaciones como "Seleccione...").</summary>
    public static void Notificar(IWin32Window? dueño, string mensaje) => Toast.Mostrar(dueño as Form, mensaje, TipoDialogo.Info);

    /// <summary>Información que el usuario debe leer con calma (no se cierra sola).</summary>
    public static void Info(IWin32Window? dueño, string titulo, string mensaje) =>
        Dialogo.Mostrar(dueño, titulo, mensaje, TipoDialogo.Info);

    public static bool Confirmar(IWin32Window? dueño, string titulo, string mensaje, string textoAceptar = "Aceptar") =>
        Dialogo.Mostrar(dueño, titulo, mensaje, TipoDialogo.Pregunta, textoAceptar, "Cancelar") == DialogResult.OK;

    // ---------- Dibujo ----------

    public static GraphicsPath Redondeado(Rectangle r, int radio)
    {
        var p = new GraphicsPath();
        var d = Math.Max(1, Math.Min(radio * 2, Math.Min(r.Width, r.Height)));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int atributo, ref int valor, int tamaño);

    /// <summary>Esquinas redondeadas de Windows 11 para ventanas sin borde (en Windows 10 no hace nada).</summary>
    public static void RedondearVentana(IntPtr hwnd)
    {
        try { var redondo = 2; DwmSetWindowAttribute(hwnd, 33, ref redondo, sizeof(int)); }
        catch { /* sistema sin esta función */ }
    }
}

/// <summary>Tarjeta blanca redondeada con borde sutil, sombra y título opcional.</summary>
[DesignerCategory("Code")]
public class Tarjeta : Panel
{
    private string titulo = "";

    public string Titulo
    {
        get => titulo;
        set
        {
            titulo = value;
            Padding = new Padding(S(18), string.IsNullOrEmpty(value) ? S(16) : S(52), S(18), S(18));
            Invalidate();
        }
    }

    public Tarjeta()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
        Titulo = "";
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Ui.Fondo);
        var r = new Rectangle(0, 0, Width - 1, Height - S(3));
        if (r.Width < S(24) || r.Height < S(24)) return;
        using (var sombra = Ui.Redondeado(new Rectangle(r.X, r.Y + S(2), r.Width, r.Height), S(12)))
        using (var b = new SolidBrush(Color.FromArgb(14, 70, 20, 20)))
            g.FillPath(b, sombra);
        using var p = Ui.Redondeado(r, S(12));
        using (var b = new SolidBrush(BackColor)) g.FillPath(b, p);
        using (var pen = new Pen(Ui.Borde)) g.DrawPath(pen, p);
        if (!string.IsNullOrEmpty(titulo))
            TextRenderer.DrawText(g, titulo, Ui.FuenteTarjeta, new Rectangle(S(18), S(14), Width - S(36), S(28)), Ui.Texto,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Botón plano redondeado: principal (granate relleno) o secundario (borde).</summary>
[DesignerCategory("Code")]
public class BotonModerno : Button
{
    private bool encima, presionado;
    public bool Principal { get; set; }
    public string? Icono { get; set; }

    public BotonModerno()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        Font = Ui.FuenteSemibold;
        Padding = new Padding(S(16), S(7), S(16), S(7));
        Margin = new Padding(0, S(14), S(8), 0);
    }

    private int AnchoIcono => Icono is null ? 0 : S(16) + S(8);

    public override Size GetPreferredSize(Size proposedSize)
    {
        var t = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        return new Size(t.Width + AnchoIcono + Padding.Horizontal, Math.Max(S(38), t.Height + Padding.Vertical));
    }

    protected override void OnMouseEnter(EventArgs e) { encima = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { encima = presionado = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { presionado = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { presionado = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); if (AutoSize) Size = GetPreferredSize(Size.Empty); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor is { A: 255 } fondoPadre ? fondoPadre : Color.White);

        Color relleno, texto, borde;
        if (!Enabled)
        {
            relleno = Principal ? Color.FromArgb(0xD8, 0xCF, 0xCD) : Color.White;
            texto = Principal ? Color.White : Color.FromArgb(0xA8, 0xA0, 0x9E);
            borde = Principal ? relleno : Color.FromArgb(0xE3, 0xDD, 0xDB);
        }
        else if (Principal)
        {
            relleno = presionado ? Ui.GranateOscuro : encima ? Ui.GranateClaro : Ui.Granate;
            texto = Color.White;
            borde = relleno;
        }
        else
        {
            relleno = presionado ? Color.FromArgb(0xF3, 0xE3, 0xE3) : encima ? Color.FromArgb(0xFB, 0xF3, 0xF3) : Color.White;
            texto = Ui.Granate;
            borde = encima ? Ui.GranateClaro : Color.FromArgb(0xD9, 0xC4, 0xC4);
        }

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var p = Ui.Redondeado(r, S(8)))
        {
            using (var b = new SolidBrush(relleno)) g.FillPath(b, p);
            using (var pen = new Pen(borde)) g.DrawPath(pen, p);
        }
        if (Focused && ShowFocusCues)
        {
            using var p = Ui.Redondeado(Rectangle.Inflate(r, -S(3), -S(3)), S(6));
            using var pen = new Pen(Principal ? Color.FromArgb(150, 255, 255, 255) : Color.FromArgb(120, Ui.Granate)) { DashStyle = DashStyle.Dot };
            g.DrawPath(pen, p);
        }

        var tam = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        var total = Math.Min(tam.Width + AnchoIcono, Width - S(12));
        var x = (Width - total) / 2;
        if (Icono != null)
        {
            using var fi = Ui.Iconos(10f);
            TextRenderer.DrawText(g, Icono, fi, new Rectangle(x, 0, S(16), Height), texto,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            x += AnchoIcono;
        }
        TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, Width - x - S(6), Height), texto,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Banner redondeado rojo claro con icono, para permisos denegados y errores de carga.</summary>
[DesignerCategory("Code")]
public class AvisoBanner : Label
{
    public AvisoBanner()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Top;
        AutoSize = false;
        Height = 0;
        Font = Ui.Fuente;
        ForeColor = Color.FromArgb(0x9A, 0x1B, 0x1B);
    }

    private int AnchoTexto => Math.Max(Width, S(320)) - S(56);

    public void Mostrar(string? texto)
    {
        Text = texto ?? "";
        Ajustar();
        Invalidate();
    }

    private void Ajustar()
    {
        var alto = string.IsNullOrEmpty(Text) ? 0
            : TextRenderer.MeasureText(Text, Font, new Size(AnchoTexto, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + S(22) + S(10);
        if (Height != alto) Height = alto;
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (!string.IsNullOrEmpty(Text)) Ajustar();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Height <= 0 || string.IsNullOrEmpty(Text)) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Color.White);
        var r = new Rectangle(0, 0, Width - 1, Height - S(10) - 1);
        using (var p = Ui.Redondeado(r, S(8)))
        {
            using (var b = new SolidBrush(Color.FromArgb(0xFD, 0xED, 0xEC))) g.FillPath(b, p);
            using (var pen = new Pen(Color.FromArgb(0xF4, 0xC7, 0xC3))) g.DrawPath(pen, p);
        }
        var icono = Text.Contains("DENEGADO") ? Ui.Icono.Candado : Ui.Icono.Error;
        using (var fi = Ui.Iconos(11f))
            TextRenderer.DrawText(g, icono, fi, new Rectangle(S(12), S(11), S(22), S(20)), Ui.Peligro,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(S(42), S(11), AnchoTexto, r.Height - S(16)), ForeColor,
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.Left);
    }
}
