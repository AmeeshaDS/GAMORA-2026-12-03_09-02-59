using UnityEngine;

public class SimpleGateOpen : MonoBehaviour
{
    public float openAngle = 90f;
    public float speed = 3f;
    public float interactDistance = 15f;
    public KeyCode openKey = KeyCode.E;

    private bool isOpen = false;
    private Quaternion closedRot;
    private Quaternion openRot;
    private Transform player;

    void Start()
    {
        closedRot = transform.localRotation;
        openRot = closedRot * Quaternion.Euler(0f, openAngle, 0f);

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            Debug.Log("Player found by tag: " + p.name);
        }
        else
        {
            PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
            if (pm != null)
            {
                player = pm.transform;
                Debug.Log("Player found by PlayerMovement: " + pm.name);
            }
            else
            {
                Debug.LogWarning("Player NOT found!");
            }
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(openKey))
        {
            if (player == null)
            {
                Debug.LogWarning("E pressed, but player is null!");
                return;
            }

            float dist = Vector3.Distance(player.position, transform.position);
            Debug.Log("E pressed! Distance = " + dist + " / Max = " + interactDistance);

            if (dist <= interactDistance)
            {
                isOpen = !isOpen;
                Debug.Log("Gate isOpen toggled to: " + isOpen);
            }
        }

        Quaternion target = isOpen ? openRot : closedRot;
        transform.localRotation = Quaternion.Slerp(transform.localRotation, target, Time.deltaTime * speed);
    }
}