using UnityEngine;

// Recompensa de experiencia al recoger un orbe celeste.
public class ExperienceOrb : MonoBehaviour
{
    [Min(1)] public int experience = 2;
    void OnTriggerEnter(Collider other)
    {
        RunCardManager cards = other.GetComponentInParent<RunCardManager>();
        if (cards == null) return;
        cards.AddExperience(experience);
        Destroy(gameObject);
    }
}
