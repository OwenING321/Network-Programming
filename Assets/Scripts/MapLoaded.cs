using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MapLoaded : MonoBehaviour
{


    private void Start()
    {
       

      
        StartCoroutine(WaitToStart());
    }

    private IEnumerator WaitToStart()
    {
        yield return new WaitForSeconds(0.3f);
        Debug.Log("Starting!");
        NetworkGameManager networkManager = FindFirstObjectByType<NetworkGameManager>();
        
        networkManager.StartGame();
    }

}
