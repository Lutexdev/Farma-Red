using System.ComponentModel;
using System.Drawing.Drawing2D;
using FarmaRedApp.Datos;
using FarmaRedApp.Paneles;
using static FarmaRedApp.Formularios.Escala;

namespace FarmaRedApp.Formularios;

/// <summary>Ventana principal: barra lateral con las secciones del rol, barra superior y contenido.</summary>
[DesignerCategory("Code")]
public class MainForm : Form
{
    public bool CerroSesion { get; private set; }

    /// <summary>Qué secciones ve cada rol, además de Inicio (la base de datos decide igual lo que se puede hacer).</summary>
    private static readonly Dictionary<string, string[]> PestañasPorRol = new()
    {
        ["rol_cajero"] = new[] { "Venta", "Recetas", "Seguridad" },
        ["rol_quimico"] = new[] { "Venta", "Recetas", "Anulación", "Reportes", "Seguridad" },
        ["rol_almacenero"] = new[] { "Lotes", "Transferencias", "Reportes", "Seguridad" },
        ["rol_auditor"] = new[] { "Reportes", "Auditoría", "Lotes", "Transferencias", "Anulación", "Seguridad" },
    };

    private static readonly (string Nombre, string Icono, string Descripcion, Func<PanelBase> Crear)[] Todas =
    {
        ("Inicio", Ui.Icono.Inicio, "Resumen del día", () => new InicioPanel()),
        ("Venta", Ui.Icono.Venta, "Registro de ventas", () => new VentaPanel()),
        ("Recetas", Ui.Icono.Recetas, "Recetas médicas", () => new RecetasPanel()),
        ("Anulación", Ui.Icono.Anulacion, "Anulación de ventas", () => new AnulacionPanel()),
        ("Lotes", Ui.Icono.Lotes, "Lotes y stock por sede", () => new LotesPanel()),
        ("Transferencias", Ui.Icono.Transferencias, "Movimientos entre sedes", () => new TransferenciasPanel()),
        ("Reportes", Ui.Icono.Reportes, "Consultas analíticas", () => new ReportesPanel()),
        ("Auditoría", Ui.Icono.Auditoria, "Registros de auditoría", () => new AuditoriaPanel()),
        ("Seguridad", Ui.Icono.Seguridad, "Permisos de su usuario", () => new SeguridadPanel()),
    };

    private readonly Panel contenido = new() { Dock = DockStyle.Fill, BackColor = Ui.Fondo };
    private readonly Label lblSeccion = new() { AutoSize = true, ForeColor = Ui.Texto, Font = new Font("Segoe UI Semibold", 16f) };
    private readonly Label lblDescripcion = new() { AutoSize = true, ForeColor = Ui.TextoSuave, Font = new Font("Segoe UI", 10f) };
    private readonly Dictionary<string, (NavBoton Boton, PanelBase Panel, string Descripcion)> secciones = new();
    private string? actual;

    public MainForm()
    {
        Text = $"FarmaRed — {Sesion.UsuarioBD} ({Sesion.Rol})";
        Font = Ui.Fuente;
        BackColor = Ui.Fondo;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(S(1320), S(820));
        MinimumSize = new Size(S(1100), S(700));
        WindowState = FormWindowState.Maximized;

        var lateral = new BarraLateral { Dock = DockStyle.Left, Width = S(236) };
        var superior = CrearBarraSuperior();
        contenido.Padding = new Padding(S(24), S(20), S(24), S(20));

        Controls.Add(contenido);
        Controls.Add(superior);
        Controls.Add(lateral);

        CrearSecciones(lateral);

        var salir = new NavBoton(Ui.Icono.Salir, "Cerrar sesión")
        {
            Bounds = new Rectangle(S(12), lateral.Height - S(60), lateral.Width - S(24), S(42)),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
        };
        salir.Click += (_, _) => { CerroSesion = true; Close(); };
        lateral.Controls.Add(salir);

        Shown += (_, _) => Seleccionar(secciones.Keys.First());
    }

    // ---------- Construcción ----------

    private Panel CrearBarraSuperior()
    {
        var p = new Panel { Dock = DockStyle.Top, Height = S(84), BackColor = Color.White };
        p.Paint += (_, e) =>
        {
            using var pen = new Pen(Ui.Borde);
            e.Graphics.DrawLine(pen, 0, p.Height - 1, p.Width, p.Height - 1);
        };
        lblSeccion.Location = new Point(S(24), S(14));
        lblDescripcion.Location = new Point(S(26), S(50));

        var lblIdentidad = new Label
        {
            AutoSize = true, ForeColor = Ui.TextoSuave, TextAlign = ContentAlignment.TopRight,
            Text = $"Usuario BD: {Sesion.UsuarioBD}",
        };
        p.Controls.AddRange(new Control[] { lblSeccion, lblDescripcion, lblIdentidad });
        void Acomodar()
        {
            lblIdentidad.Location = new Point(p.Width - lblIdentidad.Width - S(24), (p.Height - lblIdentidad.Height) / 2);
            lblDescripcion.MaximumSize = new Size(Math.Max(S(200), lblIdentidad.Left - lblDescripcion.Left - S(24)), 0);
        }
        p.Resize += (_, _) => Acomodar();
        lblIdentidad.SizeChanged += (_, _) => Acomodar();
        return p;
    }

    private void CrearSecciones(BarraLateral lateral)
    {
        var permitidas = Sesion.MostrarTodo || !PestañasPorRol.TryGetValue(Sesion.Rol, out var lista)
            ? Todas.Select(t => t.Nombre).ToArray()
            : lista.Prepend("Inicio").ToArray();

        var y = S(136);
        foreach (var nombre in permitidas)
        {
            var (n, icono, descripcion, crear) = Todas.First(t => t.Nombre == nombre);
            var boton = new NavBoton(icono, n)
            {
                Bounds = new Rectangle(S(12), y, lateral.Width - S(24), S(42)),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
            };
            boton.Click += (_, _) => Seleccionar(n);
            lateral.Controls.Add(boton);
            y += S(46);

            var panel = crear();
            panel.Visible = false;
            contenido.Controls.Add(panel);
            secciones[n] = (boton, panel, descripcion);
        }

        if (secciones["Inicio"].Panel is InicioPanel inicio)
        {
            inicio.Navegar = Seleccionar;
            inicio.Secciones = secciones.Keys.Where(k => k != "Inicio")
                .Select(k => (k, Todas.First(t => t.Nombre == k).Icono)).ToList();
        }
    }

    // ---------- Navegación ----------

    private void Seleccionar(string nombre)
    {
        if (!secciones.TryGetValue(nombre, out var s)) return;
        if (actual != null && actual != nombre)
        {
            secciones[actual].Boton.Activo = false;
            secciones[actual].Panel.Visible = false;
        }
        actual = nombre;
        s.Boton.Activo = true;
        lblSeccion.Text = nombre;
        lblDescripcion.Text = s.Descripcion;
        s.Panel.Visible = true;
        s.Panel.BringToFront();

        Cursor = Cursors.WaitCursor;
        try { s.Panel.Cargar(); }
        catch (Exception ex) { Ui.Error(this, ex); }
        finally { Cursor = Cursors.Default; }
    }

    // ================= Barra lateral =================

    [DesignerCategory("Code")]
    private sealed class BarraLateral : Panel
    {
        public BarraLateral()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Width <= 0 || Height <= 0) return;
            using var b = new LinearGradientBrush(ClientRectangle, Ui.GranateOscuro, Color.FromArgb(0x55, 0x13, 0x13), 90f);
            e.Graphics.FillRectangle(b, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var claro = Color.FromArgb(0xE6, 0xC9, 0xC9);
            var tenue = Color.FromArgb(0xB8, 0x8E, 0x8E);

            // Logo: cruz de farmacia + nombre.
            int cx = S(24), cy = S(30), s = S(10);
            using (var b = new SolidBrush(Color.White))
            {
                using var p1 = Ui.Redondeado(new Rectangle(cx + s, cy, s, s * 3), S(2));
                using var p2 = Ui.Redondeado(new Rectangle(cx, cy + s, s * 3, s), S(2));
                g.FillPath(b, p1);
                g.FillPath(b, p2);
            }
            using (var f = new Font("Segoe UI Semibold", 16f))
                TextRenderer.DrawText(g, "FarmaRed", f, new Point(S(64), S(22)), Color.White);
            using (var f = new Font("Segoe UI", 8.5f))
                TextRenderer.DrawText(g, "Cadena de boticas", f, new Point(S(66), S(54)), claro);

            using (var f = new Font("Segoe UI Semibold", 8f))
                TextRenderer.DrawText(g, "MENÚ", f, new Point(S(26), S(108)), tenue);

            // Tarjeta del usuario.
            var yUsuario = Height - S(150);
            using (var pen = new Pen(Color.FromArgb(40, 255, 255, 255)))
                g.DrawLine(pen, S(20), yUsuario, Width - S(20), yUsuario);

            var nombre = string.IsNullOrEmpty(Sesion.NombreEmpleado) ? Sesion.UsuarioBD : Sesion.NombreEmpleado;
            var iniciales = string.Concat(nombre.Split(' ', '_', StringSplitOptions.RemoveEmptyEntries)
                                                .Where(p => p.Length > 0 && char.IsLetter(p[0])).Take(2)
                                                .Select(p => char.ToUpper(p[0])));
            var c = new Rectangle(S(22), yUsuario + S(20), S(42), S(42));
            using (var b = new SolidBrush(Ui.ColorRol(Sesion.Rol))) g.FillEllipse(b, c);
            using (var pen = new Pen(Color.FromArgb(90, 255, 255, 255), S(2))) g.DrawEllipse(pen, c);
            using (var f = new Font("Segoe UI Semibold", 11f))
                TextRenderer.DrawText(g, iniciales, f, c, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int x = c.Right + S(12), ancho = Width - x - S(14);
            var flags = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            using (var f = new Font("Segoe UI Semibold", 10f))
                TextRenderer.DrawText(g, nombre, f, new Rectangle(x, c.Top + S(1), ancho, S(22)), Color.White, flags);
            using (var f = new Font("Segoe UI", 8.5f))
                TextRenderer.DrawText(g, Ui.NombreRol(Sesion.Rol), f, new Rectangle(x, c.Top + S(22), ancho, S(18)), claro, flags);
        }
    }
}

/// <summary>Botón de navegación de la barra lateral (icono + texto, estado activo y hover).</summary>
[DesignerCategory("Code")]
public class NavBoton : Control
{
    private readonly string icono;
    private bool activo, encima;

    public bool Activo
    {
        get => activo;
        set { activo = value; Invalidate(); }
    }

    public NavBoton(string icono, string texto)
    {
        this.icono = icono;
        Text = texto;
        AccessibleName = texto;
        AccessibleRole = AccessibleRole.PushButton;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    protected override void OnMouseEnter(EventArgs e) { encima = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { encima = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Enter or Keys.Space || base.IsInputKey(keyData);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Enter or Keys.Space) OnClick(EventArgs.Empty);
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        if (activo || encima)
        {
            using var p = Ui.Redondeado(r, S(8));
            using var b = new SolidBrush(Color.FromArgb(activo ? 38 : 18, 255, 255, 255));
            g.FillPath(b, p);
        }
        if (activo)
        {
            using var p = Ui.Redondeado(new Rectangle(0, S(10), S(4), Height - S(20)), S(2));
            using var b = new SolidBrush(Color.FromArgb(0xF2, 0xB8, 0xB8));
            g.FillPath(b, p);
        }
        if (Focused && ShowFocusCues)
        {
            using var p = Ui.Redondeado(Rectangle.Inflate(r, -1, -1), S(8));
            using var pen = new Pen(Color.FromArgb(120, 255, 255, 255)) { DashStyle = DashStyle.Dot };
            g.DrawPath(pen, p);
        }
        var color = activo ? Color.White : Color.FromArgb(0xE8, 0xD6, 0xD6);
        using (var fi = Ui.Iconos(12f))
            TextRenderer.DrawText(g, icono, fi, new Rectangle(S(14), 0, S(24), Height), color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        using var f = new Font(activo ? "Segoe UI Semibold" : "Segoe UI", 10f);
        TextRenderer.DrawText(g, Text, f, new Rectangle(S(48), 0, Width - S(56), Height), color,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}
