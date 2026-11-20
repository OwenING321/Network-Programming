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

  //  [SerializeField] private GameObject serverSide;
  //  [SerializeField] private GameObject clientSide;

   private bool runServerSide = false;


    private void Awake()
    {
      //  if (IsServer) runServerSide = true;

      //  serverSide.SetActive(runServerSide);
      //  clientSide.SetActive(!runServerSide);
        Debug.Log(runServerSide);
    }

    public void StartServer() //server POV
    {
        NetworkManager.Singleton.StartServer();
      
        if (IsServer)
        {
            sceneName = "Lobby";
            NetworkManager.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }
 
     
    }
    public void JoinLobby() //Player POV
    {
        //if game isnt currently running


        SessionData.Instance.playerName = playerNameInput.text;

        NetworkManager.Singleton.StartClient(); //start client

     
        //if game is running, load ("GameScene") as spectator (STATE)
    }

   


}
