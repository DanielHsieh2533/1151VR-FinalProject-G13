using UnityEngine;

public class WarningLight : MonoBehaviour
{
    public float speed = 5.0f;
    public float maxIntensity = 10.0f;
    Light myLight;

    void Start()
    {
        myLight = GetComponent<Light>();
    }

    void Update()
    {
        myLight.intensity = Mathf.PingPong(Time.time * speed, maxIntensity);
    }
}