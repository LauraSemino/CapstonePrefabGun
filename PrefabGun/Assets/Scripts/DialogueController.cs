using System.Collections;
using TMPro;
using UnityEngine;
using Patterkit.Patterplay;

public class DialogueController : MonoBehaviour
{
    public static DialogueController Instance { get; private set; }
    public GameObject diaPanel;
    public TMP_Text diaText;
    public float typeySpeed = 0.05f;
    public float lineDelay;
    private PatterRunner currRunner;
    private bool isTyping;

    private void Awake()
    {
        Instance = this;
        diaPanel.SetActive(false);
    }

    public void StartDia(PatterBundleAsset bundle)
    {
        var engine = bundle.CreateEngine();
        currRunner = new PatterRunner(engine);

        currRunner.Line += step =>
        {
            StartCoroutine(TypeDia(step.Text));
        };

        currRunner.Text += step =>
        {
            StartCoroutine(TypeDia(step.Text));
        };

        currRunner.Ended += reason =>
        {
            EndDia();
        };

        diaPanel.SetActive(true);
        currRunner.Begin();
    }

    IEnumerator TypeDia(string line)
    {
        isTyping = true;
        diaText.text = "";
        foreach (char c in line)
        {
            diaText.text += c;
            yield return new WaitForSeconds(typeySpeed);
        }

        diaText.text = line;
        isTyping = false;
        yield return new WaitForSeconds(lineDelay);

        if (currRunner != null)
            currRunner.Next();
    }

    public void EndDia()
    {
        StopAllCoroutines();
        diaPanel.SetActive(false);
        diaText.text = "";
        currRunner = null;
        isTyping = false;
    }
}
