using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{

    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private GameObject playerPrefab;

    private IEnumerator Start()
    {
        if (!NetworkManager.Singleton.IsServer)
            yield break;

        yield return new WaitForSeconds(1f);

        SpawnPlayers();
    }
    //private void Start()
    //{

    //    Debug.Log(
    //        $"SpawnManager Start. IsServer={NetworkManager.Singleton.IsServer}");

    //    if (!NetworkManager.Singleton.IsServer)
    //        return;
    //    Debug.Log(
    //$"Connected Clients: {NetworkManager.Singleton.ConnectedClientsList.Count}");
    //    SpawnPlayers();
    //}

    private void SpawnPlayers() //Spawn Players when loading game scene
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            Debug.Log($"Spawning player for Client {client.ClientId}");
            Debug.Log($"Prefab = {playerPrefab.name}");
           
            GameObject player = Instantiate(playerPrefab, GetRandomSpawnPoints());

            player.GetComponent<NetworkObject>().SpawnAsPlayerObject(client.ClientId); //???

            Debug.Log($"Spawned object = {player.name}");
         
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
