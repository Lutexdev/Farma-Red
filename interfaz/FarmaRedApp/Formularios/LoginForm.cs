using System.ComponentModel;
using System.Data;
using System.Drawing.Drawing2D;
using FarmaRedApp.Datos;
using FarmaRedApp.Seguridad;
using Microsoft.Data.SqlClient;
using static FarmaRedApp.Formularios.Escala;

namespace FarmaRedApp.Formularios;

/// <summary>
/// Pantalla de ingreso: usuario y contraseña de la aplicación (Seguridad/Usuarios.cs).
/// Cada usuario entra con el usuario de BD de su rol mediante EXECUTE AS USER.
/// </summary>
[DesignerCategory("Code")]
public class LoginForm : Form
{
    private static readonly int Margen = S(40);
    private static readonly int AnchoCampo = S(420) - 2 * S(40);

    private readonly CampoTexto txtUsuario = new(Ui.Icono.Usuario);
    private readonly CampoTexto txtClave = new(Ui.Icono.Candado, clave: true);
    private readonly Button btnIngresar = Ui.Boton("Ingresar", principal: true);
    private readonly Label lblMensaje = new()
    {
        AutoSize = false, ForeColor = Ui.Peligro, Font = Ui.Fuente, TextAlign = ContentAlignment.MiddleLeft,
    };
    private readonly Label lblEstado = new() { AutoSize = true, Font = new Font("Segoe UI", 8.25f), ForeColor = Ui.TextoSuave };
    private readonly Label lblPunto = new() { AutoSize = true, Text = "●", Font = new Font("Segoe UI", 9f) };
    private readonly Label btnConexion = new()
    {
        AutoSize = true, Text = Ui.Icono.Configuracion, Font = Ui.Iconos(11f), ForeColor = Ui.TextoSuave, Cursor = Cursors.Hand,
        AccessibleName = "Configurar conexión", AccessibleRole = AccessibleRole.PushButton,
    };
    private readonly ToolTip ayuda = new();

    public LoginForm()
    {
        Text = "FarmaRed — Iniciar sesión";
        Font = Ui.Fuente;
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(S(420), S(560));

        var cabecera = new Cabecera { Bounds = new Rectangle(0, 0, S(420), S(176)) };

        var titulo = new Label
        {
            Text = "Iniciar sesión", AutoSize = true, ForeColor = Ui.Texto,
            Font = new Font("Segoe UI Semibold", 15f), Location = new Point(Margen - S(2), S(200)),
        };

        var y = S(254);
        var lblU = Ui.Etiqueta("Usuario", true); lblU.Location = new Point(Margen, y);
        txtUsuario.Bounds = new Rectangle(Margen, y + S(24), AnchoCampo, S(42));
        y += S(80);
        var lblC = Ui.Etiqueta("Contraseña", true); lblC.Location = new Point(Margen, y);
        txtClave.Bounds = new Rectangle(Margen, y + S(24), AnchoCampo, S(42));
        y += S(72);
        lblMensaje.Bounds = new Rectangle(Margen, y, AnchoCampo, S(24));
        y += S(28);
        btnIngresar.AutoSize = false;
        btnIngresar.Bounds = new Rectangle(Margen, y, AnchoCampo, S(46));
        btnIngresar.Font = new Font("Segoe UI Semibold", 11f);

        // Pie: estado de la conexión y engranaje
        var pie = S(560) - S(36);
        lblPunto.Location = new Point(Margen - S(2), pie);
        lblEstado.Location = new Point(Margen + S(14), pie + S(2));
        btnConexion.Location = new Point(S(420) - Margen - S(18), pie);
        ayuda.SetToolTip(btnConexion, "Configurar conexión");

        Controls.AddRange(new Control[]
        {
            cabecera, titulo, lblU, txtUsuario, lblC, txtClave, lblMensaje, btnIngresar, lblPunto, lblEstado, btnConexion,
        });
        AcceptButton = btnIngresar;

        btnIngresar.Click += (_, _) => Ingresar();
        btnConexion.Click += (_, _) => Configurar();
        btnConexion.MouseEnter += (_, _) => btnConexion.ForeColor = Ui.Granate;
        btnConexion.MouseLeave += (_, _) => btnConexion.ForeColor = Ui.TextoSuave;
        txtUsuario.Caja.TextChanged += (_, _) => lblMensaje.Text = "";
        txtClave.Caja.TextChanged += (_, _) => lblMensaje.Text = "";
        Shown += (_, _) => { ProbarConexion(); txtUsuario.Caja.Focus(); };
    }

    // ================= Conexión =================

    private bool ProbarConexion()
    {
        Sesion.CadenaBase = Configuracion.LeerCadena();
        var servidor = new SqlConnectionStringBuilder(Sesion.CadenaBase).DataSource;
        try
        {
            using var cn = Db.AbrirAdministrador();
            lblPunto.ForeColor = Ui.Verde;
            lblEstado.Text = "Conectado";
            ayuda.SetToolTip(lblEstado, $"{servidor} · base {cn.Database}");
            return true;
        }
        catch (Exception ex)
        {
            lblPunto.ForeColor = Ui.Peligro;
            lblEstado.Text = "Sin conexión";
            ayuda.SetToolTip(lblEstado, $"{servidor}: {Errores.Corto(ex)}");
            return false;
        }
    }

    private void Configurar()
    {
        using var dlg = new ConexionDialog(Configuracion.LeerCadena());
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            Configuracion.GuardarCadena(dlg.Cadena);
            lblMensaje.Text = "";
            ProbarConexion();
        }
    }

    // ================= Ingreso =================

    private void Ingresar()
    {
        var usuario = txtUsuario.Caja.Text.Trim();
        if (usuario.Length == 0) { Error("Escriba su usuario.", txtUsuario); return; }
        if (txtClave.Caja.Text.Length == 0) { Error("Escriba su contraseña.", txtClave); return; }

        var usuarioBD = Usuarios.Validar(usuario, txtClave.Caja.Text);
        if (usuarioBD is null)
        {
            txtClave.Caja.Clear();
            Error("Usuario o contraseña incorrectos.", txtClave);
            return;
        }

        Sesion.Limpiar();
        Sesion.CadenaBase = Configuracion.LeerCadena();
        Sesion.Modo = ModoConexion.Suplantacion;
        Sesion.UsuarioBD = usuarioBD;
        Sesion.MostrarTodo = false;

        try
        {
            Cursor = Cursors.WaitCursor;
            btnIngresar.Enabled = false;
            btnIngresar.Text = "Ingresando…";
            Refresh();

            // Datos del empleado (se leen con la cuenta administradora, como antes).
            using (var cn = Db.AbrirAdministrador())
            using (var cmd = new SqlCommand(Consultas.EmpleadosConUsuario, cn))
            {
                var dt = new DataTable();
                dt.Load(cmd.ExecuteReader());
                var fila = dt.Rows.Cast<DataRow>()
                    .FirstOrDefault(r => string.Equals(r["UsuarioBD"].ToString(), usuarioBD, StringComparison.OrdinalIgnoreCase));
                if (fila is null)
                {
                    Error($"No hay un empleado con el usuario de base de datos {usuarioBD}.", txtUsuario);
                    return;
                }
                Sesion.IdEmpleado = Convert.ToInt32(fila["IdEmpleado"]);
                Sesion.IdSede = Convert.ToInt32(fila["IdSede"]);
                Sesion.NombreEmpleado = fila["NombreCompleto"].ToString()!;
                Sesion.NombreSede = fila["Sede"].ToString()!;
            }

            var id = Db.Consultar(Consultas.Identidad).Rows[0];
            Sesion.UsuarioBD = id["UsuarioBD"].ToString()!;
            Sesion.LoginServidor = id["LoginServidor"].ToString()!;
            Sesion.Rol = id["Rol"].ToString()!;

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            ProbarConexion();
            Error(Errores.Clasificar(ex) == TipoError.Conexion
                ? "Sin conexión con SQL Server. Revise la conexión (engranaje)."
                : "No se pudo iniciar sesión: " + Errores.Corto(ex), txtUsuario);
        }
        finally
        {
            Cursor = Cursors.Default;
            btnIngresar.Enabled = true;
            btnIngresar.Text = "Ingresar";
        }
    }

    private void Error(string texto, CampoTexto foco)
    {
        lblMensaje.Text = texto;
        foco.Caja.Focus();
    }

    // ================= Controles propios =================

    /// <summary>Franja superior granate con la cruz y el nombre.</summary>
    [DesignerCategory("Code")]
    private sealed class Cabecera : Control
    {
        public Cabecera()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var fondo = new LinearGradientBrush(ClientRectangle, Color.FromArgb(0x7A, 0x1C, 0x1C),
                                                       Color.FromArgb(0x45, 0x0D, 0x0D), 50f))
                g.FillRectangle(fondo, ClientRectangle);

            using (var b = new SolidBrush(Color.FromArgb(20, 255, 255, 255)))
            {
                g.FillEllipse(b, Width - S(130), -S(80), S(220), S(220));
                g.FillEllipse(b, -S(70), Height - S(60), S(150), S(150));
            }

            // Cruz de farmacia centrada
            var s = S(14);
            var cx = (Width - 3 * s) / 2; var cy = S(30);
            using (var b = new SolidBrush(Color.White))
            {
                using var p1 = Ui.Redondeado(new Rectangle(cx + s, cy, s, s * 3), S(3));
                using var p2 = Ui.Redondeado(new Rectangle(cx, cy + s, s * 3, s), S(3));
                g.FillPath(b, p1);
                g.FillPath(b, p2);
            }

            var centro = TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPadding;
            using var fTitulo = new Font("Segoe UI Semibold", 22f);
            using var fSub = new Font("Segoe UI", 10f);
            TextRenderer.DrawText(g, "FarmaRed", fTitulo, new Rectangle(0, S(82), Width, S(44)), Color.White, centro);
            TextRenderer.DrawText(g, "Cadena de boticas", fSub, new Rectangle(0, S(128), Width, S(24)),
                Color.FromArgb(0xE6, 0xC9, 0xC9), centro);
        }
    }

    /// <summary>Caja de texto con borde redondeado, icono y (en contraseñas) botón para mostrarla.</summary>
    [DesignerCategory("Code")]
    private sealed class CampoTexto : Panel
    {
        public TextBox Caja { get; } = new()
        {
            BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 11f), BackColor = Color.White, ForeColor = Ui.Texto,
        };
        private readonly string icono;
        private readonly Label ojo = new()
        {
            AutoSize = false, Text = Ui.Icono.Ver, Font = Ui.Iconos(11f), ForeColor = Ui.TextoSuave, Cursor = Cursors.Hand,
            TextAlign = ContentAlignment.MiddleCenter, AccessibleName = "Mostrar contraseña", AccessibleRole = AccessibleRole.PushButton,
        };
        private readonly bool clave;

        public CampoTexto(string icono, bool clave = false)
        {
            this.icono = icono;
            this.clave = clave;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Cursor = Cursors.IBeam;
            Caja.UseSystemPasswordChar = clave;
            Controls.Add(Caja);
            if (clave)
            {
                Controls.Add(ojo);
                ojo.Click += (_, _) =>
                {
                    Caja.UseSystemPasswordChar = !Caja.UseSystemPasswordChar;
                    ojo.Text = Caja.UseSystemPasswordChar ? Ui.Icono.Ver : Ui.Icono.Ocultar;
                    ojo.AccessibleName = Caja.UseSystemPasswordChar ? "Mostrar contraseña" : "Ocultar contraseña";
                    Caja.Focus();
                };
            }
            Caja.GotFocus += (_, _) => Invalidate();
            Caja.LostFocus += (_, _) => Invalidate();
            Click += (_, _) => Caja.Focus();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            var izq = S(40);
            var der = clave ? S(40) : S(12);
            Caja.SetBounds(izq, (Height - Caja.PreferredHeight) / 2, Width - izq - der, Caja.PreferredHeight);
            ojo.SetBounds(Width - S(38), S(2), S(34), Height - S(4));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Color.White);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using var camino = Ui.Redondeado(r, S(8));
            using (var b = new SolidBrush(Color.White)) g.FillPath(b, camino);
            var foco = Caja.Focused;
            using (var p = new Pen(foco ? Ui.Granate : Ui.Borde, foco ? S(2) / 1.25f : 1f)) g.DrawPath(p, camino);
            using var fi = Ui.Iconos(11f);
            TextRenderer.DrawText(g, icono, fi, new Rectangle(S(10), 0, S(24), Height),
                foco ? Ui.Granate : Ui.TextoSuave, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}

/// <summary>Ventana para cambiar el servidor o la cadena de conexión.</summary>
[DesignerCategory("Code")]
public class ConexionDialog : Form
{
    private readonly TextBox txtServidor = new() { Width = S(360) };
    private readonly TextBox txtBase = new() { Width = S(360) };
    private readonly RadioButton rbWindows = new() { Text = "Windows (mi cuenta)", AutoSize = true, Checked = true };
    private readonly RadioButton rbSql = new() { Text = "Usuario SQL (ej. sa)", AutoSize = true };
    private readonly TextBox txtUsuario = new() { Width = S(200) };
    private readonly TextBox txtClave = new() { Width = S(200), UseSystemPasswordChar = true };
    private readonly Label lblResultado = new() { AutoSize = true, MaximumSize = new Size(S(480), 0) };

    public string Cadena { get; private set; } = "";

    public ConexionDialog(string cadenaActual)
    {
        Text = "Configurar conexión";
        Font = Ui.Fuente;
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(S(16));

        var b = new SqlConnectionStringBuilder(cadenaActual);
        txtServidor.Text = b.DataSource;
        txtBase.Text = string.IsNullOrEmpty(b.InitialCatalog) ? "FarmaRed" : b.InitialCatalog;
        rbSql.Checked = !b.IntegratedSecurity;
        txtUsuario.Text = b.UserID;
        txtClave.Text = b.Password;

        var auth = new FlowLayoutPanel { AutoSize = true };
        auth.Controls.Add(rbWindows);
        auth.Controls.Add(rbSql);

        var ejemplos = new Label
        {
            AutoSize = true, ForeColor = Color.DimGray, MaximumSize = new Size(S(380), 0),
            Text = @"Ejemplos: (localdb)\MSSQLLocalDB · localhost · localhost\SQLEXPRESS",
        };
        var form = Ui.Formulario(
            ("Servidor:", txtServidor), ("", ejemplos), ("Base de datos:", txtBase),
            ("Autenticación:", auth), ("Usuario:", txtUsuario), ("Contraseña:", txtClave));
        form.Dock = DockStyle.None;

        var btnProbar = Ui.Boton("Probar");
        var btnGuardar = Ui.Boton("Guardar", principal: true);
        var btnCancelar = Ui.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;
        var botones = new FlowLayoutPanel { AutoSize = true };
        botones.Controls.AddRange(new Control[] { btnGuardar, btnProbar, btnCancelar });

        var col = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Location = new Point(S(16), S(16)),
        };
        col.Controls.AddRange(new Control[] { form, botones, lblResultado });
        Controls.Add(col);
        AcceptButton = btnGuardar;
        CancelButton = btnCancelar;

        void Auth() => txtUsuario.Enabled = txtClave.Enabled = rbSql.Checked;
        rbSql.CheckedChanged += (_, _) => Auth();
        Auth();
        btnProbar.Click += (_, _) => Probar();
        btnGuardar.Click += (_, _) =>
        {
            if (!Probar()) return;
            Cadena = Construir();
            DialogResult = DialogResult.OK;
            Close();
        };
    }

    private string Construir()
    {
        var b = new SqlConnectionStringBuilder
        {
            DataSource = txtServidor.Text.Trim(),
            InitialCatalog = txtBase.Text.Trim(),
            TrustServerCertificate = true,
            IntegratedSecurity = rbWindows.Checked,
        };
        if (rbSql.Checked) { b.UserID = txtUsuario.Text.Trim(); b.Password = txtClave.Text; }
        return b.ConnectionString;
    }

    private bool Probar()
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            using var cn = new SqlConnection(Construir());
            cn.Open();
            lblResultado.ForeColor = Color.DarkGreen;
            lblResultado.Text = $"Conexión correcta: {cn.DataSource} · {cn.Database}";
            return true;
        }
        catch (Exception ex)
        {
            lblResultado.ForeColor = Color.FromArgb(0x9A, 0x1B, 0x1B);
            lblResultado.Text = Errores.Corto(ex);
            return false;
        }
        finally { Cursor = Cursors.Default; }
    }
}
