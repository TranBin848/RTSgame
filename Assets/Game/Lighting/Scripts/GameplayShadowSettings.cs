using UnityEngine;

[CreateAssetMenu(menuName = "Game/Lighting/Gameplay Silhouette Shadows")]
public sealed class GameplayShadowSettings : ScriptableObject
{
    public bool Enabled = true;
    public Material ShadowMaterial;
    [Header("Sun: source angle, shadows extend in the opposite direction")]
    public float MorningAngle = 300, EveningAngle = 335;
    [Range(0, 2)] public float NoonLength = .75f, HorizonLength = .85f, DuskLength = 1.1f;
    [Range(0, .5f)] public float DawnFraction = .2f;
    [Header("Torch: uses actual visible building lights")]
    [Range(1, 12)] public float TorchRadius = 6;
    [Range(2, 20)] public float TorchHeight = 7;
    [Range(1, 2)] public int TorchShadowsPerCaster = 2;
    [Range(0, 1)] public float TorchOpacity = .85f;
    [Header("Appearance and camera budgets")]
    public Color ShadowColor = new(.025f, .045f, .015f, .3f);
    [Range(0, 1)] public float AlphaCutoff = .75f;
    [Range(32, 1536)] public int MaxCasters = 1024;
    [Range(0, 8)] public float MaximumLength = 8;
}
