using UnityEngine;



public class SessionData : MonoBehaviour {

    public static SessionData Instance;
    
    public string playerName;

    public void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
            Destroy(gameObject);
        

    }
}

