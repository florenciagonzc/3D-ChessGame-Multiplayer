using System.Collections.Generic;
using UnityEngine;
using Mirror;

// ─────────────────────────────────────────────────────────────────────────────
// ChessNetworkManager
//
// Responsabilidades:
//   1. Limitar la partida a exactamente 2 jugadores.
//   2. Asignar color (blancas / negras) a cada jugador al conectar.
//   3. Notificar al BoardManager qué color es local en cada cliente.
//
// SETUP EN UNITY:
//   - Crear un GameObject "NetworkManager" en la escena de juego.
//   - Agregar este script + NetworkManagerHUD (opcional, para pruebas rápidas).
//   - En playerPrefab: un prefab con NetworkIdentity + ChessPlayer.
//   - En offlineScene / onlineScene: configurar según tu proyecto.
// ─────────────────────────────────────────────────────────────────────────────

public class ChessNetworkManager : NetworkManager
{
    // Máximo 2 jugadores
    public override void Awake()
    {
        base.Awake();
        maxConnections = 2;
    }
    // Lista de conexiones activas en el servidor (para saber cuántos hay)
    private readonly List<NetworkConnectionToClient> players = new();

    // ─────────────────────────────────────────────────────────────────────────
    // SERVIDOR
    // ─────────────────────────────────────────────────────────────────────────

    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        if (players.Count >= 2)
        {
            conn.Disconnect();
            return;
        }

        bool isWhite = (players.Count == 0);
        players.Add(conn);

        GameObject playerObj = Instantiate(playerPrefab);
        ChessPlayer cp = playerObj.GetComponent<ChessPlayer>();
        if (cp != null)
            cp.isWhite = isWhite;

        NetworkServer.AddPlayerForConnection(conn, playerObj);

        Debug.Log($"[Server] Jugador {players.Count} conectado — {(isWhite ? "Blancas" : "Negras")}");

        if (players.Count == 2)
        {
            BoardManager.Instance?.RpcStartGame();
            // Enviar estado actual del tablero al cliente nuevo
            BoardManager.Instance?.ServerSyncBoardToClient(conn);
        }
    }

    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        players.Remove(conn);
        base.OnServerDisconnect(conn);
        Debug.Log("[Server] Jugador desconectado.");
    }

    public override void OnStopServer()
    {
        players.Clear();
        base.OnStopServer();
    }
}


// ─────────────────────────────────────────────────────────────────────────────
// ChessPlayer
//
// Objeto de red por jugador. Su única responsabilidad es transportar
// el color asignado y comunicárselo al BoardManager del cliente local.
// ─────────────────────────────────────────────────────────────────────────────


// ─────────────────────────────────────────────────────────────────────────────
// Extensión de BoardManager – RpcStartGame
// (se agrega aquí para no fragmentar el archivo BoardManager.cs)
//
// Como C# no permite extension methods en MonoBehaviour de forma limpia,
// lo más simple es agregar el método directamente en BoardManager.
// Descomentá esta sección y pegá el método en BoardManager.cs si preferís
// tenerlo todo junto, o dejalo acá como referencia.
// ─────────────────────────────────────────────────────────────────────────────

/*
    // Dentro de BoardManager:

    [ClientRpc]
    public void RpcStartGame()
    {
        Debug.Log("[Client] ¡Partida iniciada! Turno: Blancas");
        // Aquí podés activar la UI de "esperando oponente" → "¡a jugar!"
    }
*/