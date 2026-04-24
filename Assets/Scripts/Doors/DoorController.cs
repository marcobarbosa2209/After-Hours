using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider))]
public class IDoorController : MonoBehaviour
{
  private IDoor IDoorInRange;

  private void OnInteract(InputValue value)
  {
    if (GameManager.instance != null && GameManager.instance.gamePaused) return;

    if (!value.isPressed) return;

    if (IDoorInRange != null)
    {
      IDoorInRange.ToggleDoor();
    }
  }

  private void OnTriggerEnter(Collider other)
  {
    if (!other.CompareTag("Door")) return;

    IDoor IDoor = other.GetComponent<IDoor>();
    if (IDoor == null) IDoor = other.GetComponentInParent<IDoor>();
    if (IDoor != null) IDoorInRange = IDoor;
  }

  private void OnTriggerExit(Collider other)
  {
    if (!other.CompareTag("Door")) return;

    IDoor IDoor = other.GetComponent<IDoor>();
    if (IDoor == null) IDoor = other.GetComponentInParent<IDoor>();

    if (IDoor != null && IDoor == IDoorInRange)
      IDoorInRange = null;
  }
}