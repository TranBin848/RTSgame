using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public sealed class LoadingStory : MonoBehaviour
{
    CanvasGroup group;
    LoadingActor[] actors;

    public void Bind(LoadingArt art)
    {
        group = GetComponent<CanvasGroup>();
        actors = GetComponentsInChildren<LoadingActor>(true);
        foreach (var actor in actors) actor.Bind(art);
        group.alpha = 0;
        gameObject.SetActive(true);
    }

    public void Draw(float time, float weight)
    {
        group.alpha = weight;
        if (weight <= 0) return;
        foreach (var actor in actors)
            if (actor.isActiveAndEnabled) actor.Sample(time);
    }
}
