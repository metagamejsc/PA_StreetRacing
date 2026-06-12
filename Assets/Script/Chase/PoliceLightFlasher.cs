using UnityEngine;

/*  Đèn police nhấp nháy đỏ/xanh. Kéo 2 object đèn (mesh/light/sprite) vào.  */
public class PoliceLightFlasher : MonoBehaviour
{
    public GameObject redLight;
    public GameObject blueLight;
    public float interval = 0.25f;

    private float timer;
    private bool  redOn = true;

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < interval) return;

        timer = 0f;
        redOn = !redOn;
        if (redLight  != null) redLight.SetActive(redOn);
        if (blueLight != null) blueLight.SetActive(!redOn);
    }
}
