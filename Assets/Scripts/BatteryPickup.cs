using System.Collections;
using UnityEngine;

/// <summary>
/// Last Light - BatteryPickup (Day 4 version)
/// Spinning, floating battery. Press E to recharge the flashlight; it bursts into sparks and dissolves.
/// </summary>
public class BatteryPickup : MonoBehaviour, IInteractable
{
    public Transform model;
    public float chargeAmount = 50f;     // percent
    public float spinSpeed = 120f;
    public float bobAmount = 0.04f;
    public float bobSpeed = 2.5f;

    private Vector3 startLocalPos;
    private bool collected;

    void Start()
    {
        if (model == null) model = transform;
        startLocalPos = model.localPosition;
    }

    void Update()
    {
        model.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        model.localPosition = startLocalPos + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobAmount;
    }

    public string GetPrompt()
    {
        return collected ? "" : "Press E to take the battery";
    }

    public void Interact()
    {
        if (collected) return;
        collected = true;

        Flashlight fl = FindFirstObjectByType<Flashlight>();
        if (fl != null) fl.AddBattery(chargeAmount);
        if (GameManager.Instance != null)
            GameManager.Instance.ShowMessage("Flashlight recharged (+" + chargeAmount + "%)", 3f);
        if (FxManager.Instance != null) FxManager.Instance.Burst(transform.position, new Color(1f, 0.6f, 0.2f, 1f));

        StartCoroutine(DissolveAndDestroy());
    }

    IEnumerator DissolveAndDestroy()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        Renderer rend = model.GetComponent<Renderer>();
        Material mat = rend != null ? rend.material : null;
        Light glow = GetComponentInChildren<Light>();
        float glowStart = glow != null ? glow.intensity : 0f;

        spinSpeed = 500f;
        float t = 0f;
        const float duration = 0.6f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            if (mat != null && mat.HasProperty("_Dissolve")) mat.SetFloat("_Dissolve", k);
            if (glow != null) glow.intensity = glowStart * (1f - k);
            yield return null;
        }
        Destroy(gameObject);
    }
}
