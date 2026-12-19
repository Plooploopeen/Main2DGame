using Unity.VisualScripting;
using UnityEngine;
using Unity.Cinemachine;

public class CameraShakeManager : MonoBehaviour
{
    public static CameraShakeManager instance;

    public CinemachineImpulseSource impulseSource;

    [SerializeField] private float globalShakeForce = 1f;

    private void Awake()
    {
        impulseSource = GetComponent<CinemachineImpulseSource>();

        if (instance == null)
        {
            instance = this;
        }
    }

    public void CameraShake(float force)
    {
        impulseSource.GenerateImpulseWithForce(force * globalShakeForce);
    }

}
