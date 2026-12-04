
using UnityEngine;

/// <summary>
/// 플레이어 없이 문 회전을 테스트하기 위한 임시 스크립트.
/// 기존 DoorInteraction은 수정하지 않는다.
/// </summary>
public class DoorTest : MonoBehaviour
{
    [Header("테스트할 문")]
    [SerializeField] private Transform targetDoor;

    [Header("회전 설정")]
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float rotateSpeed = 180f;

    [Header("테스트")]
    [SerializeField] private bool testOpen;

    private Quaternion closedRotation;
    private Quaternion openedRotation;
    private bool currentOpen;
    private bool rotating;

    private void Awake()
    {
        if (targetDoor == null) return;

        closedRotation = targetDoor.localRotation;
        openedRotation = closedRotation * Quaternion.Euler(0f, 0f, openAngle);
    }

    private void Update()
    {
        if (targetDoor == null || rotating || testOpen == currentOpen)
            return;

        currentOpen = testOpen;
        StopAllCoroutines();
        StartCoroutine(RotateDoor());
    }

    private System.Collections.IEnumerator RotateDoor()
    {
        rotating = true;

        Quaternion target = currentOpen ? openedRotation : closedRotation;

        while (Quaternion.Angle(targetDoor.localRotation, target) > 0.1f)
        {
            targetDoor.localRotation = Quaternion.RotateTowards(
                targetDoor.localRotation,
                target,
                rotateSpeed * Time.deltaTime
            );

            yield return null;
        }

        targetDoor.localRotation = target;
        rotating = false;
    }
}
