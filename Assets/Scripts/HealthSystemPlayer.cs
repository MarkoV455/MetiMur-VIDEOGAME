using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public class HealthSystemPlayer : MonoBehaviour
{
    [Header("Hearts")]
    [SerializeField, Min(1)] private int maxHearts = 5;
    [SerializeField, Min(0)] private int currentHearts = -1; // -1 => set to max in Start

    [Header("Regeneration")]
    [SerializeField, Min(0f)] private float regenDelay = 5f;
    [SerializeField, Min(0.1f)] private float regenInterval = 1f;
    [SerializeField, Min(1)] private int regenAmountPerTick = 1;

    [Header("Invulnerability")]
    [SerializeField, Min(0f)] private float hurtInvulnerability = 0.5f;

    // Events for UI / other systems
    public event Action<int, int> OnHealthChanged; // (current, max)
    public UnityEvent OnDeath;

    private float lastDamageTime = -999f;
    private bool isDead = false;
    private Coroutine regenCoroutine;


    public int CurrentHearts => currentHearts;
    public int MaxHearts => maxHearts;
    void Start()
    {
        if (currentHearts < 0) currentHearts = maxHearts;
        OnHealthChanged?.Invoke(currentHearts, maxHearts);
    }

    void Update()
    {
        // Editor quick-test keys. Uses the new Input System when available; falls back to legacy only in the editor.
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        // New Input System path
        if (Keyboard.current != null)
        {
            if (Keyboard.current.kKey.wasPressedThisFrame) GetDamage(1);
            if (Keyboard.current.lKey.wasPressedThisFrame) Heal(1);
            if (Keyboard.current.jKey.wasPressedThisFrame) AddMaxHearts(1);
        }
#else
        // Legacy Input (kept only for editor convenience)
#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.K)) GetDamage(1);
        if (Input.GetKeyDown(KeyCode.L)) Heal(1);
        if (Input.GetKeyDown(KeyCode.J)) AddMaxHearts(1);
#endif
#endif
    }

    // Public API
    public void GetDamage(int amount) => ApplyDamage(amount);

    public void ApplyDamage(int amount)
    {
        if (isDead) return;
        if (Time.time < lastDamageTime + hurtInvulnerability) return;

        lastDamageTime = Time.time;
        currentHearts = Mathf.Clamp(currentHearts - Mathf.Max(0, amount), 0, maxHearts);
        OnHealthChanged?.Invoke(currentHearts, maxHearts);

        if (currentHearts <= 0)
        {
            isDead = true;
            StopRegen();
            OnDeath?.Invoke();
            return;
        }

        RestartRegen();
    }

    public void Heal(int amount)
    {
        if (isDead) return;
        currentHearts = Mathf.Clamp(currentHearts + Mathf.Max(0, amount), 0, maxHearts);
        OnHealthChanged?.Invoke(currentHearts, maxHearts);
        RestartRegen();
    }

    public void AddMaxHearts(int amount, bool alsoFillNewHearts = true)
    {
        maxHearts = Mathf.Max(1, maxHearts + Mathf.Max(0, amount));
        if (alsoFillNewHearts)
            currentHearts = Mathf.Clamp(currentHearts + amount, 0, maxHearts);

        OnHealthChanged?.Invoke(currentHearts, maxHearts);
    }

    private void RestartRegen()
    {
        StopRegen();
        regenCoroutine = StartCoroutine(RegenerationRoutine());
    }

    private void StopRegen()
    {
        if (regenCoroutine != null)
        {
            StopCoroutine(regenCoroutine);
            regenCoroutine = null;
        }
    }

    private IEnumerator RegenerationRoutine()
    {
        float timeSinceHit = Time.time - lastDamageTime;
        float wait = Mathf.Max(0f, regenDelay - timeSinceHit);
        if (wait > 0f) yield return new WaitForSeconds(wait);

        while (!isDead && currentHearts < maxHearts)
        {
            currentHearts = Mathf.Clamp(currentHearts + regenAmountPerTick, 0, maxHearts);
            OnHealthChanged?.Invoke(currentHearts, maxHearts);

            if (currentHearts >= maxHearts) break;
            yield return new WaitForSeconds(regenInterval);
        }

        regenCoroutine = null;
    }

    public void ResetHealth(bool restoreToMax = true)
    {
        isDead = false;
        if (restoreToMax) currentHearts = maxHearts;
        OnHealthChanged?.Invoke(currentHearts, maxHearts);
        RestartRegen();
    }
}
