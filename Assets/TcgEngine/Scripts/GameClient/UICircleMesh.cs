using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine.Client
{
    /// <summary>
    /// Recorta un Graphic (Image) en forma de circulo reconstruyendo su malla.
    /// No usa stencil, asi que no choca con SpriteMask ni con Mask de UI.
    /// </summary>

    [RequireComponent(typeof(Graphic))]
    public class UICircleMesh : BaseMeshEffect
    {
        public int segments = 40;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount < 3 || segments < 3)
                return;

            UIVertex v = new UIVertex();
            UIVertex template = new UIVertex();
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            // UV en cada extremo de la malla (el UV es lineal respecto a la posicion)
            float u_at_minx = 0f, u_at_maxx = 0f, v_at_miny = 0f, v_at_maxy = 0f;

            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                if (i == 0)
                    template = v;
                if (v.position.x < min.x) { min.x = v.position.x; u_at_minx = v.uv0.x; }
                if (v.position.x > max.x) { max.x = v.position.x; u_at_maxx = v.uv0.x; }
                if (v.position.y < min.y) { min.y = v.position.y; v_at_miny = v.uv0.y; }
                if (v.position.y > max.y) { max.y = v.position.y; v_at_maxy = v.uv0.y; }
            }

            Vector2 size = max - min;
            if (size.x <= 0.0001f || size.y <= 0.0001f)
                return;

            Vector2 center = (min + max) * 0.5f;
            float radius = Mathf.Min(size.x, size.y) * 0.5f;

            vh.Clear();

            //Centro
            AddVertex(vh, template, center, center, min, size, u_at_minx, u_at_maxx, v_at_miny, v_at_maxy);

            //Anillo
            for (int i = 0; i <= segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI * 2f;
                Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                AddVertex(vh, template, pos, center, min, size, u_at_minx, u_at_maxx, v_at_miny, v_at_maxy);
            }

            for (int i = 1; i <= segments; i++)
            {
                vh.AddTriangle(0, i, i + 1);
            }
        }

        private void AddVertex(VertexHelper vh, UIVertex template, Vector2 pos, Vector2 center, Vector2 min, Vector2 size,
            float u_min, float u_max, float v_min, float v_max)
        {
            UIVertex vert = template;
            vert.position = new Vector3(pos.x, pos.y, template.position.z);
            float tx = (pos.x - min.x) / size.x;
            float ty = (pos.y - min.y) / size.y;
            vert.uv0 = new Vector4(Mathf.Lerp(u_min, u_max, tx), Mathf.Lerp(v_min, v_max, ty), 0f, 0f);
            vh.AddVert(vert);
        }
    }
}
