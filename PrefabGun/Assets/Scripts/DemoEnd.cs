using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class DemoEnd : MonoBehaviour
{
    public Image blackScreen;
    public Image title;
    public float timeToFade;
    private void OnTriggerEnter(Collider other)
    {
        PauseMenu.instance.canPause = false;
        StartCoroutine(fadeToBlack());
    }
    public IEnumerator fadeToBlack()
    {
        float timer = 0;
        while (timer < timeToFade)
        {
            blackScreen.color = new Vector4(255f,255f,255f,(timer/timeToFade));
            timer += Time.deltaTime;
            yield return null;
        }
        blackScreen.color = Color.white;
        title.gameObject.SetActive(true);
        float timer2 = 0;
        while (timer2 < timeToFade)
        {
            title.color = new Vector4((timer2 / timeToFade),0f,0f,255f);
            timer2 += Time.deltaTime;
            yield return null;
        }
        float timer3 = 0;

        while (timer3 < timeToFade)
        {
            title.color = new Vector4(255f, (timer3 / timeToFade), (timer3 / timeToFade), 255f);
            timer3 += Time.deltaTime;
            yield return null;
        }
        PauseMenu.instance.canPause = true;
        SceneManagement.Instance.LoadScene(0);
    }
}
