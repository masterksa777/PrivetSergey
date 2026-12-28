using UnityEngine;

public sealed class TankTurret : MonoBehaviour
{
    private const float DegreesPerSecond = 15f;

    [SerializeField] private Transform turret;
    private bool rotating;

    public void ToggleRotation()
    {
        rotating = !rotating;
    }

    private void Update()
    {
        if (rotating)
            turret.Rotate(Vector3.up, DegreesPerSecond * Time.deltaTime, Space.Self);
    }
}
