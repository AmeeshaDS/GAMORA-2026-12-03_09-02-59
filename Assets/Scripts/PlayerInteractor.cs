using UnityEngine;
using TMPro;

public class PlayerInteractor : MonoBehaviour
{
    public float interactRange = 3.0f;
    public LayerMask interactableLayer;
    public TextMeshProUGUI promptText; // UIManager එකේ Prompt Text එක දාන්න

    void Update()
    {
        Ray ray = new Ray(transform.position, transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactableLayer))
        {
            InteractableObject interactable = hit.collider.GetComponentInParent<InteractableObject>();
            if (interactable != null)
            {
                if (promptText != null)
                {
                    promptText.gameObject.SetActive(true);
                    promptText.text = interactable.promptMessage;
                }

                if (Input.GetKeyDown(KeyCode.E))
                {
                    interactable.Interact();
                }
                return;
            }
        }

        if (promptText != null)
            promptText.gameObject.SetActive(false);
    }
}