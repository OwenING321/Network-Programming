using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{

    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private Transform spectatorSpawnPoint;
    private PlayerNetworkData PlayerNetworkData;



    public Transform SpectatorSpawnPoint()
    {
        return spectatorSpawnPoint;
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
