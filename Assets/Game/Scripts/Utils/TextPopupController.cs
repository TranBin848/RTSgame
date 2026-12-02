using System.Collections.Generic;
using UnityEngine;

public class TextPopupController : MonoBehaviour
{
    public enum Priority { Normal, Selected, Command }

    [SerializeField] private TextPopup m_TextPopupPrefab;
    [SerializeField, Min(1)] private int m_MaxVisible = 64;
    private readonly List<TextPopup> m_Active = new();
    private readonly Stack<TextPopup> m_Free = new();

    public void Spam(string text, Color color, Vector3 position)
    {
        var popup = Acquire(Priority.Command);
        if (popup != null) popup.Show(this, Priority.Command, text, color, position);
    }

    public void ShowAmount(int amount, Color color, Vector3 position, Vector3 sourcePosition,
        bool selected, Camera camera, FogOfWarManager fog)
    {
        if (camera == null) return;
        var point = camera.WorldToViewportPoint(position);
        if (point.z < camera.nearClipPlane || point.z > camera.farClipPlane ||
            point.x < 0f || point.x > 1f || point.y < 0f || point.y > 1f) return;

        if (fog != null && !fog.IsDisabled &&
            (fog.FogTilemap == null || !fog.TryGetCellState(fog.FogTilemap.WorldToCell(sourcePosition),
                out var state, out _) || state != FogCellState.Visible)) return;

        var priority = selected ? Priority.Selected : Priority.Normal;
        var popup = Acquire(priority);
        if (popup != null) popup.Show(this, priority, amount.ToString(), color, position);
    }

    private TextPopup Acquire(Priority priority)
    {
        if (m_Active.Count >= Mathf.Max(1, m_MaxVisible))
        {
            if (priority == Priority.Normal) return null;
            // The active list is ordered by creation time. Evict the oldest of the lowest priority.
            TextPopup victim = null;
            foreach (var candidate in m_Active)
            {
                if (candidate.DisplayPriority < priority &&
                    (victim == null || candidate.DisplayPriority < victim.DisplayPriority))
                {
                    victim = candidate;
                    if (victim.DisplayPriority == Priority.Normal) break;
                }
            }
            if (victim == null && priority == Priority.Command) victim = m_Active[0];
            if (victim == null) return null;
            Release(victim);
        }

        var popup = m_Free.Count > 0 ? m_Free.Pop() : Instantiate(m_TextPopupPrefab, transform);
        m_Active.Add(popup);
        return popup;
    }

    internal void Release(TextPopup popup)
    {
        m_Active.Remove(popup);
        popup.gameObject.SetActive(false);
        m_Free.Push(popup);
    }
}
