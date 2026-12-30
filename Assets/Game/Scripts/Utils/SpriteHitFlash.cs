using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class SpriteHitFlash : MonoBehaviour
{
    const float Duration = 0.15f;
    [SerializeField, Min(0), Tooltip("Maximum tilt angle in degrees around the sprite pivot.")] float m_ShakeAmplitude;
    [SerializeField, Min(.01f)] float m_ShakeDuration = .22f;
    SpriteRenderer m_Renderer;
    Material m_NormalMaterial;
    Material m_FlashMaterial;
    Coroutine m_Routine;
    bool m_Flashing;
    bool m_PropertyFlash;
    MaterialPropertyBlock m_Properties;
    float m_LastPlayedTime = float.NegativeInfinity;

    public bool PlayedRecently => Time.time - m_LastPlayedTime < 0.5f;

    void Awake() { m_Renderer = GetComponent<SpriteRenderer>(); }

    public void Play() => Play(1f, m_ShakeAmplitude, m_ShakeDuration);

    internal void Play(float strength, float shakeAmplitude, float shakeDuration)
    {
        if (m_Routine != null) { StopCoroutine(m_Routine); Restore(); }
        SetShakeOffset(0);
        var material = m_Renderer.sharedMaterial;
        // Keep depth/fog materials in place; their LateUpdate owns the renderer material.
        m_PropertyFlash = material != null && material.HasProperty("_FlashAmount") && material.HasProperty("_FlashColor");
        if (m_PropertyFlash)
        {
            m_Flashing = true;
            SetFlashAmount(strength);
            m_LastPlayedTime = Time.time;
            m_Routine = StartCoroutine(Fade(strength, shakeAmplitude, shakeDuration));
            return;
        }
        if (m_FlashMaterial == null)
        {
            var shader = Shader.Find("Custom/SpriteFlash");
            if (shader == null) return;
            m_FlashMaterial = new Material(shader);
            m_FlashMaterial.SetColor("_FlashColor", Color.white);
        }
        m_NormalMaterial = m_Renderer.sharedMaterial;
        m_Flashing = true;
        m_Renderer.sharedMaterial = m_FlashMaterial;
        m_FlashMaterial.SetFloat("_FlashAmount", strength);
        m_LastPlayedTime = Time.time;
        m_Routine = StartCoroutine(Fade(strength, shakeAmplitude, shakeDuration));
    }

    IEnumerator Fade(float strength, float shakeAmplitude, float shakeDuration)
    {
        float elapsed = 0f;
        float duration = Mathf.Max(Duration, shakeAmplitude > 0 ? shakeDuration : 0);
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Time.deltaTime;
            SetFlashAmount(strength * Mathf.Clamp01(1f - elapsed / Duration));
            float phase = Mathf.Clamp01(elapsed / Mathf.Max(.01f, shakeDuration));
            SetShakeOffset(shakeAmplitude * Mathf.Deg2Rad * Mathf.Sin(phase * Mathf.PI * 2) * (1 - phase));
        }
        Restore();
    }

    Coroutine m_Selection;
    internal void PlaySelection()
    {
        Play(.62f, 0, 0);
        if (m_Selection != null) StopCoroutine(m_Selection);
        m_Selection = StartCoroutine(Punch());
    }

    IEnumerator Punch()
    {
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .28f)
        {
            SetPunch(.14f * Mathf.Sin(t * Mathf.PI * 2) * (1 - t));
            yield return null;
        }
        SetPunch(0);
        m_Selection = null;
    }

    void SetPunch(float value)
    {
        m_Renderer.GetPropertyBlock(m_Properties);
        m_Properties.SetFloat("_SelectionPunch", value);
        m_Renderer.SetPropertyBlock(m_Properties);
    }

    void OnDisable()
    {
        if (m_Selection != null)
        {
            StopCoroutine(m_Selection);
            m_Selection = null;
            if (m_Renderer) SetPunch(0);
        }
        if (m_Routine != null) StopCoroutine(m_Routine);
        Restore();
    }

    void OnDestroy()
    {
        if (m_FlashMaterial != null) Destroy(m_FlashMaterial);
    }

    void Restore()
    {
        if (m_Flashing && m_Renderer != null)
        {
            if (m_PropertyFlash) SetFlashAmount(0f);
            else m_Renderer.sharedMaterial = m_NormalMaterial;
        }
        SetShakeOffset(0);
        m_Flashing = false;
        m_PropertyFlash = false;
        m_NormalMaterial = null;
        m_Routine = null;
    }

    // Rotate visual vertices around the authored sprite pivot; gameplay geometry stays stationary.
    void SetShakeOffset(float offset)
    {
        if (m_Renderer == null) return;
        m_Properties ??= new MaterialPropertyBlock();
        m_Renderer.GetPropertyBlock(m_Properties);
        m_Properties.SetFloat("_HitShake", offset);
        m_Renderer.SetPropertyBlock(m_Properties);
    }

    void SetFlashAmount(float amount)
    {
        if (!m_PropertyFlash) { m_FlashMaterial.SetFloat("_FlashAmount", amount); return; }
        m_Properties ??= new MaterialPropertyBlock();
        m_Renderer.GetPropertyBlock(m_Properties);
        m_Properties.SetColor("_FlashColor", Color.white);
        m_Properties.SetFloat("_FlashAmount", amount);
        m_Renderer.SetPropertyBlock(m_Properties);
    }
}
