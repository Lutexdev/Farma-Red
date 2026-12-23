namespace FarmaRedApp.Formularios;

/// <summary>Convierte medidas de 96 ppp a la escala de la pantalla (125 %, 150 %...).</summary>
internal static class Escala
{
    private static readonly float Factor = Calcular();
    private static float Calcular() { using var g = Graphics.FromHwnd(IntPtr.Zero); return g.DpiX / 96f; }
    public static int S(int px) => (int)Math.Round(px * Factor);
}
