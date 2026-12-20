using UnityEngine;
using UnityEngine.UI;

public sealed class SettingsView : MonoBehaviour
{
    public RectTransform Frame;
    public Button[] Tabs, Switches, Previous, Next;
    public GameObject[] Pages;
    public Text[] Values, VolumeLabels;
    public Slider[] Volumes;
    public Button Apply, Back, VSync;
    public Text VideoStatus;
}
