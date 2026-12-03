
using System.Collections;
using TMPro;
using UnityEngine;
using Patterkit.Patterplay;
using Newtonsoft.Json.Linq;
using UnityEngine.UI;

public class DialogueController : MonoBehaviour
{
    public static DialogueController Instance { get; private set; }

    public GameObject diaPanel;
    public GameObject mrGo;
    public TMP_Text diaText;
    public float typeySpeed = 0.05f;
    public float lineDelay;

    [Header("The Illusion Of Buttons")]
    public Button[] choiceButtons;
    public GameObject showChoices;
    public float choiceDelay = 0.5f;

    private PatterRunner currRunner;
    private bool isTyping;

    private void Awake()
    {
        Instance = this;
        diaPanel.SetActive(false);
    }

    public void StartDia(PatterBundleAsset bundle, string scene, string block)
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

        currRunner.GameEvent += step =>
        {
            var gameData = step.GameData;

            if (gameData != null)
            {
                if (gameData.ContainsKey("showChoices"))
                {
                    if (showChoices != null)
                        showChoices.SetActive(true);

                    StartCoroutine(SelectChoice());
                    return;
                }
            }

            currRunner.Next();
        };


        currRunner.Ended += reason =>
        {
            EndDia();
        };

        diaPanel.SetActive(true);

        currRunner.Begin(scene, block);
    }

    IEnumerator SelectChoice()
    {
        showChoices.SetActive(true);

        yield return new WaitForSeconds(choiceDelay);

        if (choiceButtons != null)
        {
            Button button = choiceButtons[0];

            if (button != null)
            {
                Color ogColor = button.image.color;
                Vector3 ogScale = button.transform.localScale;
                button.transform.localScale = ogScale * 0.88f;
                button.image.color = ogColor * 0.7f;

                yield return new WaitForSeconds(0.15f);

                button.transform.localScale = ogScale;
                button.image.color = ogColor;

                showChoices.SetActive(false);
                mrGo.SetActive(true);
            }
        }

        currRunner.Next();
    }



    IEnumerator TypeDia(string line)
    {
        isTyping = true;
        diaText.text = line;
        diaText.maxVisibleCharacters = 0;

        for (int i = 0; i < line.Length; i++)
        {
            diaText.maxVisibleCharacters = i + 1;

            yield return new WaitForSeconds(typeySpeed);
        }

        diaText.maxVisibleCharacters = line.Length;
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
