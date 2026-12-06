using TMPro;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.LowLevelPhysics2D.PhysicsLayers;

public class ChatManager : NetworkBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public static ChatManager Singleton;


    [SerializeField] private ChatMessage chatMesagePrefab;
    [SerializeField] private CanvasGroup chatContent;
    [SerializeField] private TMP_InputField chatInput;
     private string playername;

     private PlayerNetworkData playerNetworkData;


    void Awake()
    {
        
        Singleton = this;
       
    }

    // Update is called once per frame
    void Update()
    {
        if (!Keyboard.current.enterKey.wasPressedThisFrame) return;

        var gameManager = FindFirstObjectByType<NetworkGameManager>();
        var player = gameManager.localPlayer;

        SendChatMessage(chatInput.text, player.PlayerName.Value.ToString());
        chatInput.text = ""; 
        
    }

    void SendChatMessage(string message, string playerName)
    {
        if (string.IsNullOrWhiteSpace(message)) return;

        string combinedMessage = $"{playerName}: {message}";
        SendChatMessageServerRPC(combinedMessage);
    }

    [ServerRpc(RequireOwnership = false)]
    void SendChatMessageServerRPC(string combinedMessage)
    {
        ReceiveChatMessageClientRPC(combinedMessage);
    }

    [ClientRpc]
    void ReceiveChatMessageClientRPC(string combinedMessage)
    {
        Singleton.AddMessage(combinedMessage);
    }

    void AddMessage(string combinedMessage)
    {
        ChatMessage chatMessage = Instantiate(chatMesagePrefab, chatContent.transform);
        chatMessage.setMessage(combinedMessage);
    }
}
