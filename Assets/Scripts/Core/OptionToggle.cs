using UnityEngine;

namespace RioTubarao
{
    /// <summary>Caixa de marcar da tela de Opcoes.</summary>
    public class OptionToggle : MonoBehaviour
    {
        public enum Setting { SemPressao, Som, TelaCheia }

        public Setting setting;
        public SpriteRenderer box;
        public Sprite on, off;

        void OnEnable() => Refresh();

        public void Toggle()
        {
            Set(!Get());
            Refresh();
        }

        bool Get()
        {
            switch (setting)
            {
                case Setting.SemPressao: return PlayerPrefs.GetInt("relax", 0) == 1;
                case Setting.Som: return !Sfx.Muted;
                default: return Screen.fullScreen;
            }
        }

        void Set(bool v)
        {
            switch (setting)
            {
                case Setting.SemPressao: PlayerPrefs.SetInt("relax", v ? 1 : 0); break;
                case Setting.Som: Sfx.Muted = !v; break;
                default: Screen.fullScreen = v; break;
            }
        }

        void Refresh()
        {
            if (box != null) box.sprite = Get() ? on : off;
        }
    }
}
