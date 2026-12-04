
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 일시정지 화면의 장비 확인 영역.
/// 실제 게임의 무기 이름과 탄약 정보를 표시한다.
/// </summary>
public class PauseUI_C : MonoBehaviour
{
    private PauseUI owner;

    private readonly TextMeshProUGUI[] weaponNameTexts =
        new TextMeshProUGUI[3];

    private readonly TextMeshProUGUI[] magazineTexts =
        new TextMeshProUGUI[3];

    private readonly TextMeshProUGUI[] reserveTexts =
        new TextMeshProUGUI[3];

    internal void Initialize(PauseUI pauseUI, RectTransform root)
    {
        owner = pauseUI;

        Build(root);
        Refresh();
    }

    private void Build(RectTransform root)
    {
        RectTransform section = owner.CreateSection(
            "EquipmentSection",
            root,
            new Vector2(0.33f, 0.08f),
            new Vector2(0.62f, 0.76f)
        );

        owner.CreateText(
            "EquipmentTitle",
            "장비 확인",
            section,
            36,
            owner.outlineColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.87f),
            new Vector2(0.95f, 0.98f)
        );

        float[] topPositions = { 0.83f, 0.55f, 0.27f };
        float[] bottomPositions = { 0.59f, 0.31f, 0.03f };

        for (int i = 0; i < 3; i++)
        {
            CreateWeaponSlot(
                section,
                i,
                new Vector2(0.05f, bottomPositions[i]),
                new Vector2(0.95f, topPositions[i])
            );
        }
    }

    private void CreateWeaponSlot(
        RectTransform parent,
        int index,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        GameObject slotObject = new GameObject(
            "WeaponSlot_" + (index + 1),
            typeof(RectTransform),
            typeof(Image)
        );

        slotObject.transform.SetParent(parent, false);

        RectTransform slotRect =
            slotObject.GetComponent<RectTransform>();

        owner.SetRect(slotRect, anchorMin, anchorMax);

        Image background = slotObject.GetComponent<Image>();
        background.color = owner.inactiveColor;

        owner.AddOutline(slotObject, owner.outlineColor);

        // 왼쪽 : 무기 이미지
        Image weaponImage = owner.CreateImage(
            "WeaponImage",
            slotObject.transform,
            owner.hoverColor,
            new Vector2(0.025f, 0.10f),
            new Vector2(0.33f, 0.90f)
        );

        weaponImage.preserveAspect = true;

        Sprite weaponSprite = owner.GetWeaponImage(index);

        if (weaponSprite != null)
        {
            weaponImage.sprite = weaponSprite;
            weaponImage.color = Color.white;
        }
        else
        {
            owner.CreateText(
                "ImagePlaceholder",
                "이미지 없음",
                weaponImage.transform,
                17,
                owner.normalTextColor,
                TextAlignmentOptions.Center,
                Vector2.zero,
                Vector2.one
            );
        }

        // 중앙 상단 : 무기 이름
        weaponNameTexts[index] = owner.CreateText(
            "WeaponName",
            GetFixedWeaponName(index),
            slotObject.transform,
            27,
            owner.outlineColor,
            TextAlignmentOptions.Center,
            new Vector2(0.35f, 0.64f),
            new Vector2(0.70f, 0.96f)
        );

        // 중앙 하단 : 메인 화면 무기고와 같은 탄약 표시
        CreateAmmoIndicators(
            slotObject.transform,
            index
        );

        // 오른쪽 : 현재 탄창
        owner.CreateText(
            "AmmoLabel",
            "현재 / 최대",
            slotObject.transform,
            17,
            owner.normalTextColor,
            TextAlignmentOptions.Left,
            new Vector2(0.72f, 0.67f),
            new Vector2(0.98f, 0.94f)
        );

        magazineTexts[index] = owner.CreateText(
            "MagazineAmmo",
            "-- / --",
            slotObject.transform,
            25,
            owner.normalTextColor,
            TextAlignmentOptions.Left,
            new Vector2(0.72f, 0.40f),
            new Vector2(0.98f, 0.70f)
        );

        // 오른쪽 하단 : 예비 탄약
        reserveTexts[index] = owner.CreateText(
            "ReserveAmmo",
            "예비 탄약  --",
            slotObject.transform,
            21,
            owner.outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.72f, 0.08f),
            new Vector2(0.98f, 0.39f)
        );
    }

    private string GetFixedWeaponName(int index)
    {
        switch (index)
        {
            case 0: return "P9";
            case 1: return "P9SD";
            case 2: return "AR-30";
            default: return "무기";
        }
    }


    private string GetDisplayWeaponName(int index)
    {
        string weaponName = owner.GetWeaponName(index);

        if (string.IsNullOrWhiteSpace(weaponName) ||
            weaponName == "무기 정보 없음")
        {
            return "무기 " + (index + 1);
        }

        return weaponName;
    }

    // 메인 화면 무기고의 단발 / 연발 아이콘 배치 방식
    private void CreateAmmoIndicators(
        Transform parent,
        int weaponIndex)
    {
        RectTransform indicatorArea = owner.CreateRect(
            "AmmoIndicatorArea",
            parent,
            new Vector2(0.35f, 0.04f),
            new Vector2(0.68f, 0.61f)
        );

        bool isBurst = weaponIndex == 2;

        Sprite sprite = owner.GetAmmoIndicatorImage(weaponIndex);

        if (sprite == null)
            return;

        if (isBurst)
        {
            Image ammoImage1 = CreateAmmoImage(
                "AmmoIndicator_1",
                indicatorArea,
                sprite,
                new Vector2(0.04f, 0.55f),
                new Vector2(1.04f, 0.82f)
            );

            Image ammoImage2 = CreateAmmoImage(
                "AmmoIndicator_2",
                indicatorArea,
                sprite,
                new Vector2(0.04f, 0.40f),
                new Vector2(1.04f, 0.67f)
            );

            Image ammoImage3 = CreateAmmoImage(
                "AmmoIndicator_3",
                indicatorArea,
                sprite,
                new Vector2(0.04f, 0.25f),
                new Vector2(1.04f, 0.52f)
            );

            SetBurstImageTransform(ammoImage1);
            SetBurstImageTransform(ammoImage2);
            SetBurstImageTransform(ammoImage3);
        }
        else
        {
            Image ammoImage = CreateAmmoImage(
                "AmmoIndicator_0",
                indicatorArea,
                sprite,
                new Vector2(0.02f, 0.10f),
                new Vector2(0.98f, 0.94f)
            );

            if (ammoImage != null)
            {
                ammoImage.rectTransform.localEulerAngles =
                    new Vector3(0f, 0f, -90f);

                // 기존 메인 화면보다 살짝 크게
                ammoImage.rectTransform.localScale =
                    new Vector3(1.25f, 1.25f, 1f);
            }
        }
    }

    private Image CreateAmmoImage(
        string objectName,
        Transform parent,
        Sprite sprite,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        owner.SetRect(rect, anchorMin, anchorMax);

        Image image = obj.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;

        return image;
    }

    private void SetBurstImageTransform(Image image)
    {
        if (image == null)
            return;

        image.preserveAspect = true;

        image.rectTransform.localEulerAngles =
            new Vector3(0f, 0f, -90f);

        image.rectTransform.localScale =
            new Vector3(3.5f, 3.5f, 1f);
    }

    // 실제 게임의 무기 데이터를 다시 읽어 화면 갱신
    internal void Refresh()
    {
        if (owner == null)
            return;

        for (int i = 0; i < 3; i++)
        {
            if (weaponNameTexts[i] != null)
            {
                weaponNameTexts[i].text =
                    GetFixedWeaponName(i);
            }

            int current = owner.GetWeaponMagazineCurrent(i);
            int maximum = owner.GetWeaponMagazineMaximum(i);
            int reserve = owner.GetWeaponReserveAmmo(i);

            if (magazineTexts[i] != null)
            {
                magazineTexts[i].text =
                    current + " / " + maximum;
            }

            if (reserveTexts[i] != null)
            {
                reserveTexts[i].text =
                    "예비 탄약  " + reserve;
            }
        }
    }
}
