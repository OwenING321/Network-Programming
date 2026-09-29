using Unity.Netcode; 
using UnityEngine; 
using TMPro;
using UnityEngine.UI;
using UnityEngine.SocialPlatforms.Impl;

public class NetworkGameManager : MonoBehaviour
{
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private GameObject StopUI;
    [SerializeField] private GameObject StartUI;

    
    [SerializeField] private TMP_Text leaderboardText;
    private PlayerNetworkData[] currentPlayers;
    public PlayerNetworkData localPlayer;

    private bool isConnected;

   
 
    public void Update()
    {
        currentPlayers = FindObjectsByType<PlayerNetworkData>(FindObjectsSortMode.None); //find every player with PlayerNetworkData

        string leaderboard = "";

        foreach (PlayerNetworkData player in currentPlayers)
        { //loop through them

            leaderboard += $"{player.PlayerName.Value} : {player.Score.Value} \n";

        }

        leaderboardText.text = leaderboard;
    }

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
