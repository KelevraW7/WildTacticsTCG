using UnityEngine;
using System.IO;
using TcgEngine.Client;

namespace TcgEngine
{
    /// <summary>
    /// Panel de debug para testing. Solo visible en el Editor y builds de desarrollo.
    /// Pulsa F12 para abrir/cerrar.
    /// Añade este script a cualquier GameObject en la escena del menú.
    /// </summary>
    public class DebugPanel : MonoBehaviour
    {
        private bool   visible      = false;
        private Rect   window_rect  = new Rect(20, 20, 260, 1020);
        private string debug_card_id = "";

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F12))
                visible = !visible;
        }

        void OnGUI()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!visible) return;
            window_rect = GUI.Window(9999, window_rect, DrawWindow, "🛠 DEBUG PANEL  [F12]");
#endif
        }

        private void DrawWindow(int id)
        {
            GUILayout.Space(8);

            // ── Info actual ───────────────────────────────────────────────────
            var udata = Authenticator.Get()?.UserData;
            string user  = Authenticator.Get()?.Username ?? "—";
            string coins = udata != null ? udata.coins.ToString() : "—";
            string xp    = udata != null ? $"{udata.xp} XP (Nv.{udata.GetLevel()})" : "—";

            GUILayout.Label($"Usuario:  {user}");
            GUILayout.Label($"Wildcoins: {coins} WC");
            GUILayout.Label($"XP: {xp}");
            GUILayout.Space(10);

            // ── Wildcoins ─────────────────────────────────────────────────────
            GUILayout.Label("── Wildcoins ──────────────────");

            if (GUILayout.Button("Reset coins → 0"))
                SetCoins(0);

            if (GUILayout.Button("+100 wildcoins"))
                AddCoins(100);

            if (GUILayout.Button("+1.000 wildcoins"))
                AddCoins(1000);

            if (GUILayout.Button("+10.000 wildcoins"))
                AddCoins(10000);

            GUILayout.Space(10);

            // ── XP ────────────────────────────────────────────────────────────
            GUILayout.Label("── Experiencia ────────────────");

            if (GUILayout.Button("Reset XP → 0"))
                SetXP(0);

            if (GUILayout.Button("+100 XP"))
                AddXP(100);

            if (GUILayout.Button("+500 XP"))
                AddXP(500);

            if (GUILayout.Button("+1.000 XP"))
                AddXP(1000);

            GUILayout.Space(10);

            // ── Colección ─────────────────────────────────────────────────────
            GUILayout.Label("── Colección ──────────────────");

            if (GUILayout.Button("Desbloquear TODAS las cartas"))
                UnlockAll();

            GUILayout.Space(6);

            // ── Carta individual ──────────────────────────────────────────────
            GUILayout.Label("── Carta individual ───────────");

            GUILayout.BeginHorizontal();
            GUILayout.Label("ID carta:", GUILayout.Width(62));
            debug_card_id = GUILayout.TextField(debug_card_id, 6, GUILayout.Width(60));
            GUILayout.EndHorizontal();

            if (udata != null && !string.IsNullOrEmpty(debug_card_id))
            {
                string dv = VariantData.GetDefault()?.id ?? "";
                int dqty = udata.GetCardQuantity(debug_card_id, dv, true);
                GUILayout.Label($"Cantidad actual: {dqty}");
            }
            else
            {
                GUILayout.Label("Cantidad actual: —");
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1 copia"))  AddOneCard();
            if (GUILayout.Button("-1 copia"))  RemoveOneCard();
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // ── Maestría ──────────────────────────────────────────────────────
            GUILayout.Label("── XP Maestría (carta ID arriba) ──");

            if (udata != null && !string.IsNullOrEmpty(debug_card_id))
            {
                float mxp  = udata.GetMasteryXp(debug_card_id);
                int   mlvl = udata.GetMasteryLevel(debug_card_id);
                GUILayout.Label($"Maestría: Nv.{mlvl} / {mxp:F0} XP");
            }
            else
            {
                GUILayout.Label("Maestría: — (introduce ID)");
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+10 XP"))  AddMasteryXp(10f);
            if (GUILayout.Button("+25 XP"))  AddMasteryXp(25f);
            if (GUILayout.Button("+50 XP"))  AddMasteryXp(50f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1 nivel")) AddMasteryXp(100f);
            if (GUILayout.Button("+5 niveles")) AddMasteryXp(500f);
            if (GUILayout.Button("Reset"))   ResetMastery();
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // ── Cuenta ────────────────────────────────────────────────────────
            GUILayout.Label("── Cuenta ─────────────────────");

            if (GUILayout.Button("Reset cuenta completa"))
                ResetAccount();

            GUILayout.Space(8);

            // ── Cerrar ────────────────────────────────────────────────────────
            if (GUILayout.Button("Cerrar"))
                visible = false;

            GUI.DragWindow();
        }

        // ── Acciones ──────────────────────────────────────────────────────────

        private async void SetCoins(int amount)
        {
            var udata = Authenticator.Get()?.UserData;
            if (udata == null) { Debug.LogWarning("[Debug] No hay UserData cargado."); return; }
            udata.coins = amount;
            await Authenticator.Get().SaveUserData();
            Debug.Log($"[Debug] Coins → {amount}");
        }

        private async void AddCoins(int amount)
        {
            var udata = Authenticator.Get()?.UserData;
            if (udata == null) { Debug.LogWarning("[Debug] No hay UserData cargado."); return; }
            udata.coins = Mathf.Max(0, udata.coins + amount);
            await Authenticator.Get().SaveUserData();
            Debug.Log($"[Debug] +{amount} coins → total {udata.coins}");
        }

        private async void SetXP(int amount)
        {
            var udata = Authenticator.Get()?.UserData;
            if (udata == null) { Debug.LogWarning("[Debug] No hay UserData cargado."); return; }
            udata.xp = amount;
            await Authenticator.Get().SaveUserData();
            Debug.Log($"[Debug] XP → {amount}");
        }

        private async void AddXP(int amount)
        {
            var udata = Authenticator.Get()?.UserData;
            if (udata == null) { Debug.LogWarning("[Debug] No hay UserData cargado."); return; }
            udata.xp = Mathf.Max(0, udata.xp + amount);
            await Authenticator.Get().SaveUserData();
            Debug.Log($"[Debug] +{amount} XP → total {udata.xp} (Nv.{udata.GetLevel()})");
        }

        private async void UnlockAll()
        {
            var udata = Authenticator.Get()?.UserData;
            if (udata == null) { Debug.LogWarning("[Debug] No hay UserData cargado."); return; }
            await StarterManager.UnlockAll(udata);
            Debug.Log("[Debug] Todas las cartas desbloqueadas.");
        }

        private async void AddOneCard()
        {
            var udata = Authenticator.Get()?.UserData;
            if (udata == null || string.IsNullOrEmpty(debug_card_id))
            { Debug.LogWarning("[Debug] ID vacío o UserData no cargado."); return; }

            string variant = VariantData.GetDefault()?.id ?? "";
            udata.AddCard(debug_card_id, variant, 1);
            await Authenticator.Get().SaveUserData();
            int qty = udata.GetCardQuantity(debug_card_id, variant, true);
            Debug.Log($"[Debug] +1 copia carta '{debug_card_id}' → cantidad: {qty}");
        }

        private async void RemoveOneCard()
        {
            var udata = Authenticator.Get()?.UserData;
            if (udata == null || string.IsNullOrEmpty(debug_card_id))
            { Debug.LogWarning("[Debug] ID vacío o UserData no cargado."); return; }

            string variant = VariantData.GetDefault()?.id ?? "";
            udata.RemoveCard(debug_card_id, variant, 1);
            await Authenticator.Get().SaveUserData();
            int qty = udata.GetCardQuantity(debug_card_id, variant, true);
            Debug.Log($"[Debug] -1 copia carta '{debug_card_id}' → cantidad: {qty}");
        }

        private async void AddMasteryXp(float amount)
        {
            var udata = Authenticator.Get()?.UserData;
            if (udata == null || string.IsNullOrEmpty(debug_card_id))
            { Debug.LogWarning("[Debug] ID vacío o UserData no cargado."); return; }

            udata.AddMasteryXp(debug_card_id, amount);
            await Authenticator.Get().SaveUserData();
            Debug.Log($"[Debug] +{amount} XP maestría '{debug_card_id}' → Nv.{udata.GetMasteryLevel(debug_card_id)} / {udata.GetMasteryXp(debug_card_id):F0} XP");
        }

        private async void ResetMastery()
        {
            var udata = Authenticator.Get()?.UserData;
            if (udata == null || string.IsNullOrEmpty(debug_card_id))
            { Debug.LogWarning("[Debug] ID vacío o UserData no cargado."); return; }

            // AddMasteryXp con valor negativo suficiente para llegar a 0
            float current = udata.GetMasteryXp(debug_card_id);
            if (current > 0f) udata.AddMasteryXp(debug_card_id, -current);
            await Authenticator.Get().SaveUserData();
            Debug.Log($"[Debug] Reset maestría '{debug_card_id}' → 0 XP");
        }

        private void ResetAccount()
        {
            string username = Authenticator.Get()?.Username;
            if (string.IsNullOrEmpty(username)) { Debug.LogWarning("[Debug] No hay usuario activo."); return; }

            string file     = username + ".user";
            string fullpath = Application.persistentDataPath + "/" + file;

            if (File.Exists(fullpath))
            {
                File.Delete(fullpath);
                Debug.Log($"[Debug] Cuenta '{username}' reseteada. Reinicia el juego para aplicar.");
            }
            else
            {
                Debug.Log($"[Debug] No se encontró archivo para '{username}'.");
            }
        }
    }
}
