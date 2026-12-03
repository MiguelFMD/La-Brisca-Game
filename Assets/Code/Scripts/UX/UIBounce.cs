using System.Collections;
using UnityEngine;

public class UIBounce : MonoBehaviour
{
    [SerializeField] private AnimationCurve animationCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.4f, 1.2f), 
        new Keyframe(0.7f, 0.9f),
        new Keyframe(1f, 1f)
    );
    [SerializeField] private float duration = 0.4f;
    [SerializeField] private float bounceHeight = 35f;

    private RectTransform rectTransform;
    private Vector2 basePosition;
    private Coroutine currentCoroutine;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        basePosition = rectTransform.anchoredPosition;
    }

    public void TriggerBounce()
    {
        if(currentCoroutine != null) StopCoroutine(currentCoroutine);
        currentCoroutine = StartCoroutine(AnimateBounce());
    }

    private IEnumerator AnimateBounce()
    {
        float time = 0f;
        while(time < duration)
        {
            time += Time.unscaledDeltaTime;
            float alpha = animationCurve.Evaluate(time / duration);
            rectTransform.anchoredPosition = basePosition + Vector2.up * (bounceHeight * alpha);
            yield return null;
        }
        rectTransform.anchoredPosition = basePosition;
    }
}
