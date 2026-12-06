using System.Collections.Generic;
using UnityEngine;
using TcgEngine.Client;
using TcgEngine.Server;

namespace TcgEngine
{
    /// <summary>
    /// Panel de debug EN PARTIDA (F12). Permite dar cartas de evento al jugador o al rival IA
    /// para probarlas sin depender del azar del robo.
    /// Solo existe en el Editor y en builds de desarrollo, y solo funciona en partidas locales (vs IA).
    /// Se crea solo por código al cargar la escena: no hay que añadirlo a ninguna escena.
    /// </summary>
    public class GameDebugPanel : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool visible = false;
        private Rect window_rect = new Rect(20, 20, 330, 640);
        private Vector2 scroll;
        private bool give_to_rival = false;
        private bool show_board = false; //false = lista de eventos, true = inspector de tablero
        private List<CardData> events = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindFirstObjectByType<GameDebugPanel>() != null)
                return;
            GameObject go = new GameObject("GameDebugPanel");
            go.AddComponent<GameDebugPanel>();
            DontDestroyOnLoad(go);
        }

        private bool InGame()
        {
            GameClient client = GameClient.Get();
            return client != null && client.IsReady() && client.GetGameData() != null;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F12) && InGame())
                visible = !visible;
            if (!InGame())
                visible = false;
        }

        void OnGUI()
        {
            if (!visible)
                return;
            window_rect = GUI.Window(9998, window_rect, DrawWindow, "🛠 DEBUG PARTIDA  [F12]");
        }

        private void LoadEvents()
        {
            events = new List<CardData>();
            foreach (CardData card in CardData.GetAll())
            {
                if (card != null && card.IsEvent())
                    events.Add(card);
            }
            events.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
        }

        private int GetRivalId(Game game, int my_id)
        {
            foreach (Player p in game.players)
            {
                if (p.player_id != my_id)
                    return p.player_id;
            }
            return my_id;
        }

        //Estado REAL (datos del juego) de cada carta del tablero + cuantos objetos visuales (BoardCard) tiene.
        //Sirve para detectar desajustes entre lo que se ve y lo que hay de verdad (cartas fantasma, marcos raros...).
        private string BuildBoardDump(Game game, int my_id)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (Player p in game.players)
            {
                sb.AppendLine(p.player_id == my_id ? "── TÚ ──" : "── RIVAL ──");
                foreach (Card c in p.cards_board)
                {
                    string title = c.CardData != null ? c.CardData.GetTitle() : "?";
                    string team = c.GetTeamId() ?? "-";
                    string over = string.IsNullOrEmpty(c.team_override) ? "" : $" (override:{c.team_override})";

                    int visuals = 0;
                    int visuals_dead = 0;
                    foreach (BoardCard bc in BoardCard.GetAll())
                    {
                        if (bc != null && bc.GetCardUID() == c.uid)
                        {
                            visuals++;
                            if (bc.IsDead())
                                visuals_dead++;
                        }
                    }

                    string status = "";
                    foreach (CardStatus s in c.GetAllStatus())
                        status += $"{s.type}({s.value}) ";

                    sb.AppendLine($"[{c.slot.x},{c.slot.y}] id={c.card_id} {title}  team={team}{over}");
                    sb.AppendLine($"    atq={c.GetAttack()}  vida={c.GetHP()}/{c.GetHPMax()}  daño={c.damage}  revelada={c.revealed}");
                    sb.AppendLine($"    estados: {(status.Length > 0 ? status : "-")}");
                    sb.AppendLine($"    visuales={visuals} (muertos={visuals_dead})  uid={c.uid}");
                }
            }

            //BoardCards visuales que NO corresponden a ninguna carta viva del tablero (posibles fantasmas)
            foreach (BoardCard bc in BoardCard.GetAll())
            {
                if (bc != null && game.GetBoardCard(bc.GetCardUID()) == null)
                    sb.AppendLine($"!! Visual SIN carta en tablero: uid={bc.GetCardUID()} muerto={bc.IsDead()}");
            }
            return sb.ToString();
        }

        private void DrawBoardInspector(Game game, int my_id)
        {
            string dump = BuildBoardDump(game, my_id);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label(dump);
            GUILayout.EndScrollView();
            if (GUILayout.Button("Volcar a la consola"))
                Debug.Log("[DebugPanel] Estado del tablero:\n" + dump);
        }

        private void DrawWindow(int id)
        {
            GameClient client = GameClient.Get();
            Game game = client.GetGameData();
            int my_id = client.GetPlayerID();
            int rival_id = GetRivalId(game, my_id);
            Player me = game.GetPlayer(my_id);
            Player rival = game.GetPlayer(rival_id);

            if (events == null)
                LoadEvents();

            GUILayout.Space(6);
            GUILayout.Label($"Mano de eventos:  tú {me?.cards_event_hand.Count ?? 0}   |   rival {rival?.cards_event_hand.Count ?? 0}");
            GUILayout.Space(4);

            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(!show_board, "Eventos", "Button"))
                show_board = false;
            if (GUILayout.Toggle(show_board, "Inspector de tablero", "Button"))
                show_board = true;
            GUILayout.EndHorizontal();
            GUILayout.Space(4);

            if (show_board)
            {
                DrawBoardInspector(game, my_id);
                GUILayout.Space(6);
                if (GUILayout.Button("Cerrar"))
                    visible = false;
                GUI.DragWindow();
                return;
            }

            GUILayout.Label("Dar la carta a:");
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(!give_to_rival, "Yo", "Button"))
                give_to_rival = false;
            if (GUILayout.Toggle(give_to_rival, "Rival IA", "Button"))
                give_to_rival = true;
            GUILayout.EndHorizontal();

            GameServer server = GameServer.DebugCurrent;
            if (server == null)
            {
                GUILayout.Space(6);
                GUILayout.Label("Solo disponible en partidas locales (vs IA).");
            }

            GUILayout.Space(6);
            GUILayout.Label("── Cartas de evento (clic = dar) ──");

            scroll = GUILayout.BeginScrollView(scroll);
            foreach (CardData card in events)
            {
                GUI.enabled = server != null;
                if (GUILayout.Button($"{card.id}  {card.GetTitle()}"))
                    server.DebugGiveEvent(give_to_rival ? rival_id : my_id, card.id);
            }
            GUI.enabled = true;
            GUILayout.EndScrollView();

            GUILayout.Space(6);
            if (GUILayout.Button("Cerrar"))
                visible = false;

            GUI.DragWindow();
        }
#endif
    }
}
