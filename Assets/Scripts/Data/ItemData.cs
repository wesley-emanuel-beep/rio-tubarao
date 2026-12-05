using UnityEngine;

namespace RioTubarao
{
    public enum Bin { Reciclavel = 0, Organico = 1, Rejeito = 2, Pier = 3 }

    /// <summary>Tipo de lixo: sprites, lixeira certa e frase do aviso.</summary>
    [CreateAssetMenu(menuName = "Rio Tubarão/Item", fileName = "Item")]
    public class ItemData : ScriptableObject
    {
        public string id = "garrafa_pet";
        public string displayName = "GARRAFA PET";
        public Bin bin = Bin.Reciclavel;
        [TextArea] public string phrase = "RECICLAR EVITA PLÁSTICO NO RIO.";
        [Tooltip("Fase em que o item aparece pela primeira vez (sai mais vezes nela).")]
        public int firstPhase = 1;
        [Header("Sprites")]
        public Sprite icon;
        public Sprite[] floating;
        [Header("Item secreto")]
        [Tooltip("Aviso ao recolher; preenchido so no item secreto.")]
        public string secretTitle;
        public string secretLine;
        public int secretBonus;

        public static string BinName(Bin b) =>
            b == Bin.Reciclavel ? "RECICLÁVEL" : b == Bin.Organico ? "ORGÂNICO" : b == Bin.Rejeito ? "REJEITO" : "PÍER";

        public static Color BinColor(Bin b) =>
            b == Bin.Reciclavel ? Pal.Blue : b == Bin.Organico ? Pal.Green : b == Bin.Rejeito ? Pal.Grey : Pal.Gold;
    }
}
