using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

public class PhotonManager : NetworkBehaviour, INetworkRunnerCallbacks
{
    [SerializeField] public NetworkRunner runner;
    [SerializeField] NetworkSceneManagerDefault sceneManager;
    [SerializeField] private NetworkPrefabRef prefabPlayer;
    [SerializeField] private GameObject canvas;
    [SerializeField] private GameObject panelPuntuacion;
    [SerializeField] private GameObject cameraExtra;

    public List<PlayerRef> orderedPlayers = new List<PlayerRef>(); // Lista ordenada de jugadores para asignar nombres y puntajes de forma consistente

    [Header("Game Objects")]
    [SerializeField] private GameObject enemigos;

    Dictionary<PlayerRef, NetworkObject> players = new Dictionary<PlayerRef, NetworkObject>();
    public List<SessionInfo> avaibleSessions = new List<SessionInfo>();
    public event Action onSessionListUpdated;
    public static PhotonManager _PhotonManager;

    private string _sessionName;
    private int _maxPlayers = 4;

    private void Awake()
    {
        if (_PhotonManager == null) _PhotonManager = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        runner.AddCallbacks(this);
        if (enemigos != null) enemigos.SetActive(false);
    }

    public async void JoinLobby()
    {
        if (runner.IsRunning) return;
        await runner.JoinSessionLobby(SessionLobby.ClientServer);
    }

    #region Metodos de Photon
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        NetworkInfoData data = new NetworkInfoData()
        {
            move = InputManager.Instance.GetMoveInput(),
            rotation = InputManager.Instance.GetMouseDelta(),
        };
        input.Set(data);

        if (InputManager.Instance.WasRunInputPressed()) data.buttons.Set(NetworkInfoData.BotonCorrer, true);
        if (InputManager.Instance.BotonDisparoPresionado()) data.buttons.Set(NetworkInfoData.BotonDisparo, true);
        if (InputManager.Instance.BotonRecargaPresionado()) data.buttons.Set(NetworkInfoData.BotonRecarga, true);

        input.Set(data);
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (!runner.IsServer) return;

        if (SceneManager.GetActiveScene().name == "Victoria")
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (!players.ContainsKey(player))
        {
            Debug.Log($"Player Joined: {player.PlayerId}");
            Vector3 spawnPosition = new Vector3(player.RawEncoded % runner.Config.Simulation.PlayerCount * 0f, 12f, -15f);
            NetworkObject networkObject = runner.Spawn(prefabPlayer, spawnPosition, Quaternion.identity, player);
            players.Add(player, networkObject);

            // Agregar a lista ordenada
            if (!orderedPlayers.Contains(player)) orderedPlayers.Add(player);

            RPC_SincronizarOrden(orderedPlayers.ToArray());

            // Verificar si el lobby está lleno
            VerificarLobbyLleno();
        }
        else
        {
            Debug.Log($"Player {player.PlayerId} already exists in playerList.");
        }
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (players.ContainsKey(player))
        {
            if (players[player] != null)
                runner.Despawn(players[player]);

            players.Remove(player);
        }

        // Remover de lista ordenada
        if (orderedPlayers.Contains(player))
            orderedPlayers.Remove(player);
    }

    #endregion Metodos de Photon

    public async void JoinSession(string sessionname)
    {
        runner.ProvideInput = true;

        var scene = SceneRef.FromIndex(0);
        var sceneInfo = new NetworkSceneInfo();

        if (scene.IsValid)
            sceneInfo.AddSceneRef(scene, LoadSceneMode.Additive);

        await runner.StartGame(new StartGameArgs()
        {
            GameMode = GameMode.Client,
            SessionName = sessionname,
            Scene = scene,
            SceneManager = sceneManager,
            IsVisible = true
        });

        if (canvas != null) canvas.SetActive(false);
        if (panelPuntuacion != null) panelPuntuacion.SetActive(true);
        if (cameraExtra != null) cameraExtra.SetActive(false);
    }

    public void CreateSession(string sessionName, int maxPlayers)
    {
        _sessionName = sessionName;
        _maxPlayers = maxPlayers;
        StartGame(GameMode.Host);
    }

    private async void StartGame(GameMode mode)
    {
        runner.AddCallbacks(this);
        runner.ProvideInput = true;

        var scene = SceneRef.FromIndex(0);
        var sceneInfo = new NetworkSceneInfo();

        if (scene.IsValid)
            sceneInfo.AddSceneRef(scene, LoadSceneMode.Additive);

        string finalSessionName = string.IsNullOrEmpty(_sessionName) ? RandomSessionName(6) : _sessionName;
        int finalMaxPlayers = _maxPlayers > 0 ? _maxPlayers : 4;

        Debug.Log($"Starting game - Session: {finalSessionName}, MaxPlayers: {finalMaxPlayers}");

        await runner.StartGame(new StartGameArgs()
        {
            GameMode = mode,
            SessionName = finalSessionName,
            Scene = scene,
            SceneManager = sceneManager,
            IsVisible = true,
            PlayerCount = finalMaxPlayers,
            SessionProperties = new Dictionary<string, SessionProperty>()
            {
                { "MaxPlayers", finalMaxPlayers }
            }
        });

        if (canvas != null) canvas.SetActive(false);
        if (panelPuntuacion != null) panelPuntuacion.SetActive(true);
        if (cameraExtra != null) cameraExtra.SetActive(false);

        _sessionName = null;
        _maxPlayers = 4;
    }

    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
        Debug.Log("Available sessions count: " + sessionList.Count);
        avaibleSessions = sessionList;
        onSessionListUpdated?.Invoke();
    }

    public void StartGameAsHost()
    {
        _sessionName = null;
        _maxPlayers = 4;
        StartGame(GameMode.Host);
    }

    public void StartGameAsClient()
    {
        StartGame(GameMode.Client);
    }

    private void VerificarLobbyLleno()
    {
        if (enemigos == null) return;

        int jugadoresActuales = runner.ActivePlayers.Count();
        int maxJugadores = runner.SessionInfo.MaxPlayers;

        Debug.Log($"Jugadores: {jugadoresActuales}/{maxJugadores}");

        if (jugadoresActuales >= maxJugadores)
        {
            RPC_ActivarEnemigos();
            Debug.Log("Lobby lleno, activando enemigos.");
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_ActivarEnemigos()
    {
        if (enemigos != null) enemigos.SetActive(true);
    }

    private string RandomSessionName(int sessionNameLength)
    {
        string caracters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890";
        string sessionName = "";
        for (int i = 0; i < sessionNameLength; i++)
        {
            char randomChar = caracters[Random.Range(0, caracters.Length)];
            sessionName += randomChar;
        }
        return sessionName;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_SincronizarOrden(PlayerRef[] orden)
    {
        orderedPlayers = orden.ToList();

        if (PlayFabManager.Instance != null)
            PlayFabManager.Instance.ActualizarNombreEnPosicion();

        string nombreLocal = PlayFabManager.Instance != null
            ? PlayFabManager.Instance.CurrentPlayerName
            : "Jugador";

        StartCoroutine(BroadcastNombreConDelay(Runner.LocalPlayer, nombreLocal));
    }

    [Rpc(RpcSources.All, RpcTargets.All, InvokeLocal = true)]
    public void RPC_PedirTodosLosNombres()
    {
        string nombreLocal = PlayFabManager.Instance != null
            ? PlayFabManager.Instance.CurrentPlayerName
            : "Jugador";
        RPC_BroadcastNombre(Runner.LocalPlayer, nombreLocal);
    }

    private System.Collections.IEnumerator BroadcastNombreConDelay(PlayerRef jugador, string nombre)
    {
        yield return null; // espera un frame
        RPC_BroadcastNombre(jugador, nombre);
    }

    [Rpc(RpcSources.All, RpcTargets.All, InvokeLocal = true)]
    public void RPC_BroadcastNombre(PlayerRef jugador, string nombre)
    {
        if (PlayFabManager.Instance == null) return;

        int index = -1;
        for (int i = 0; i < orderedPlayers.Count; i++)
        {
            if (orderedPlayers[i] == jugador)
            {
                index = i;
                break;
            }
        }

        if (index == -1) return;

        switch (index)
        {
            case 0: if (PlayFabManager.Instance.player1NamesTxtUIGame != null) PlayFabManager.Instance.player1NamesTxtUIGame.text = nombre; break;
            case 1: if (PlayFabManager.Instance.player2NamesTxtUIGame != null) PlayFabManager.Instance.player2NamesTxtUIGame.text = nombre; break;
            case 2: if (PlayFabManager.Instance.player3NamesTxtUIGame != null) PlayFabManager.Instance.player3NamesTxtUIGame.text = nombre; break;
            case 3: if (PlayFabManager.Instance.player4NamesTxtUIGame != null) PlayFabManager.Instance.player4NamesTxtUIGame.text = nombre; break;
        }
    }

}