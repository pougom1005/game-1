using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingScreen : MonoBehaviour
{
    public string nextScene = "Game";
    public Text progressText;

    IEnumerator Start()
    {
        yield return new WaitForSeconds(1f);
        var op = SceneManager.LoadSceneAsync(nextScene);
        while (!op.isDone)
        {
            progressText.text = $"로딩 중... {Mathf.RoundToInt(op.progress * 100)}%";
            yield return null;
        }
    }
}
