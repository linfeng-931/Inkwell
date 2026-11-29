using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class HealthUI : MonoBehaviour
{
    [SerializeField] private Transform bloodContainer;
    [SerializeField] private GameObject lowHpEffect;

    [Header("Heal Animation")]
    [SerializeField] private float healInterval = 0.2f;
    [SerializeField] private float popScale = 1.3f;
    [SerializeField] private float popUpTime = 0.1f;
    [SerializeField] private float popDownTime = 0.15f;

    [Header("SFX")]
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private AudioClip healSfx;

    private List<GameObject> bloodList = new List<GameObject>();
    private Vector3[] baseScales;
    private Coroutine[] popRoutines;
    private Coroutine healRoutine;

    private int displayedHealth = -1;
    private int targetHealth;

    void Awake()
    {
        foreach (Transform child in bloodContainer)
        {
            bloodList.Add(child.gameObject);
        }

        baseScales = new Vector3[bloodList.Count];
        popRoutines = new Coroutine[bloodList.Count];
        for (int i = 0; i < bloodList.Count; i++)
        {
            baseScales[i] = bloodList[i].transform.localScale;
        }
    }

    void OnDisable()
    {
        if (displayedHealth >= 0) SnapToHealth(targetHealth);
    }

    public void UpdateVisuals(int current, int max)
    {
        targetHealth = Mathf.Clamp(current, 0, Mathf.Min(max, bloodList.Count));

        bool canAnimate = displayedHealth >= 0 && isActiveAndEnabled;

        if (!canAnimate || targetHealth <= displayedHealth)
        {
            SnapToHealth(targetHealth);
            return;
        }

        if (healRoutine == null)
        {
            healRoutine = StartCoroutine(HealRoutine());
        }
    }

    public void SnapToHealth(int health)
    {
        if (healRoutine != null)
        {
            StopCoroutine(healRoutine);
            healRoutine = null;
        }

        for (int i = 0; i < bloodList.Count; i++)
        {
            StopPop(i);
            bloodList[i].transform.localScale = baseScales[i];

            bool shouldBeActive = i < health;
            if (bloodList[i].activeSelf != shouldBeActive)
            {
                bloodList[i].SetActive(shouldBeActive);
            }
        }

        displayedHealth = health;
        targetHealth = health;
        RefreshLowHpEffect();
    }

    private IEnumerator HealRoutine()
    {
        while (displayedHealth < targetHealth)
        {
            int index = displayedHealth;
            displayedHealth++;

            ShowBlood(index);
            RefreshLowHpEffect();

            if (displayedHealth < targetHealth)
            {
                yield return new WaitForSecondsRealtime(healInterval);
            }
        }

        healRoutine = null;
    }

    private void ShowBlood(int index)
    {
        bloodList[index].SetActive(true);

        StopPop(index);
        popRoutines[index] = StartCoroutine(PopRoutine(index));

        PlayHealSfx();
    }

    private IEnumerator PopRoutine(int index)
    {
        Transform t = bloodList[index].transform;
        Vector3 baseScale = baseScales[index];
        Vector3 bigScale = baseScale * popScale;

        yield return ScaleTween(t, baseScale, bigScale, popUpTime);
        yield return ScaleTween(t, bigScale, baseScale, popDownTime);

        t.localScale = baseScale;
        popRoutines[index] = null;
    }

    private IEnumerator ScaleTween(Transform t, Vector3 from, Vector3 to, float duration)
    {
        duration = Mathf.Max(0.01f, duration);
        float time = 0f;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            t.localScale = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, time / duration));
            yield return null;
        }

        t.localScale = to;
    }

    private void StopPop(int index)
    {
        if (popRoutines[index] != null)
        {
            StopCoroutine(popRoutines[index]);
            popRoutines[index] = null;
        }
    }

    private void RefreshLowHpEffect()
    {
        if (lowHpEffect == null) return;

        bool isLow = displayedHealth <= 1;
        if (lowHpEffect.activeSelf != isLow)
        {
            lowHpEffect.SetActive(isLow);
        }
    }

    private void PlayHealSfx()
    {
        if (healSfx == null) return;

        if (audioManager == null && MapManager.Instance != null)
        {
            audioManager = MapManager.Instance.audioManager;
        }

        if (audioManager != null) audioManager.PlaySFX(healSfx);
    }
}
