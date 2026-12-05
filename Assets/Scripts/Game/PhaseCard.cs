using UnityEngine;

namespace RioTubarao
{
    /// <summary>Cartao de uma fase na tela de escolha: miniatura clicavel, cadeado e estrelas.</summary>
    public class PhaseCard : MonoBehaviour
    {
        public int phase = 1;
        public UiButton button;
        public GameObject lockOverlay;
        public PixelText title;
        public SpriteRenderer[] stars;
        public Sprite starOn, starOff;

        public void Refresh(bool open, int earned)
        {
            button.enabled = open;
            lockOverlay.SetActive(!open);
            title.SetColor(open ? Pal.T1 : Pal.T2);
            for (int s = 0; s < stars.Length; s++) stars[s].sprite = s < earned ? starOn : starOff;
        }
    }
}
