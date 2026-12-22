using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    [SerializeField] GameObject prefab;

    public void Spawn()
    {
        Instantiate(prefab, transform.position, Quaternion.identity);
        Debug.Log("Spawn!");
    }
}
