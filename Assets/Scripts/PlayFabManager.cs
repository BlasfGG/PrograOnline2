using Fusion;
using PlayFab;
using PlayFab.ClientModels;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayFabManager : MonoBehaviour
{
    public static PlayFabManager Instance;

    [Header("Credenciales Login")]
    [SerializeField] private TMP_InputField loginEmailInput;
    [SerializeField] private TMP_InputField loginPasswordInput;
    [SerializeField] private TMP_InputField loginUsernameInput;

    [Header("Credenciales Registro")]
    [SerializeField] private TMP_InputField registerEmailInput;
    [SerializeField] private TMP_InputField registerPasswordInput;
    [SerializeField] private TMP_InputField registerUsernameInput;
    [SerializeField] private Button registerButton;

    [Header("UI")]
    [SerializeField] GameObject canvasUserData;
    [SerializeField] GameObject canvasLogin;

    [Header("Player Info")]
    [SerializeField] TextMeshProUGUI playerNameTxtUIHost;
    [SerializeField] TextMeshProUGUI messageError;

    [Header("Player Names in Game")]
    public TextMeshProUGUI player1NamesTxtUIGame;
    public TextMeshProUGUI player2NamesTxtUIGame;
    public TextMeshProUGUI player3NamesTxtUIGame;
    public TextMeshProUGUI player4NamesTxtUIGame;

    // Variable privada que guarda el nombre tras el login
    private string _nombreGuardado = "";

    // Reemplaza la propiedad CurrentPlayerName
    public string CurrentPlayerName => !string.IsNullOrEmpty(_nombreGuardado) ? _nombreGuardado : (playerNameTxtUIHost != null && !string.IsNullOrEmpty(playerNameTxtUIHost.text) ? playerNameTxtUIHost.text : "Jugador");

    void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else Destroy(gameObject);
    }

    void OnEnable()
    {
        registerEmailInput?.onValueChanged.AddListener(_ => ValidarCamposRegistro());
        registerPasswordInput?.onValueChanged.AddListener(_ => ValidarCamposRegistro());
        registerUsernameInput?.onValueChanged.AddListener(_ => ValidarCamposRegistro());
        ValidarCamposRegistro(); // estado inicial
    }

    void OnDisable()
    {
        registerEmailInput?.onValueChanged.RemoveAllListeners();
        registerPasswordInput?.onValueChanged.RemoveAllListeners();
        registerUsernameInput?.onValueChanged.RemoveAllListeners();
    }

    private void ValidarCamposRegistro()
    {
        if (registerButton == null) return;

        bool emailOk = registerEmailInput != null && !string.IsNullOrWhiteSpace(registerEmailInput.text);
        bool passOk = registerPasswordInput != null && registerPasswordInput.text.Length >= 6;
        bool usernameOk = registerUsernameInput != null && !string.IsNullOrWhiteSpace(registerUsernameInput.text);

        registerButton.interactable = emailOk && passOk && usernameOk;
    }

    private void MostrarError(string msg)
    {
        if (messageError == null) return;
        messageError.text = msg;
        StopCoroutine("LimpiarError");
        StartCoroutine(LimpiarError(4f));
    }

    private IEnumerator LimpiarError(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (messageError != null) messageError.text = "";
    }

    public void Register()
    {
        string user = registerUsernameInput != null ? registerUsernameInput.text : "";
        string mail = registerEmailInput != null ? registerEmailInput.text : "";
        string pass = registerPasswordInput != null ? registerPasswordInput.text : "";

        Debug.Log($"Username: '{user}' | Email: '{mail}' | Password length: {pass.Length}");

        if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(mail) || string.IsNullOrEmpty(pass))
        {
            MostrarError("Uno o más campos están vacíos");
            return;
        }

        if (pass.Length < 6)
        {
            MostrarError("La contraseña debe tener mínimo 6 caracteres");
            return;
        }

        PlayFabClientAPI.RegisterPlayFabUser(new RegisterPlayFabUserRequest
        {
            Email = mail,
            Password = pass,
            Username = user,
            RequireBothUsernameAndEmail = true
        },
        result =>
        {
            Debug.Log("Registro exitoso: " + result.Username);
            if (registerUsernameInput != null) registerUsernameInput.text = "";
            if (registerEmailInput != null) registerEmailInput.text = "";
            if (registerPasswordInput != null) registerPasswordInput.text = "";
        },
        error => MostrarError("Error registro: " + error.ErrorMessage));
    }

    public void Login()
    {
        string mail = loginEmailInput != null ? loginEmailInput.text : "";
        string pass = loginPasswordInput != null ? loginPasswordInput.text : "";
        string user = loginUsernameInput != null ? loginUsernameInput.text : "";

        if (string.IsNullOrEmpty(mail) || string.IsNullOrEmpty(pass) || string.IsNullOrEmpty(user))
        {
            MostrarError("Email, contraseña o nombre de usuario vacíos");
            return;
        }

        PlayFabClientAPI.LoginWithEmailAddress(new LoginWithEmailAddressRequest
        {
            Email = mail,
            Password = pass
        },
        result =>
        {
            Debug.Log("Login exitoso: " + result.PlayFabId);

            if (canvasUserData == null || canvasLogin == null)
            {
                Debug.LogWarning("loginPanel o canvasLogin no están asignados en el Inspector.");
                return;
            }

            _nombreGuardado = user;

            if (loginEmailInput != null) loginEmailInput.text = "";
            if (loginPasswordInput != null) loginPasswordInput.text = "";
            if (loginUsernameInput != null) loginUsernameInput.text = "";

            canvasUserData.SetActive(false);
            canvasLogin.SetActive(true);

            if (playerNameTxtUIHost != null)
                playerNameTxtUIHost.text = user;

            PlayFabClientAPI.UpdateUserTitleDisplayName(new UpdateUserTitleDisplayNameRequest
            {
                DisplayName = user
            },
            displayNameResult => Debug.Log("DisplayName actualizado: " + displayNameResult.DisplayName),
            displayNameError => Debug.LogWarning("No se pudo actualizar DisplayName: " + displayNameError.ErrorMessage));

            ActualizarNombreEnPosicion();

            // Si el runner ya está corriendo, broadcast el nombre a todos
            var runner = FindFirstObjectByType<NetworkRunner>();
            if (runner != null && runner.IsRunning)
            {
                var photon = PhotonManager._PhotonManager;
                if (photon != null)
                {
                    // Pide a todos que reenvíen sus nombres (así el recién logueado los recibe)
                    photon.RPC_PedirTodosLosNombres();
                }
            }
        },
        error => MostrarError("Error al iniciar sesión: " + error.ErrorMessage));
    }

    public void ActualizarNombreEnPosicion()
    {
        var runner = FindFirstObjectByType<NetworkRunner>();
        if (runner == null || !runner.IsRunning) return;

        var photon = PhotonManager._PhotonManager;
        if (photon == null) return;

        List<PlayerRef> orderedPlayers = photon.orderedPlayers;
        if (orderedPlayers == null || orderedPlayers.Count == 0) return;

        int localIndex = -1;
        for (int i = 0; i < orderedPlayers.Count; i++)
        {
            if (orderedPlayers[i] == runner.LocalPlayer)
            {
                localIndex = i;
                break;
            }
        }

        if (localIndex == -1) return;

        string nombreActual = CurrentPlayerName;

        switch (localIndex)
        {
            case 0: if (player1NamesTxtUIGame != null) player1NamesTxtUIGame.text = nombreActual; break;
            case 1: if (player2NamesTxtUIGame != null) player2NamesTxtUIGame.text = nombreActual; break;
            case 2: if (player3NamesTxtUIGame != null) player3NamesTxtUIGame.text = nombreActual; break;
            case 3: if (player4NamesTxtUIGame != null) player4NamesTxtUIGame.text = nombreActual; break;
        }
    }

    #region Subir y Obtener Datos

    public void RegistrarVictoria()
    {
        PlayFabClientAPI.GetPlayerStatistics(new GetPlayerStatisticsRequest
        {
            StatisticNames = new List<string> { "Victorias" }
        },
        getResult =>
        {
            int current = 0;
            if (getResult.Statistics != null && getResult.Statistics.Count > 0)
            {
                var stat = getResult.Statistics.FirstOrDefault(s => s.StatisticName == "Victorias");
                if (stat != null) current = stat.Value;
            }

            int newValue = current + 1;

            PlayFabClientAPI.UpdatePlayerStatistics(new UpdatePlayerStatisticsRequest
            {
                Statistics = new List<StatisticUpdate>
                {
                    new StatisticUpdate { StatisticName = "Victorias", Value = newValue }
                }
            },
            updateResult => Debug.Log($"Victoria registrada correctamente. Nuevo valor: {newValue}"),
            updateError => MostrarError("Error al actualizar estadísticas: " + updateError.ErrorMessage));
        },
        getError =>
        {
            Debug.LogWarning("No se pudo leer estadísticas actuales: " + getError.ErrorMessage + " -> intentando establecer 1");
            PlayFabClientAPI.UpdatePlayerStatistics(new UpdatePlayerStatisticsRequest
            {
                Statistics = new List<StatisticUpdate>
                {
                    new StatisticUpdate { StatisticName = "Victorias", Value = 1 }
                }
            },
            result => Debug.Log("Victoria registrada con valor 1"),
            error => MostrarError("Error al registrar victoria: " + error.ErrorMessage));
        });
    }

    public void ObtenerLeaderboard(System.Action<List<PlayerLeaderboardEntry>> callback)
    {
        PlayFabClientAPI.GetLeaderboard(new GetLeaderboardRequest
        {
            StatisticName = "Victorias",
            StartPosition = 0,
            MaxResultsCount = 10
        },
        result =>
        {
            Debug.Log("Leaderboard obtenido: " + result.Leaderboard.Count + " jugadores");
            foreach (var e in result.Leaderboard)
                Debug.Log($"Pos {e.Position} - Id: {e.PlayFabId} - Name: {e.DisplayName ?? "<sin displayname>"} - Value: {e.StatValue}");
            callback?.Invoke(result.Leaderboard);
        },
        error =>
        {
            MostrarError("Error al obtener el leaderboard: " + error.ErrorMessage);
            callback?.Invoke(new List<PlayerLeaderboardEntry>());
        });
    }

    #endregion

    public void GetData()
    {
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(),
        result =>
        {
            if (result.Data != null)
            {
                Debug.Log("Datos obtenidos");
                if (result.Data.ContainsKey("PlayerName"))
                    Debug.Log("PlayerName: " + result.Data["PlayerName"].Value);
            }
            else
                Debug.Log("No se encontraron datos.");
        },
        error => Debug.LogError("Error al obtener datos: " + error.ErrorMessage));
    }
}