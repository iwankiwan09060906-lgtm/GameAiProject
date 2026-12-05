
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PauseUI_C : MonoBehaviour
{
    private PauseUI owner;

    // 무기별 UI 텍스트 저장
    private readonly TextMeshProUGUI[] weaponNameTexts =
        new TextMeshProUGUI[3];

    private readonly TextMeshProUGUI[] weaponAmmoTexts =
        new TextMeshProUGUI[3];

    private readonly Image[] weaponImages = new Image[3];
    private readonly TextMeshProUGUI[] imagePlaceholders =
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
            32,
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

        // 무기 이미지
        Image weaponImage = owner.CreateImage(
            "WeaponImage",
            slotObject.transform,
            owner.hoverColor,
            new Vector2(0.035f, 0.12f),
            new Vector2(0.34f, 0.88f)
        );

        weaponImage.preserveAspect = true;
        weaponImages[index] = weaponImage;

        // 그림은 Refresh에서 넣는다(게임 무기 목록이 준비된 뒤)
        imagePlaceholders[index] = owner.CreateText(
            "ImagePlaceholder",
            "이미지 없음",
            weaponImage.transform,
            15,
            owner.normalTextColor,
            TextAlignmentOptions.Center,
            Vector2.zero,
            Vector2.one
        );

        // 무기 번호
        owner.CreateText(
            "WeaponNumber",
            "무기 " + (index + 1),
            slotObject.transform,
            19,
            owner.outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.39f, 0.70f),
            new Vector2(0.95f, 0.92f)
        );

        // 무기 이름
        weaponNameTexts[index] = owner.CreateText(
            "WeaponName",
            owner.GetWeaponName(index),
            slotObject.transform,
            23,
            owner.normalTextColor,
            TextAlignmentOptions.Left,
            new Vector2(0.39f, 0.39f),
            new Vector2(0.95f, 0.71f)
        );

        // 탄창 및 예비 탄약
        weaponAmmoTexts[index] = owner.CreateText(
            "WeaponAmmo",
            owner.GetWeaponAmmo(index),
            slotObject.transform,
            16,
            owner.outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.39f, 0.08f),
            new Vector2(0.95f, 0.40f)
        );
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
                    owner.GetWeaponName(i);
            }

            if (weaponAmmoTexts[i] != null)
            {
                weaponAmmoTexts[i].text =
                    owner.GetWeaponAmmo(i);
            }

            if (weaponImages[i] != null)
            {
                Sprite sprite = owner.GetWeaponImage(i);
                weaponImages[i].sprite = sprite;
                weaponImages[i].color = sprite != null ? Color.white : owner.hoverColor;
                imagePlaceholders[i].gameObject.SetActive(sprite == null);
            }
        }
    }
}
