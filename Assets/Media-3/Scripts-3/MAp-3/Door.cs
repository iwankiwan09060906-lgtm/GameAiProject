
using UnityEngine;
using System.Collections;

public class DoorInteraction : MonoBehaviour
{
    [Header("문 설정")]
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float rotateSpeed = 180f;

    private bool isOpen;
    private bool isRotating;

    private Collider2D doorCollider;
    private Quaternion closedRotation;
    private Quaternion openedRotation;

    private void Awake()
    {
        doorCollider = GetComponent<Collider2D>();
        closedRotation = transform.localRotation;
        openedRotation = closedRotation *
            Quaternion.Euler(0f, 0f, openAngle);
    }

    public void ToggleDoor()
    {
        if (isRotating) return;

        isOpen = !isOpen;

        if (isOpen && doorCollider != null)
            doorCollider.enabled = false;

        StartCoroutine(RotateDoor());
    }

    private IEnumerator RotateDoor()
    {
        isRotating = true;

        Quaternion target = isOpen
            ? openedRotation
            : closedRotation;

        while (Quaternion.Angle(
            transform.localRotation, target) > 0.1f)
        {
            transform.localRotation = Quaternion.RotateTowards(
                transform.localRotation,
                target,
                rotateSpeed * Time.deltaTime
            );

            yield return null;
        }

        transform.localRotation = target;

        if (!isOpen && doorCollider != null)
            doorCollider.enabled = true;

        isRotating = false;
    }
}
