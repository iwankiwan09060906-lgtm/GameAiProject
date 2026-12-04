
using UnityEngine;
using System.Collections;

public class DoorInteraction : MonoBehaviour
{
    [Header("문 설정")]
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float rotateSpeed = 180f;

    [Header("문 효과음")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;

    private bool isOpen;
    private bool isRotating;

    private Quaternion closedRotation;
    private Quaternion openedRotation;

    private void Awake()
    {
        // 시작할 때 문의 원래 회전값을 저장한다.
        closedRotation = transform.localRotation;

        // 설정한 각도만큼 열리는 회전값을 계산한다.
        openedRotation = closedRotation *
            Quaternion.Euler(0f, 0f, openAngle);

        // AudioSource가 연결되지 않았다면 같은 오브젝트에서 찾는다.
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    public void ToggleDoor()
    {
        // 회전 중에는 추가 입력을 받지 않는다.
        if (isRotating) return;

        isOpen = !isOpen;

        // 문 상태에 맞는 효과음을 재생한다.
        PlayDoorSound();

        StartCoroutine(RotateDoor());
    }

    private void PlayDoorSound()
    {
        if (audioSource == null) return;

        AudioClip clip = isOpen ? openSound : closeSound;

        if (clip != null)
            audioSource.PlayOneShot(clip);
    }

    private IEnumerator RotateDoor()
    {
        isRotating = true;

        Quaternion target = isOpen
            ? openedRotation
            : closedRotation;

        // 목표 회전값에 도달할 때까지 부드럽게 회전한다.
        while (Quaternion.Angle(transform.localRotation, target) > 0.1f)
        {
            transform.localRotation = Quaternion.RotateTowards(
                transform.localRotation,
                target,
                rotateSpeed * Time.deltaTime
            );

            yield return null;
        }

        transform.localRotation = target;

        isRotating = false;
    }
}
