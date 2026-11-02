using TMPro;
using Unity.Collections;
using Unity.Netcode;
using Unity.VectorGraphics;
using UnityEngine;

using UnityEngine.SceneManagement;
public class MenuManager : NetworkBehaviour
{
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private string sceneName = " ";

    private LobbyManager lobbyManager;

    private void Awake()
    {
      
    }

    public void StartServer() //server POV
    {
        NetworkManager.Singleton.StartServer();
        Debug.Log("Server Started");
        if (IsServer)
        {
            sceneName = "Lobby";
            var status = NetworkManager.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }
        

     
    }
    public void JoinLobby() //Player POV
    {
        //if game isnt currently running

        Debug.Log($"SessionData: {SessionData.Instance}");
        Debug.Log($"InputField: {playerNameInput}");
        Debug.Log($"NetworkManager: {NetworkManager.Singleton}");

        
        SessionData.Instance.playerName = playerNameInput.text;

        lobbyManager.SubmitNameRPC(new FixedString64Bytes(SessionData.Instance.playerName));

        NetworkManager.Singleton.StartClient(); //start client

        
     
   
        //if game is running, load ("GameScene") as spectator (STATE)
    }


   
}
