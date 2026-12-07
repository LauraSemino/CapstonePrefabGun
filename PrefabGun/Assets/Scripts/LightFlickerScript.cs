using UnityEngine;
using System.Collections.Generic;

public class LightFlickerScript : MonoBehaviour
{
    public List<Light> flickerLights;
    public float timer = 0;

    int i1;
    int i2;
    int v1;
    int v2;
    int doV;

    private void Start()
    {
        RandomizeLights();
    }

    void RandomizeLights()
    {
        doV = Random.Range(0, 2);
        i1 = Random.Range(10, 15);
        i2 = Random.Range(17, 30);
        if (doV == 1)
        {
            v1 = Random.Range(32, 43);
            v2 = Random.Range(45, 50);
        }
        else
        {
            v1 = 0;
            v2 = 0;
        }
    }

    // Update is called once per frame
    void Update()
    {
        timer += Time.deltaTime * 60;
        if(timer > 60)
        {
            timer = 0;
            RandomizeLights();
        }
        if ((timer > i1 && timer < i2) || (timer > v1 && timer < v2))
        {
            foreach (Light light in flickerLights)
            {
                light.enabled = false;
            }
        }
        else
        {
            foreach (Light light in flickerLights)
            {
                light.enabled = true;
            }
        }
    }
}
