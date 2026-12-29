using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class MenuPlate
{
    public static readonly Color Cream = new Color32(255, 242, 214, 255);
    public static readonly Color Amber = new Color32(255, 207, 117, 255);
    public static readonly Color Ink = new Color32(13, 28, 40, 255);
    public static readonly Color Slate = new Color32(44, 72, 87, 255);

    public static void Style(Button button, bool accent = false, bool dark = false)
    {
        var old = button.image;
        if (old) old.enabled = false;
        foreach (Transform child in button.transform)
            if (child.name == "Outline" || child.name == "Button glow") child.gameObject.SetActive(false);

        var face = Object.Instantiate(Resources.Load<Image>("UI/MenuFace"), button.transform);
        face.transform.SetAsFirstSibling();
        if (face.transform.Find("Bloom rim") is Transform rim) rim.gameObject.SetActive(false);
        button.targetGraphic = face;
        button.transition = Selectable.Transition.ColorTint;
        var colors = ColorBlock.defaultColorBlock;
        colors.normalColor = dark ? Slate : accent ? Amber : Cream;
        colors.highlightedColor = dark ? new Color32(66, 102, 117, 255) : accent ? Cream : Amber;
        colors.selectedColor = colors.normalColor;
        colors.pressedColor = dark ? Ink : new Color32(213, 163, 90, 255);
        colors.disabledColor = new Color32(116, 130, 136, 255);
        colors.fadeDuration = .08f;
        colors.colorMultiplier = .88f;
        button.colors = colors;
        var tmp = button.GetComponentInChildren<TMP_Text>(true);
        if (tmp) tmp.color = dark ? Cream : Ink;
        var text = button.GetComponentInChildren<Text>(true);
        if (text) text.color = dark ? Cream : Ink;
        if (!button.TryGetComponent<MainMenuButtonMotion>(out _))
            button.gameObject.AddComponent<MainMenuButtonMotion>();
    }
}
