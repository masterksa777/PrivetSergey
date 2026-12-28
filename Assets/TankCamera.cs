using UnityEngine;

[ExecuteAlways, RequireComponent(typeof(Camera))]
public sealed class TankCamera : MonoBehaviour
{
    private Camera view;

    private void OnEnable()
    {
        view = GetComponent<Camera>();
        LateUpdate();
    }

    private void Update()
    {
        if (Application.isPlaying && Input.GetMouseButtonDown(0))
            HandlePress(Input.mousePosition);
    }

    private void HandlePress(Vector3 screenPosition)
    {
        Ray ray = view.ScreenPointToRay(screenPosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
            hit.collider.GetComponentInParent<TankTurret>()?.ToggleRotation();
    }

    private void LateUpdate()
    {
        // В узком окне смотрим сверху вдоль линии между танками.
        bool portrait = view.aspect < 0.9f;
        var rotation = portrait ? Quaternion.Euler(60f, 190f, 0f) : Quaternion.Euler(26f, 250f, 0f);
        var position = Vector3.up * 0.46f - rotation * Vector3.forward * 10f;
        if (transform.rotation != rotation || transform.position != position)
            transform.SetPositionAndRotation(position, rotation);

        float size = portrait
            ? Mathf.Max(3.55f, 1.4f / view.aspect)
            : Mathf.Max(1.65f, 3.65f / view.aspect);
        if (!Mathf.Approximately(view.orthographicSize, size))
            view.orthographicSize = size;
    }
}
