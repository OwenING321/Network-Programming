using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
public class ClassChange : NetworkBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] private GameObject shotGunIcon;
    [SerializeField] private GameObject ninjaIcon;

    private enum PlayerClass {SHOTGUN, SNIPER, NINJA };
    private NetworkVariable<PlayerClass> currentClass = new(PlayerClass.SHOTGUN);

    [SerializeField] private GameObject[] iconSpawnPoints;

    void Start()
    {
        UpdateClassIcons(currentClass.Value);


        currentClass.OnValueChanged += OnClassChanged; //subscibe
    }

    private void OnNetworkDestroy()
    {
        currentClass.OnValueChanged -= OnClassChanged;
    }

    void Update()
    {
        if(!IsOwner) return;

        ClassController();
    }

    private void OnClassChanged(PlayerClass previous, PlayerClass current)
    {
        UpdateClassIcons(current);
    }
    private void UpdateClassIcons(PlayerClass playerClass)
    {
        shotGunIcon.SetActive(playerClass == PlayerClass.SHOTGUN);
        ninjaIcon.SetActive(playerClass == PlayerClass.NINJA);
    }

    private void ClassController() {

        if(Input.GetKeyDown(KeyCode.J))
        {
        //    ChangeClassRPC(1);
        }
        
        if(Input.GetKeyDown(KeyCode.L))
        {
        //    ChangeClassRPC(-1);
        }
    }

 
  //  [Rpc(SendTo.Server)]
    //private void ChangeClassRPC(int index)
    //{
    //    for(int i = 0; i < classIcons.Length; i++)
    //    {
    //        if(classIcons[i].activeInHierarchy)
    //        {
    //            i += index;

    //            if(i >= classIcons.Length)
    //                i = 0;
    //            ChangeClass((PlayerClass)i);
    //            break;
    //        }
    //    }
    //}

    private void ChangeClass(PlayerClass state) //rotate through classes on button press
    {
        currentClass.Value = state;
        switch (currentClass.Value)
        {
            case PlayerClass.SHOTGUN:
                 
                break;

            case PlayerClass.NINJA:
                Debug.Log("Ninja Class");
                break;

            case PlayerClass.SNIPER:
                Debug.Log("Sniper Class");
                break;
        }
        

    }

   
}
