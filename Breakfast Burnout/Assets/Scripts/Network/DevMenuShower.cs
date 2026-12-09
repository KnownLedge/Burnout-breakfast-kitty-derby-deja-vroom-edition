using UnityEngine;

public class DevMenuShower : MonoBehaviour
{
    public GameObject targetUI;
    void Update()
    {
        if (Input.GetKey(KeyCode.D) && Input.GetKey(KeyCode.A) && Input.GetKey(KeyCode.M) && Input.GetKey(KeyCode.N) && Input.anyKeyDown && Application.isEditor) //If user presses DAMN and is playing through the Unity editor only (No accessing through build!)
        {
            targetUI.SetActive(!targetUI.activeSelf);
        }
    }
}
