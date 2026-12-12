using UnityEngine;

/// <summary>Gira el objeto de forma continua (brazo giratorio, ventiladores...).</summary>
public class GiroContinuo : MonoBehaviour
{
    [SerializeField] private Vector3 gradosPorSegundo = new Vector3(0f, 50f, 0f);
    [SerializeField] private Space espacio = Space.Self;

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        transform.Rotate(gradosPorSegundo * Time.deltaTime, espacio);
    }
}
