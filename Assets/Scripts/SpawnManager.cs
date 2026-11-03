using Unity.Netcode;
using UnityEngine;

public class SpawnManager : NetworkBehaviour
{

    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private GameObject playerPrefab;
    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        SpawnPlayers();
    }

    private void SpawnPlayers() //Spawn Players when loading game scene
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            GameObject player = Instantiate(playerPrefab, GetRandomSpawnPoints());

            player.GetComponent<NetworkObject>().SpawnAsPlayerObject(client.ClientId); //???
        }
    }
    public Transform GetRandomSpawnPoints()
    {
        if(spawnPoints == null || spawnPoints.Length == 0)
        {
            return null;
        }
        
        int index = Random.Range(0, spawnPoints.Length);
        return spawnPoints[index];
    }
}
