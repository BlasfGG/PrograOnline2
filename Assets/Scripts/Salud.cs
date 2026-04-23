using Fusion;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Salud : NetworkBehaviour
{
    [SerializeField] int maxHealth = 100;
    [Networked] public int _currentHealth { get; set; }

    private ScoreManager scoreManager;

    public override void Spawned()
    {
        _currentHealth = maxHealth;
        scoreManager = FindFirstObjectByType<ScoreManager>();
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void Rpc_TakeDamage(int damage, PlayerRef victima)
    {
        _currentHealth -= damage;

        if (_currentHealth <= 0)
        {
            _currentHealth = 0;
            Muerte(victima);
        }
    }

    private void Muerte(PlayerRef asesino)
    {
        if (gameObject.CompareTag("Enemigo"))
        {
            if (scoreManager == null)
                scoreManager = FindFirstObjectByType<ScoreManager>();

            if (scoreManager != null && asesino != PlayerRef.None)
            {
                // Usar lista ordenada de PhotonManager
                List<PlayerRef> players = PhotonManager._PhotonManager.orderedPlayers;

                if (players.Count >= 1 && asesino == players[0]) scoreManager.Rpc_PuntajeJugador1();
                else if (players.Count >= 2 && asesino == players[1]) scoreManager.Rpc_PuntajeJugador2();
                else if (players.Count >= 3 && asesino == players[2]) scoreManager.Rpc_PuntajeJugador3();
                else if (players.Count >= 4 && asesino == players[3]) scoreManager.Rpc_PuntajeJugador4();
            }
        }

        if (Object != null && Object.HasStateAuthority)
            Runner.Despawn(Object);
    }
}
