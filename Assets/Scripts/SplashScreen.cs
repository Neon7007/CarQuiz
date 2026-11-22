using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SplashScreen : MonoBehaviour
{
    public CanvasGroup content;
    public Slider progressBar;
    public float minShowTime = 2f;
    public string nextScene = "MainMenu";

    IEnumerator Start()
    {
        content.alpha = 0f;

        AsyncOperation op = SceneManager.LoadSceneAsync(nextScene);
        op.allowSceneActivation = false;

        float t = 0f;
        while (t < minShowTime || op.progress < 0.9f)
        {
            t += Time.deltaTime;
            content.alpha = Mathf.Clamp01(t / 0.6f);
            progressBar.value = Mathf.Min(t / minShowTime, op.progress / 0.9f);
            yield return null;
        }

        progressBar.value = 1f;
        yield return new WaitForSeconds(0.2f);

        for (float a = 1f; a > 0f; a -= Time.deltaTime / 0.3f)
        {
            content.alpha = a;
            yield return null;
        }

        op.allowSceneActivation = true;
    }
}
