using Patterkit.Patterplay;
using UnityEngine;

public class DevlogTrigger : MonoBehaviour
{
    public PatterBundleAsset devlogBundle;
    [SerializeField] GameObject pageModel;
    public string startingScene;
    public string startingBlock;
    [SerializeField] float rotationSpeed;
    float rotation;
    [SerializeField] bool collected;
    void FixedUpdate()
    {
        if (!collected)
        {
            rotation += rotationSpeed;
            pageModel.transform.rotation = Quaternion.Euler(0f, rotation, 0f);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            DialogueController.Instance.StartDevlog(devlogBundle, startingScene, startingBlock);
            SaveManager.Instance.CollectDevlog(startingBlock);
            collected = true;
            gameObject.SetActive(false);
        }
    }
}
