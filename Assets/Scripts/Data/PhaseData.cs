using UnityEngine;

namespace RioTubarao
{
    /// <summary>Fase: cenario, objetivo, duracao e ritmo do lixo.</summary>
    [CreateAssetMenu(menuName = "Rio Tubarão/Fase", fileName = "Fase")]
    public class PhaseData : ScriptableObject
    {
        public int index = 1;
        public string title = "MARGEM";
        public Sprite banks;
        public bool urban;
        public bool rain;
        public float duration = 480;
        [Header("Objetivo")]
        public int sortGoal = 15;
        public int rescueGoal = 2;
        public int waveGoal;
        public int minHealthAtEnd;
        [Header("Lixo")]
        public ItemData[] items;
        public float spawnInterval = 6f;
        public int maxFloating = 6;
        public float current = 6f;
        public bool bueiros;
        public float bueiroInterval = 30f;
        public float[] waveTimes = new float[0];
        public int waveSize = 5;
        [Tooltip("Item rebocado ate o pier em cada onda (o pneu). Vazio = sem reboque.")]
        public ItemData tire;
        [Header("Peixes")]
        public float firstRescueAt = 25f;
        public float rescueInterval = 40f;
        public int maxTrapped = 1;
        [Header("Gatilhos por lixo recolhido (0 = desligado)")]
        [Tooltip("A cada N lixos recolhidos, um peixe fica preso na hora.")]
        public int rescueEveryCollected = 6;
        [Tooltip("A cada N lixos recolhidos, a proxima onda vem na hora; sem ondas na fase, desce uma rajada de lixo.")]
        public int surgeEveryCollected = 8;
        public int surgeSize = 4;
        [TextArea] public string lesson = "SEPARAR O LIXO EM CASA EVITA QUE ELE CHEGUE AO RIO.";

        public string Objective()
        {
            var s = "";
            if (sortGoal > 0) s += "SEPARE " + sortGoal + " ITENS";
            if (waveGoal > 0) s += "PASSE POR " + waveGoal + " ONDAS DE LIXO";
            if (rescueGoal > 0) s += " E SALVE " + rescueGoal + " PEIXES";
            if (minHealthAtEnd > 0) s += " COM SAÚDE ACIMA DE " + minHealthAtEnd;
            return s;
        }
    }
}
