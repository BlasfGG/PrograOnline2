using Fusion;
using System.Linq;
using TMPro;
using UnityEngine;

public class ScoreManager : NetworkBehaviour
{
    [SerializeField] private TextMeshProUGUI puntajeJ1;
    [SerializeField] private TextMeshProUGUI puntajeJ2;
    [SerializeField] private TextMeshProUGUI puntajeJ3;
    [SerializeField] private TextMeshProUGUI puntajeJ4;

    [Networked] private int PuntajeJugador1 { get; set; }
    [Networked] private int PuntajeJugador2 { get; set; }
    [Networked] private int PuntajeJugador3 { get; set; }
    [Networked] private int PuntajeJugador4 { get; set; }

    // Nombres sincronizados por red
    [Networked] private NetworkString<_32> NombreJ1 { get; set; }
    [Networked] private NetworkString<_32> NombreJ2 { get; set; }
    [Networked] private NetworkString<_32> NombreJ3 { get; set; }
    [Networked] private NetworkString<_32> NombreJ4 { get; set; }

    [Header("Panel de Puntuacion Final")]
    [SerializeField] private GameObject fondoPuntuacionFinal;
    [SerializeField] private TextMeshProUGUI textFinalJ1;
    [SerializeField] private TextMeshProUGUI textFinalJ2;
    [SerializeField] private TextMeshProUGUI textFinalJ3;
    [SerializeField] private TextMeshProUGUI textFinalJ4;

    [Header("Score Settings")]
    [SerializeField] private int marcadorParaGanar;

    private bool panelMostrado = false;

    public override void Spawned()
    {
        ActualizarPantalla();

        // Cada cliente registra su nombre en el servidor al unirse
        string nombre = PlayFabManager.Instance != null ? PlayFabManager.Instance.CurrentPlayerName : "Jugador";
        Rpc_RegistrarNombre(Runner.LocalPlayer, nombre); // <- pasa el PlayerRef local
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void Rpc_RegistrarNombre(PlayerRef jugador, string nombre)
    {
        PlayerRef[] players = Runner.ActivePlayers.ToArray();
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i] == jugador) // <- compara con el PlayerRef recibido
            {
                if (i == 0) NombreJ1 = nombre;
                else if (i == 1) NombreJ2 = nombre;
                else if (i == 2) NombreJ3 = nombre;
                else if (i == 3) NombreJ4 = nombre;
                break;
            }
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority) return;
        if (panelMostrado) return;

        if (PuntajeJugador1 >= marcadorParaGanar) { panelMostrado = true; RPC_MostrarPanel(1); }
        else if (PuntajeJugador2 >= marcadorParaGanar) { panelMostrado = true; RPC_MostrarPanel(2); }
        else if (PuntajeJugador3 >= marcadorParaGanar) { panelMostrado = true; RPC_MostrarPanel(3); }
        else if (PuntajeJugador4 >= marcadorParaGanar) { panelMostrado = true; RPC_MostrarPanel(4); }
    }

    private void ActualizarPantalla()
    {
        puntajeJ1.text = PuntajeJugador1.ToString();
        puntajeJ2.text = PuntajeJugador2.ToString();
        puntajeJ3.text = PuntajeJugador3.ToString();
        puntajeJ4.text = PuntajeJugador4.ToString();
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void Rpc_PuntajeJugador1()
    {
        if (Object.HasStateAuthority) PuntajeJugador1++;
        ActualizarPantalla();
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void Rpc_PuntajeJugador2()
    {
        if (Object.HasStateAuthority) PuntajeJugador2++;
        ActualizarPantalla();
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void Rpc_PuntajeJugador3()
    {
        if (Object.HasStateAuthority) PuntajeJugador3++;
        ActualizarPantalla();
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void Rpc_PuntajeJugador4()
    {
        if (Object.HasStateAuthority) PuntajeJugador4++;
        ActualizarPantalla();
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_MostrarPanel(int ganador)
    {
        fondoPuntuacionFinal.SetActive(true);

        PlayerRef[] players = Runner.ActivePlayers.ToArray();
        TextMeshProUGUI[] textos = { textFinalJ1, textFinalJ2, textFinalJ3, textFinalJ4 };
        string[] nombres = {
            NombreJ1.ToString(),
            NombreJ2.ToString(),
            NombreJ3.ToString(),
            NombreJ4.ToString()
        };

        // Detectar índice local
        int localIndex = -1;
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i] == Runner.LocalPlayer)
            {
                localIndex = i + 1;
                break;
            }
        }

        for (int i = 0; i < textos.Length; i++)
        {
            if (i >= players.Length)
            {
                textos[i].text = "";
            }
            else
            {
                // Usar el nombre sincronizado de cada jugador
                string nombreJugador = !string.IsNullOrEmpty(nombres[i]) ? nombres[i] : $"Jugador {i + 1}";
                bool esGanador = (ganador == i + 1);
                textos[i].text = esGanador ? $"{nombreJugador} ha ganado!" : $"{nombreJugador} ha perdido!";
            }
        }

        // Registrar victoria en PlayFab solo para el ganador local
        if (ganador == localIndex && PlayFabManager.Instance != null)
            PlayFabManager.Instance.RegistrarVictoria();
    }
}