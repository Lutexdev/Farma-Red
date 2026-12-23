using System.ComponentModel;
using System.Data;
using System.Drawing.Drawing2D;
using System.Globalization;
using FarmaRedApp.Datos;
using FarmaRedApp.Formularios;
using static FarmaRedApp.Formularios.Escala;

namespace FarmaRedApp.Paneles;

/// <summary>
/// Inicio: saludo, indicadores del día y accesos rápidos. Cada indicador es un SELECT de solo lectura
/// que se ejecuta con el usuario de la sesión; si SQL Server lo niega, la tarjeta lo muestra con un candado.
/// </summary>
public class InicioPanel : PanelBase
{
    private static readonly CultureInfo Peru = new("es-PE");

    private sealed record Indicador(string Titulo, string Detalle, string Icono, Color Color, string Seccion, string Sql,
                                    Func<DataRow, (string Valor, string Pie)> Formato);

    private static readonly Indicador[] Indicadores =
    {
        new("Ventas de hoy", "Emitidas en todas las sedes", Ui.Icono.Venta, Color.FromArgb(0x1F, 0x6F, 0x8B), "Venta", @"
SELECT COUNT(*) AS Valor, ISNULL(SUM(Total), 0) AS Extra
FROM Ventas.vw_VentaTotal
WHERE Estado = 'Emitida' AND CAST(FechaHora AS DATE) = CAST(GETDATE() AS DATE);",
            r => (Convert.ToInt32(r["Valor"]).ToString("N0", Peru), $"S/ {Convert.ToDecimal(r["Extra"]).ToString("N2", Peru)} vendidos")),

        new("Vendido este mes", "Ventas emitidas desde el día 1", Ui.Icono.Reportes, Ui.Granate, "Reportes", @"
SELECT COUNT(*) AS Valor, ISNULL(SUM(Total), 0) AS Extra
FROM Ventas.vw_VentaTotal
WHERE Estado = 'Emitida' AND FechaHora >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);",
            r => ($"S/ {Convert.ToDecimal(r["Extra"]).ToString("N2", Peru)}", $"{Convert.ToInt32(r["Valor"])} ventas")),

        new("Recetas pendientes", "Aún no dispensadas", Ui.Icono.Recetas, Color.FromArgb(0x8A, 0x5A, 0x12), "Recetas", @"
SELECT COUNT(*) AS Valor FROM Ventas.Receta WHERE Estado = 'Pendiente';",
            r => (Convert.ToInt32(r["Valor"]).ToString("N0", Peru), "Esperan su venta")),

        new("Lotes por vencer", "Con stock, en los próximos 90 días", Ui.Icono.Reloj, Ui.Ambar, "Lotes", @"
SELECT COUNT(DISTINCT s.IdLote) AS Valor
FROM Inventario.StockSede s
JOIN Inventario.Lote l ON l.IdLote = s.IdLote
WHERE s.Cantidad > 0
  AND l.FechaVencimiento BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(DAY, 90, CAST(GETDATE() AS DATE));",
            r => (Convert.ToInt32(r["Valor"]).ToString("N0", Peru), "Priorizar por FEFO")),

        new("Transferencias del mes", "Movimientos entre sedes", Ui.Icono.Transferencias, Color.FromArgb(0x3D, 0x4B, 0x5C), "Transferencias", @"
SELECT COUNT(*) AS Valor FROM Inventario.Transferencia
WHERE FechaHora >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);",
            r => (Convert.ToInt32(r["Valor"]).ToString("N0", Peru), "Desde el día 1")),

        new("Registros de auditoría", "En los 4 logs inmutables", Ui.Icono.Auditoria, Color.FromArgb(0x2E, 0x6B, 0x5E), "Auditoría", @"
SELECT (SELECT COUNT(*) FROM Auditoria.LogStock) + (SELECT COUNT(*) FROM Auditoria.LogVenta)
     + (SELECT COUNT(*) FROM Auditoria.LogPrecio) + (SELECT COUNT(*) FROM Auditoria.LogAccesoReceta) AS Valor;",
            r => (Convert.ToInt32(r["Valor"]).ToString("N0", Peru), "Stock, ventas, precios y recetas")),
    };

    public Action<string>? Navegar { get; set; }
    public IReadOnlyList<(string Nombre, string Icono)> Secciones { get; set; } = Array.Empty<(string, string)>();

    private readonly Panel lienzo = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly Label lblSaludo = new() { AutoSize = true, ForeColor = Ui.Texto, Font = new Font("Segoe UI Semibold", 15f) };
    private readonly Label lblFecha = new() { AutoSize = true, ForeColor = Ui.TextoSuave, Font = new Font("Segoe UI", 10f) };
    private readonly TarjetaIndicador[] tarjetas;
    private readonly Tarjeta tarjetaAccesos = new() { Titulo = "Accesos rápidos" };
    private readonly FlowLayoutPanel accesos = new() { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
    private int version;

    public InicioPanel()
    {
        tarjetas = Indicadores.Select(i => new TarjetaIndicador(i.Titulo, i.Detalle, i.Icono, i.Color)).ToArray();
        for (var k = 0; k < tarjetas.Length; k++)
        {
            var seccion = Indicadores[k].Seccion;
            tarjetas[k].Click += (_, _) => { if (Secciones.Any(s => s.Nombre == seccion)) Navegar?.Invoke(seccion); };
        }

        tarjetaAccesos.Controls.Add(accesos);
        lienzo.Controls.Add(lblSaludo);
        lienzo.Controls.Add(lblFecha);
        lienzo.Controls.AddRange(tarjetas);
        lienzo.Controls.Add(tarjetaAccesos);
        Controls.Add(lienzo);
        lienzo.Resize += (_, _) => Acomodar();
    }

    private void Acomodar()
    {
        if (lienzo.ClientSize.Width <= 0) return;
        lienzo.SuspendLayout();
        var y = -lienzo.VerticalScroll.Value;
        lblSaludo.Location = new Point(0, y);
        lblFecha.Location = new Point(S(2), lblSaludo.Bottom + S(2));
        y = lblFecha.Bottom + S(20);

        int hueco = S(16), ancho = lienzo.ClientSize.Width - S(2);
        int columnas = ancho >= S(1000) ? 3 : 2;
        int w = (ancho - hueco * (columnas - 1)) / columnas, h = S(136);
        for (var k = 0; k < tarjetas.Length; k++)
            tarjetas[k].Bounds = new Rectangle(k % columnas * (w + hueco), y + k / columnas * (h + hueco), w, h);
        y += (tarjetas.Length + columnas - 1) / columnas * (h + hueco) + S(4);

        var interior = ancho - tarjetaAccesos.Padding.Horizontal;
        var alto = accesos.GetPreferredSize(new Size(interior, 0)).Height;
        tarjetaAccesos.Bounds = new Rectangle(0, y, ancho, tarjetaAccesos.Padding.Vertical + alto);
        lienzo.ResumeLayout();
    }

    public override async void Cargar()
    {
        var nombre = string.IsNullOrEmpty(Sesion.NombreEmpleado) ? Sesion.UsuarioBD : Sesion.NombreEmpleado.Split(' ')[0];
        var hora = DateTime.Now.Hour;
        lblSaludo.Text = $"{(hora < 12 ? "Buenos días" : hora < 19 ? "Buenas tardes" : "Buenas noches")}, {nombre}";
        var fecha = DateTime.Now.ToString("dddd, d 'de' MMMM 'de' yyyy", Peru);
        lblFecha.Text = char.ToUpper(fecha[0]) + fecha[1..] + "   ·   " + Ui.NombreRol(Sesion.Rol);

        CrearAccesos();
        Acomodar();

        var v = ++version;
        foreach (var t in tarjetas) t.Cargando();
        var tareas = Indicadores.Select(async (ind, k) =>
        {
            try
            {
                var dt = await Task.Run(() => Db.Consultar(ind.Sql));
                if (v != version || IsDisposed) return;
                var (valor, pie) = ind.Formato(dt.Rows[0]);
                tarjetas[k].Mostrar(valor, pie);
            }
            catch (Exception ex)
            {
                if (v != version || IsDisposed) return;
                if (Errores.Clasificar(ex) == TipoError.PermisoDenegado) tarjetas[k].SinPermiso();
                else tarjetas[k].NoDisponible(Errores.Corto(ex));
            }
        });
        await Task.WhenAll(tareas);
    }

    private void CrearAccesos()
    {
        if (accesos.Controls.Count == Secciones.Count) return;
        accesos.Controls.Clear();
        foreach (var (nombre, icono) in Secciones)
        {
            var b = Ui.Boton(nombre, icono: icono);
            b.Margin = new Padding(0, 0, S(10), S(10));
            b.Click += (_, _) => Navegar?.Invoke(nombre);
            accesos.Controls.Add(b);
        }
    }
}

/// <summary>Tarjeta de un indicador: icono, título, valor grande y pie. Muestra un candado si no hay permiso.</summary>
[DesignerCategory("Code")]
internal sealed class TarjetaIndicador : Control
{
    private readonly string titulo, detalle, icono;
    private readonly Color color;
    private readonly ToolTip ayuda = new();
    private enum Estado { Cargando, Listo, SinPermiso, NoDisponible }
    private Estado estado = Estado.Cargando;
    private string valor = "", pie = "";
    private bool encima;

    public TarjetaIndicador(string titulo, string detalle, string icono, Color color)
    {
        (this.titulo, this.detalle, this.icono, this.color) = (titulo, detalle, icono, color);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        AccessibleName = titulo;
    }

    public void Cargando() { estado = Estado.Cargando; ayuda.SetToolTip(this, null); Invalidate(); }
    public void Mostrar(string v, string p) { (estado, valor, pie) = (Estado.Listo, v, p); AccessibleDescription = $"{v}. {p}"; Invalidate(); }
    public void SinPermiso() { estado = Estado.SinPermiso; AccessibleDescription = "Sin permiso para su rol"; Invalidate(); }
    public void NoDisponible(string error) { estado = Estado.NoDisponible; ayuda.SetToolTip(this, error); Invalidate(); }

    protected override void OnMouseEnter(EventArgs e) { encima = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { encima = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void Dispose(bool disposing) { if (disposing) ayuda.Dispose(); base.Dispose(disposing); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Ui.Fondo);
        var r = new Rectangle(0, 0, Width - 1, Height - S(3));
        using (var sombra = Ui.Redondeado(new Rectangle(r.X, r.Y + S(2), r.Width, r.Height), S(12)))
        using (var b = new SolidBrush(Color.FromArgb(encima ? 26 : 14, 70, 20, 20)))
            g.FillPath(b, sombra);
        using (var p = Ui.Redondeado(r, S(12)))
        {
            g.FillPath(Brushes.White, p);
            using var pen = new Pen(encima ? Color.FromArgb(0xD9, 0xC4, 0xC4) : Ui.Borde);
            g.DrawPath(pen, p);
        }

        var bloqueado = estado == Estado.SinPermiso;
        var tono = bloqueado ? Color.FromArgb(0x9A, 0x92, 0x90) : color;
        var c = new Rectangle(S(20), S(20), S(42), S(42));
        using (var b = new SolidBrush(Color.FromArgb(30, tono))) g.FillEllipse(b, c);
        using (var fi = Ui.Iconos(14f))
            TextRenderer.DrawText(g, bloqueado ? Ui.Icono.Candado : icono, fi, c, tono,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        var flags = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;
        int x = c.Right + S(14), ancho = Width - x - S(16);
        using (var f = new Font("Segoe UI Semibold", 10f))
            TextRenderer.DrawText(g, titulo, f, new Rectangle(x, S(19), ancho, S(22)), Ui.Texto, flags);
        using (var f = new Font("Segoe UI", 8.75f))
            TextRenderer.DrawText(g, detalle, f, new Rectangle(x, S(41), ancho, S(20)), Ui.TextoSuave, flags);

        var zona = new Rectangle(S(20), S(74), Width - S(40), S(34));
        switch (estado)
        {
            case Estado.Cargando:
                using (var b = new SolidBrush(Color.FromArgb(0xF1, 0xEE, 0xED)))
                using (var p = Ui.Redondeado(new Rectangle(zona.X, zona.Y + S(6), Math.Min(S(120), zona.Width), S(22)), S(6)))
                    g.FillPath(b, p);
                break;
            case Estado.Listo:
                using (var f = new Font("Segoe UI Semibold", 20f))
                    TextRenderer.DrawText(g, valor, f, zona, Ui.Texto, flags);
                using (var f = new Font("Segoe UI", 8.75f))
                    TextRenderer.DrawText(g, pie, f, new Rectangle(S(21), S(108), Width - S(40), S(20)), Ui.TextoSuave, flags);
                break;
            case Estado.SinPermiso:
                using (var f = new Font("Segoe UI Semibold", 11f))
                    TextRenderer.DrawText(g, "Sin permiso para su rol", f, zona, Color.FromArgb(0x8A, 0x82, 0x80), flags);
                break;
            case Estado.NoDisponible:
                using (var f = new Font("Segoe UI Semibold", 11f))
                    TextRenderer.DrawText(g, "No disponible", f, zona, Ui.Peligro, flags);
                using (var f = new Font("Segoe UI", 8.75f))
                    TextRenderer.DrawText(g, "Pase el mouse para ver el error", f,
                        new Rectangle(S(21), S(108), Width - S(40), S(20)), Ui.TextoSuave, flags);
                break;
        }
    }
}
