using UnityEngine;
using Patterkit.Patterplay;

public class DialogueTrigger : MonoBehaviour
{
    public PatterBundleAsset dialogueBundle;
    public bool activated = false;
    private string playerTag = "Player";
    public bool inRange;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag))
            return;
        inRange = true;
        if (!activated)
        {
            DialogueController.Instance.StartDia(dialogueBundle);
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
