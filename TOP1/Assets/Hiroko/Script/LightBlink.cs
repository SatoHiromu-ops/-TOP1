
using UnityEngine;
using System.Collections;

public class LightRandomBlink : MonoBehaviour
{
    [SerializeField] Light targetLight;

    [SerializeField] float minInterval = 0.05f;
    [SerializeField] float maxInterval = 0.5f;

    [SerializeField] float minIntensity = 0f;
    [SerializeField] float maxIntensity = 3f;

    void Start()
    {
        StartCoroutine(RandomBlink());
    }

    IEnumerator RandomBlink()
    {
        while (true)
        {
            // ƒ‰ƒ“ƒ_ƒ€‚É–¾‚é‚³‚ğ•ÏX
            float intensity = Random.Range(
                minIntensity, maxIntensity
            );

            targetLight.intensity = intensity;

            // ƒ‰ƒ“ƒ_ƒ€‚ÈŠÔ‘Ò‚Â
            float waitTime = Random.Range(
                minInterval, maxInterval
            );

            yield return new WaitForSeconds(waitTime);
        }
    }
}
