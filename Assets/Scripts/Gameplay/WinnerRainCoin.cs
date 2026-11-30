using UnityEngine;

public class WinnerRainCoin : MonoBehaviour
{
    private Camera view;
    private Vector3 viewport;

    public void Initialize(Camera camera, Vector3 entry)
    {
        view = camera;
        viewport = entry;
    }

    private void LateUpdate()
    {
        viewport += new Vector3(-.24f, -.85f, 0f) * Time.deltaTime;
        if (view == null || viewport.y < -.08f || viewport.x < -.08f)
        {
            Destroy(gameObject);
            return;
        }
        transform.position = view.ViewportToWorldPoint(viewport);
    }
}
