using Unity.Netcode; 
using UnityEngine; 
using TMPro;
using UnityEngine.UI;

public class NetworkGameManager : MonoBehaviour
{
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private GameObject StopUI;
    [SerializeField] private GameObject StartUI;

    public PlayerNetworkData localPlayer;
    private bool isConnected;
    public void StartHost()
    {
        NetworkManager.Singleton.StartHost();
        isConnected = true;
        showUI();
    }

    public void StartClient()
    {
        NetworkManager.Singleton.StartClient();
        isConnected = true;
        showUI();

    }

    private void showUI()
    {
        StartUI.SetActive(!isConnected);
        StopUI.SetActive(isConnected);
    }
    public void StopConnection()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.Shutdown();
        isConnected = false;
        showUI();

    }

    public void IsReady()
    {
        localPlayer.setReadyRpc(!localPlayer.isReady.Value);
        showUI();
    }
    public string GetPlayerName()
    {

        return playerNameInput.text;
    }
}
