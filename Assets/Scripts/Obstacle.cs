using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fait défiler un obstacle vers le joueur puis le détruit.
/// La détection de collision est un simple test de boîtes (aucune physique nécessaire).
/// </summary>
public class Obstacle : MonoBehaviour
{
    /// <summary>Obstacles actuellement en jeu, pour le test de collision du joueur.</summary>
    public static readonly List<Obstacle> Active = new List<Obstacle>();

    public float speed = 9f;
    public Vector3 halfExtents = new Vector3(0.8f, 0.5f, 0.6f);

    void OnEnable()
    {
        if (!Active.Contains(this)) Active.Add(this);
    }

    void OnDisable()
    {
        Active.Remove(this);
    }

    void Update()
    {
        transform.Translate(Vector3.back * (speed * Time.deltaTime), Space.World);

        if (transform.position.z < -14f)
            Destroy(gameObject);
    }

    /// <summary>Vrai si la boîte du joueur touche celle de l'obstacle.</summary>
    public bool Overlaps(Vector3 playerCenter, Vector3 playerHalfExtents)
    {
        Vector3 center = transform.position;

        if (Mathf.Abs(center.x - playerCenter.x) > halfExtents.x + playerHalfExtents.x) return false;
        if (Mathf.Abs(center.y - playerCenter.y) > halfExtents.y + playerHalfExtents.y) return false;
        if (Mathf.Abs(center.z - playerCenter.z) > halfExtents.z + playerHalfExtents.z) return false;

        return true;
    }
}
