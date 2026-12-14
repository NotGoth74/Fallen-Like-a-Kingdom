using UnityEngine;

// Marca un punto seguro al que puede impulsarse el jugador.
public class GrappleAnchor : MonoBehaviour
{
    public Transform landingPoint;
    public Vector3 Destination => landingPoint != null ? landingPoint.position : transform.position;
}
