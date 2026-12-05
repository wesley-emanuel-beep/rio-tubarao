using UnityEngine;

namespace RioTubarao
{
    /// <summary>
    /// Coordenadas da tela 320x180 (origem no canto superior esquerdo, y para baixo).
    /// 1 px = 1/16 de unidade.
    /// </summary>
    public static class Px
    {
        public const float PPU = 16f;
        public const int W = 320, H = 180;

        public static Vector3 ToWorld(float x, float y, float z = 0f) =>
            new Vector3((x - 160f) / PPU, (90f - y) / PPU, z);

        public static Vector2 FromWorld(Vector3 w) => new Vector2(w.x * PPU + 160f, 90f - w.y * PPU);

        /// <summary>Posicao (px) do transform na tela.</summary>
        public static Vector2 Of(Transform t) => FromWorld(t.position);

        /// <summary>Move o transform para (x, y) px, arredondado para o grid de pixels.</summary>
        public static void Place(Transform t, float x, float y) =>
            t.position = ToWorld(Mathf.Round(x), Mathf.Round(y), t.position.z);

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }

    /// <summary>Paleta da interface.</summary>
    public static class Pal
    {
        public static readonly Color Out = Px.Hex("#08111b");
        public static readonly Color T1 = Px.Hex("#f2e9cf");
        public static readonly Color T2 = Px.Hex("#93adb7");
        public static readonly Color Gold = Px.Hex("#fff08c");
        public static readonly Color Blue = Px.Hex("#a4cbff");
        public static readonly Color Green = Px.Hex("#c6de6e");
        public static readonly Color Grey = Px.Hex("#c2c9d2");
        public static readonly Color Red = Px.Hex("#ec7461");
        public static readonly Color Orange = Px.Hex("#ffb45a");
    }
}
