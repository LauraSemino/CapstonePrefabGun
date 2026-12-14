
using UnityEngine;
using Patterkit.Patterplay;

public class DialogueTrigger : MonoBehaviour
{
    public PatterBundleAsset dialogueBundle;

    public string startingScene;
    public string startingBlock;
    public bool autoAdvance;
    public bool activated = false;

    private string playerTag = "Player";

    public bool inRange;

    private void Start()
    {
        GetComponent<MeshRenderer>().enabled = false;
    }
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag))
            return;

        inRange = true;

        if (!activated)
        {
            DialogueController.Instance.StartDia(dialogueBundle, startingScene, startingBlock, autoAdvance);
            SaveManager.Instance.SeeDialogue(startingBlock);
            activated = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag))
            return;

        inRange = false;
    }
}
