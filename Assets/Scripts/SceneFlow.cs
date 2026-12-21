using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneFlow : MonoBehaviour
{
    public void Go(string sceneName) => SceneManager.LoadScene(sceneName);
    public void Save() => MainMenu.SaveGame();
}
