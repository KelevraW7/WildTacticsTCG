using UnityEngine;

namespace TcgEngine
{
#if UNITY_EDITOR
    /// <summary>
    /// Herramienta de prueba de FX. Ponla en un GameObject vacío en la escena de juego.
    /// Space = lanzar FX actual | ← → = cambiar FX | Delete = destruir todos los activos
    /// Solo activa en el Editor.
    /// </summary>
    public class FXTester : MonoBehaviour
    {
        [Header("FX a probar")]
        public GameObject[] fx_prefabs;

        [Header("Configuración")]
        public float auto_destroy_seconds = 4f;
        public KeyCode key_fire   = KeyCode.Space;
        public KeyCode key_prev   = KeyCode.LeftArrow;
        public KeyCode key_next   = KeyCode.RightArrow;
        public KeyCode key_clear  = KeyCode.Delete;

        private int current_index = 0;

        private void Update()
        {
            if (fx_prefabs == null || fx_prefabs.Length == 0)
                return;

            if (Input.GetKeyDown(key_prev))
            {
                current_index = (current_index - 1 + fx_prefabs.Length) % fx_prefabs.Length;
                Debug.Log($"[FXTester] Seleccionado: {GetCurrentName()} ({current_index + 1}/{fx_prefabs.Length})");
            }

            if (Input.GetKeyDown(key_next))
            {
                current_index = (current_index + 1) % fx_prefabs.Length;
                Debug.Log($"[FXTester] Seleccionado: {GetCurrentName()} ({current_index + 1}/{fx_prefabs.Length})");
            }

            if (Input.GetKeyDown(key_fire))
                Fire();

            if (Input.GetKeyDown(key_clear))
            {
                foreach (Transform child in transform)
                    Destroy(child.gameObject);
                Debug.Log("[FXTester] FX limpiados.");
            }
        }

        private void Fire()
        {
            GameObject prefab = fx_prefabs[current_index];
            if (prefab == null)
            {
                Debug.LogWarning("[FXTester] El prefab actual es null.");
                return;
            }

            GameObject instance = Instantiate(prefab, transform.position, Quaternion.identity, transform);

            foreach (ParticleSystemRenderer r in instance.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                r.sortingOrder = 9999;
            }

            Debug.Log($"[FXTester] Lanzado: {prefab.name}");

            if (auto_destroy_seconds > 0f)
                Destroy(instance, auto_destroy_seconds);
        }

        private string GetCurrentName()
        {
            var p = fx_prefabs[current_index];
            return p != null ? p.name : "(null)";
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.3f);

            if (fx_prefabs != null && fx_prefabs.Length > 0)
            {
#if UNITY_EDITOR
                UnityEditor.Handles.Label(
                    transform.position + Vector3.up * 0.5f,
                    $"FXTester [{current_index + 1}/{fx_prefabs.Length}]: {GetCurrentName()}"
                );
#endif
            }
        }
    }
#endif
}
