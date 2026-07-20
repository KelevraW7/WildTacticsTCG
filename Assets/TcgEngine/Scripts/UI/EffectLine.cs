using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine.UI
{
    public class EffectLine : MonoBehaviour
    {
        public Image source_icon;
        public Text  title_text;
        public Text  desc_text;

        private float timer = 0f;

        void Start()
        {
            gameObject.SetActive(false);
        }

        void Update()
        {
            timer += Time.deltaTime;
        }

        public void SetLine(ActiveEffect effect)
        {
            if (source_icon != null)
            {
                source_icon.sprite         = effect.source?.art_full;
                source_icon.enabled        = effect.source?.art_full != null;
                source_icon.preserveAspect = true;
            }
            if (title_text != null)
                title_text.text = effect.source?.title ?? "";
            if (desc_text != null)
                desc_text.text = effect.label;

            gameObject.SetActive(true);
            timer = 0f;
        }

        public void Hide()
        {
            if (timer > 0.05f)
                gameObject.SetActive(false);
        }
    }
}
