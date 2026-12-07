using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine.UI
{
    /// <summary>
    /// Ventana para elegir avatar o dorso con el aspecto del kit WildTactics.
    /// Solo enseña las casillas que tienen contenido, al mayor tamaño que quepa,
    /// y marca en dorado la que está equipada.
    /// </summary>
    public class PickerWindow
    {
        private const float GAP = 22f;

        private readonly Vector2 area_pos;
        private readonly Vector2 area_size;
        private readonly float aspect;      //Ancho / alto de cada casilla
        private readonly float max_height;
        private readonly List<Image> borders = new List<Image>();
        private readonly List<Image> backs = new List<Image>();

        public PickerWindow(Transform window, string title, Vector2 size, Vector2 area_pos, Vector2 area_size, float aspect, float max_height)
        {
            this.area_pos = area_pos;
            this.area_size = area_size;
            this.aspect = aspect;
            this.max_height = max_height;

            ShopStyle style = ShopStyle.Get();
            ShopStyle.Place(window, new Vector2(0f, -45f), size);

            Image old_box = window.GetComponent<Image>();
            if (old_box != null)
                old_box.enabled = false;

            //Fondo oscurecido: pulsar fuera sigue cerrando la ventana
            int frame_index = 0;
            Transform close_area = window.Find("CloseArea");
            if (close_area != null)
            {
                ShopStyle.Place(close_area, new Vector2(0f, 45f), new Vector2(2600f, 1600f));
                Image dim = close_area.GetComponent<Image>();
                dim.sprite = null;
                dim.color = ShopStyle.Dim;
                Button button = close_area.GetComponent<Button>();
                if (button != null)
                    button.transition = Selectable.Transition.None;
                frame_index = close_area.GetSiblingIndex() + 1;
            }

            Image frame = ShopStyle.CreateImage("Frame", window, Vector2.zero, size, style.panel_frame);
            frame.transform.SetSiblingIndex(frame_index);

            Transform old_title = window.Find("Text");
            if (old_title != null)
                old_title.gameObject.SetActive(false);

            Text text = ShopStyle.CreateText("Title", window, new Vector2(0f, size.y * 0.5f - 60f), new Vector2(size.x - 160f, 70f), style.title_font, 38, ShopStyle.Gold, FontStyle.Bold);
            text.text = title;

            Transform close = window.Find("Close");
            style.SkinCloseButton(close, 52f);
            if (close != null)
                close.GetComponent<RectTransform>().anchoredPosition = new Vector2(-55f, -60f);
        }

        /// <summary>
        /// Coloca las primeras "count" casillas centradas y oculta el resto
        /// </summary>
        public void Layout(IReadOnlyList<Component> slots, int count, int selected)
        {
            int columns = 1;
            float height = 0f;
            for (int c = 1; c <= count; c++)
            {
                int r = (count + c - 1) / c;
                float h = Mathf.Min((area_size.y - (r - 1) * GAP) / r, (area_size.x - (c - 1) * GAP) / c / aspect, max_height);
                if (h >= height)
                {
                    height = h;
                    columns = c;
                }
            }

            int rows = (count + columns - 1) / columns;
            float width = height * aspect;
            float total_height = rows * height + (rows - 1) * GAP;

            Transform list = slots.Count > 0 ? slots[0].transform.parent : null;
            if (list == null)
                return;

            Image list_back = list.GetComponent<Image>();
            if (list_back != null)
                list_back.enabled = false;

            for (int i = 0; i < slots.Count; i++)
            {
                bool used = i < count;
                slots[i].gameObject.SetActive(used);
                if (i < borders.Count)
                {
                    borders[i].gameObject.SetActive(used);
                    backs[i].gameObject.SetActive(used);
                }

                if (!used)
                    continue;

                int row = i / columns;
                int in_row = Mathf.Min(columns, count - row * columns);
                float x = area_pos.x + (i % columns - (in_row - 1) * 0.5f) * (width + GAP);
                float y = area_pos.y + total_height * 0.5f - height * 0.5f - row * (height + GAP);
                Vector2 pos = new Vector2(x, y);

                ShopStyle.Place(slots[i].transform, pos, new Vector2(width, height));

                //Marco detrás de la casilla (los bloqueados son semitransparentes: llevan fondo oscuro)
                if (i >= borders.Count)
                    AddBorder(list);

                float thickness = i == selected ? 7f : 3f;
                borders[i].color = i == selected ? ShopStyle.Gold : ShopStyle.Bronze;
                ShopStyle.Place(borders[i].transform, pos, new Vector2(width + thickness * 2f, height + thickness * 2f));
                ShopStyle.Place(backs[i].transform, pos, new Vector2(width, height));
            }
        }

        private void AddBorder(Transform list)
        {
            Image back = ShopStyle.CreateImage("SlotBack", list, Vector2.zero, Vector2.zero, null);
            back.color = new Color(0.06f, 0.05f, 0.04f);
            back.raycastTarget = false;
            back.transform.SetAsFirstSibling();

            Image border = ShopStyle.CreateImage("SlotBorder", list, Vector2.zero, Vector2.zero, null);
            border.raycastTarget = false;
            border.transform.SetAsFirstSibling();

            backs.Add(back);
            borders.Add(border);
        }
    }
}
