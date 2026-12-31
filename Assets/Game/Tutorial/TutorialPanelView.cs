using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public sealed class TutorialPanelView : MonoBehaviour
{
    public Canvas Canvas;
    public RectTransform Card;
    public RectTransform Marker;
    public CanvasGroup CardGroup;
    public Image[] Shades;
    public Image[] FocusEdges;
    public Image Portrait;
    public Text Title;
    public Text Body;
    public Text Count;
    public Text NextLabel;
    public Text BackLabel;
    public Button Face;
    public Button Next;
    public Button Back;
}
