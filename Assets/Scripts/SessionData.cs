using System;
using Unity.Collections;
using UnityEngine;



public class SessionData : MonoBehaviour { //so it lives inbetween scenes

    public static SessionData Instance;
    
    public string playerName;
    public FixedString64Bytes sessionId;
    public void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            sessionId = Guid.NewGuid().ToString();
            
        }
        else
            Destroy(gameObject);
        

    }
}

