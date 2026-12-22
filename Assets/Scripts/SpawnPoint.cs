using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    [SerializeField] GameObject prefab;

    [SerializeField] float spacing;

    public void Spawn()
    {
        Instantiate(prefab, transform.position, Quaternion.identity);
    }

    public void SpawnGroup(int quantity)
    {
        for (int i = 0; i < quantity; i++)
        {
            Instantiate(prefab, transform.position + Vector3.up * (i * spacing), Quaternion.identity);
        }
    }
}
