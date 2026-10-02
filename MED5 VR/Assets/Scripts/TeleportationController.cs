using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class TeleportationController : MonoBehaviour
{
    public InputActionProperty teleportActivationAction;
    public XRRayInteractor teleportInteractor;

    void Start()
    {
        teleportInteractor.gameObject.SetActive(false);

        teleportActivationAction.action.Enable();
        teleportActivationAction.action.performed += Action_performed;
        teleportActivationAction.action.canceled += Action_canceled;
    }

    private void Action_performed(InputAction.CallbackContext obj)
    {
        teleportInteractor.gameObject.SetActive(true);
    }

    private void Action_canceled(InputAction.CallbackContext obj)
    {
        StartCoroutine(JumpOneFrame());
    }

    System.Collections.IEnumerator JumpOneFrame()
    {
        yield return null;
        teleportInteractor.gameObject.SetActive(false);
    }

}
