using JetBrains.Annotations;
using Newtonsoft.Json.Linq;
using Patterkit.Patterplay;
using System.Collections;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogueController : MonoBehaviour
{
    public static DialogueController Instance { get; private set; }

    public GameObject diaPanel;
    public GameObject mrGo;
    public TMP_Text diaText;
    public float typeySpeed = 0.05f;
    public float lineDelay;
    public GameObject indicator;

    [Header("The Illusion Of Buttons")]
    public Button[] choiceButtons;
    public GameObject showChoices;
    public float choiceDelay = 0.5f;

    private PatterRunner currRunner;
    private bool isTyping;
    public RectTransform characterImage;
    private Vector2 characterEndPos;
    private bool hasAnimated;
    private Coroutine talkingAnimation;
    public float talkingBounceSpeed = 7f;
    public float talkingSquashAmount = 0.08f;
    public float talkingBounceHeight = 4f;
    private bool charAnimating;

    [Header("Devlog")]
    public RectTransform devlogPanel;
    public TMP_Text devlogText;
    public float devlogSlideSpeed = 2f;

    private bool isDevlog;
    private bool isDevlogClosing;
    private Vector2 devlogShownPos;
    private Vector2 devlogHiddenPos;
    private bool autoAdvance;
    private Coroutine typingRoutine;

    private void Awake()
    {
        Instance = this;
        diaPanel.SetActive(false);
        characterEndPos = characterImage.anchoredPosition;
        devlogShownPos = devlogPanel.anchoredPosition;
        devlogHiddenPos = devlogShownPos + Vector2.down * (devlogPanel.rect.height + 100);
        devlogPanel.gameObject.SetActive(false);

    }

    private void Update()
    {
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
           if (isDevlog && !isDevlogClosing)
            {
                isDevlogClosing = true;

                StopAllCoroutines();

                currRunner = null;

                StartCoroutine(SlideDevlog(devlogHiddenPos));

                return;
            }
            if (isTyping && diaPanel.activeSelf && !autoAdvance )
            {
                if (typingRoutine !=null)
                   StopCoroutine(typingRoutine);
                typingRoutine = null;

                diaText.maxVisibleCharacters = diaText.text.Length;
                isTyping = false;
                if (talkingAnimation != null)
                {
                    StopCoroutine(talkingAnimation);
                    talkingAnimation = null;
                    characterImage.anchoredPosition = characterEndPos;
                    characterImage.localScale = Vector3.one;
                }
            }
            else if (currRunner != null && !autoAdvance)
            {
                currRunner.Next();
            }
            {
                
            }
        }
    }


    public void StartDia(PatterBundleAsset bundle, string scene, string block, bool auto)
    {
        showChoices.SetActive(false);
        if (currRunner != null)
            EndDia();
        autoAdvance = auto;
        if (autoAdvance)
        {
            indicator.SetActive(false);
        }
        else
        {
            indicator.SetActive(true);
        }
        var engine = bundle.CreateEngine();
        currRunner = new PatterRunner(engine);

        currRunner.Line += step =>
        {
            typingRoutine = StartCoroutine(TypeDia(step.Text));
        };

        currRunner.Text += step =>
        {
            typingRoutine = StartCoroutine(TypeDia(step.Text));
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
                if (!hasAnimated)
                {
                    hasAnimated = true;
                    StartCoroutine(AnimateCharacter());
                }
            }
        }

        currRunner.Next();
    }


    IEnumerator AnimateCharacter()
    {
        charAnimating = true;
        characterImage.gameObject.SetActive(true);

        Vector2 startPos = characterEndPos + new Vector2(-80, 60);
        characterImage.anchoredPosition = startPos;
        characterImage.localScale = Vector3.one * 0.6f;

        float timeddd = 0;
        while (timeddd < 1)
        {
            timeddd += Time.deltaTime;

            float t = Mathf.Clamp01(timeddd);

            float goingSmooooth = 1 - Mathf.Pow(1 - t, 3);
            float bounce = Mathf.Sin(t * Mathf.PI * 3) * (1 - t) * 15;

            characterImage.anchoredPosition = Vector2.Lerp(startPos, characterEndPos, goingSmooooth) + Vector2.up * bounce;

            float scale = Mathf.Lerp(0.6f, 1f, goingSmooooth);
            characterImage.localScale = new Vector3(scale, scale, 1);

            yield return null;
        }

        characterImage.anchoredPosition = characterEndPos;
        characterImage.localScale = Vector3.one;
        charAnimating = false;
    }

    IEnumerator TalkingBounce()
    {
        while (true)
        {
            float bounce = Mathf.Sin(Time.time * talkingBounceSpeed);
            float squash = Mathf.Abs(bounce) * talkingSquashAmount;

            characterImage.localScale = new Vector3(1f + squash, 1f - squash, 1f);
            characterImage.anchoredPosition = characterEndPos + Vector2.up * Mathf.Max(0, bounce) * talkingBounceHeight;

            yield return null;
        }
    }


    IEnumerator TypeDia(string line)
    {
        if (isTyping)
            yield break;
        isTyping = true;
        diaText.text = line;
        diaText.maxVisibleCharacters = 0;

        while (charAnimating)
            yield return null;

        if (talkingAnimation == null)
            talkingAnimation = StartCoroutine(TalkingBounce());


        for (int i = 0; i < line.Length; i++)
        {
            diaText.maxVisibleCharacters = i + 1;

            yield return new WaitForSeconds(typeySpeed);
        }

        diaText.maxVisibleCharacters = line.Length;
        isTyping = false;

        if (talkingAnimation != null)
        {
            StopCoroutine(talkingAnimation);
            talkingAnimation = null;

            characterImage.anchoredPosition = characterEndPos;
            characterImage.localScale = Vector3.one;
        }
        if (autoAdvance)
        {
            yield return new WaitForSeconds(lineDelay);

            if (currRunner != null)
               currRunner.Next();
        }
        typingRoutine = null;
    }

    public void StartDevlog(PatterBundleAsset bundle, string scene, string block)
    {
        if (currRunner != null)
            EndDia();

        isDevlog = true;
        isDevlogClosing = false;
        devlogText.text = "";
        devlogPanel.gameObject.SetActive(true);
        devlogPanel.anchoredPosition = devlogHiddenPos;

        StartCoroutine(SlideDevlog(devlogShownPos));

        var engine = bundle.CreateEngine();
        currRunner = new PatterRunner(engine);

        currRunner.Line += step =>
        {
            devlogText.text += step.Text + "\n\n";
            currRunner.Next();
        };

        currRunner.Text += step =>
        {
            devlogText.text += step.Text + "\n\n";
            currRunner.Next();
        };

        currRunner.GameEvent += step =>
        {
            currRunner.Next();
        };

        currRunner.Ended += reason =>
        {
            currRunner = null;
        };

        currRunner.Begin(scene, block);
    }

    IEnumerator SlideDevlog(Vector2 target)
    {
        Vector2 start = devlogPanel.anchoredPosition;
        float timered = 0;

        while (timered < 1)
        {
            timered += Time.deltaTime * devlogSlideSpeed;
            float smooth = Mathf.SmoothStep(0, 1, timered);
            devlogPanel.anchoredPosition = Vector2.Lerp(start, target, smooth);
            yield return null;
        }

        devlogPanel.anchoredPosition = target;
        if (isDevlogClosing)
        {
            devlogPanel.gameObject.SetActive(false);
            isDevlog = false;
            isDevlogClosing = false;
        }
    }


    public void EndDia()
    {
        StopAllCoroutines();

        charAnimating = false;
        talkingAnimation = null;
        hasAnimated = false;

        characterImage.anchoredPosition = characterEndPos;
        characterImage.localScale = Vector3.one;

        diaPanel.SetActive(false);
        diaText.text = "";
        currRunner = null;
        isTyping = false;
    }
}
