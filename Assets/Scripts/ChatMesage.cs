using UnityEngine;
using TMPro;
using System;
public class ChatMessage : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] private TextMeshProUGUI messageText;
    

    public void setMessage(string playerName)
    {
        messageText.text = playerName;
    }
}

