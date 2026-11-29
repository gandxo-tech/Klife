using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fait défiler les pointillés de la route pour donner la sensation de vitesse.
/// </summary>
public class RoadStripes : MonoBehaviour
{
    public float speed = 9f;
    public float minZ = -20f;
    public float maxZ = 240f;
    public float period = 10f;
    public float dashLength = 4f;
    public Material material;
    public float[] lanesX = { -1.2f, 1.2f };

    private readonly List<Transform> dashes = new List<Transform>();

    void Start()
    {
        foreach (float x in lanesX)
        {
            for (float z = minZ; z < maxZ; z += period)
            {
                GameObject dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dash.name = "Dash";
                dash.transform.SetParent(transform, false);
                dash.transform.position = new Vector3(x, 0.02f, z);
                dash.transform.localScale = new Vector3(0.12f, 0.02f, dashLength);

                Destroy(dash.GetComponent<Collider>());

                Renderer renderer = dash.GetComponent<Renderer>();
                if (renderer != null && material != null)
                    renderer.sharedMaterial = material;

                dashes.Add(dash.transform);
            }
        }
    }

    void Update()
    {
        float delta = speed * Time.deltaTime;
        float range = maxZ - minZ;

        for (int i = 0; i < dashes.Count; i++)
        {
            Vector3 position = dashes[i].position;
            position.z -= delta;
            if (position.z < minZ) position.z += range;
            dashes[i].position = position;
        }
    }
}
