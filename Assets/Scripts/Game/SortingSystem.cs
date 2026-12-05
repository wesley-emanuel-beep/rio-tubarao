using System.Collections.Generic;

namespace RioTubarao
{
    /// <summary>Fila de ate 3 itens; o primeiro vai para a lixeira escolhida. Combo a partir de 5 acertos.</summary>
    public class SortingSystem
    {
        public const int Max = 3;
        public readonly List<ItemData> queue = new List<ItemData>();
        public int combo;
        public int correct, wrong;

        public bool CanTake => queue.Count < Max;
        public ItemData First => queue.Count > 0 ? queue[0] : null;

        public void Take(ItemData d) => queue.Add(d);

        /// <summary>Retorna null se a fila esta vazia; senao (item, acertou).</summary>
        public (ItemData item, bool ok, int points)? Sort(Bin bin)
        {
            if (queue.Count == 0) return null;
            var it = queue[0];
            queue.RemoveAt(0);
            if (it.bin == bin)
            {
                combo++;
                correct++;
                return (it, true, combo >= 5 ? 100 : 50);
            }
            combo = 0;
            wrong++;
            queue.Add(it); // volta para o fim da fila
            return (it, false, 0);
        }
    }
}
