using UnityEngine;

public class Init : MonoBehaviour
{
    private void Awake()
    {
        _ = HalvaStudio.Save.SaveManager.Instance;
    }
}
