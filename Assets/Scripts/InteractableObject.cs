using UnityEngine;
using UnityEngine.Events;

public class InteractableObject : MonoBehaviour
{
    public string promptMessage = "Press [E] to Interact";
    public bool oneTimeOnly = true;
    public UnityEvent onInteract;

    private bool hasInteracted = false;

    public void Interact()
    {
        if (oneTimeOnly && hasInteracted) return;
        hasInteracted = true;
        onInteract.Invoke();
    }
}