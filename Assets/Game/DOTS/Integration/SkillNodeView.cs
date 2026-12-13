using UnityEngine;
using UnityEngine.UI;
using RTS.UIGlow;

[DisallowMultipleComponent]
public sealed class SkillNodeView : MonoBehaviour
{
    public string TechnologyId;
    [TextArea(2, 5)] public string Description;
    public Color BranchColor = Color.white;
    public ResearchTreeNodeButton Button;
    public RectTransform Visual;
    public Image Frame, Icon;
    public UIGlowImage Glow;
    public ResearchTreeGraphic Connection, SecondaryConnection;
}
